using FluentValidation;
using FunkoApiMongo.Cache;
using FunkoApiMongo.Config;
using FunkoApiRazor;
using FunkoApiV._2.Config;
using FunkoApiV._2.Entity;
using FunkoApiV._2.Infrastructure;
using FunkoApiV._2.Seeders;
using FunkoApiV._2.Validator;
using Microsoft.AspNetCore.Mvc.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// 0. Inicializar configuración
FunkoConfig.Init(builder.Configuration);

// 1. Serilog
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

// 2. Razor Pages + Validadores
builder.Services.AddRazorPages()
    .AddViewLocalization()
    .AddDataAnnotationsLocalization();
builder.Services.AddValidatorsFromAssemblyContaining<FunkoCreateValidator>();
builder.Services.AddSessionState(".AspNetCore.Session.RazorPages");

// 3. Identity (cookies) + Autorización
builder.Services.AddIdentityConfiguration();

// 4. EF Core: Postgres (Funko/Categoria/Identity) + Mongo (Proveedor)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(FunkoConfig.PostgresConnection));

builder.Services.AddDbContext<AppDbContextMongoDb>(options =>
    options.UseMongoDB(FunkoConfig.MongoConnection, FunkoConfig.MongoDatabase));

// 5. Caché Redis y SMTP
builder.Services.Configure<CacheConfig>(
    builder.Configuration.GetSection(CacheConfig.CacheName));
builder.Services.Configure<SmtpSettings>(
    builder.Configuration.GetSection("Smtp"));

builder.Services.AddStackExchangeRedisCache(options =>
    options.Configuration = FunkoConfig.RedisConnection);
builder.Services.AddSingleton<ICacheService, RedisService>();
builder.Services.AddAppLocation();
builder.Services.Configure<MvcDataAnnotationsLocalizationOptions>(options =>
    options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedResource)));
builder.Services.AddOutputCacheConfig();
// 6. Scrutor (repositorios, servicios y decoradores de caché)
builder.Services.AddDependencies();

var app = builder.Build();

if (!app.Environment.IsDevelopment()) {
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// 7. Inicializar esquemas y datos iniciales
// 7. Inicializar esquemas y datos iniciales
using (var scope = app.Services.CreateScope()) {
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var dbMongo = scope.ServiceProvider.GetRequiredService<AppDbContextMongoDb>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    if (app.Environment.IsDevelopment()) {
        await db.Database.EnsureDeletedAsync();
    }

    await db.Database.EnsureCreatedAsync();
    await PostgresSchemaInitializer.EnsureSchemaAsync(db);

    if (app.Environment.IsDevelopment()) {
        await DbSeeder.SeedAsync(db, dbMongo, logger);
        await IdentitySeeder.SeedAsync(scope.ServiceProvider, logger);
    } else {
        await IdentitySeeder.EnsureProductionAdminAsync(
            scope.ServiceProvider,
            app.Configuration,
            logger);
    }
}

app.UseHttpsRedirection();
app.UseAppLocation();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseOutputCacheConfig();
app.UseSession();
//app.MapStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();

await app.RunAsync();
