using FunkoApiV._2.Entity;
using FunkoApiV._2.Models;
using Microsoft.AspNetCore.Identity;
using Serilog;

namespace FunkoApiV._2.Infrastructure;

public static class IdentityConfig {
    /// <summary>
    /// Registra Identity con cookies para Razor Pages y políticas de autorización.
    /// </summary>
    public static IServiceCollection AddIdentityConfiguration(this IServiceCollection services) {
        Log.Information("Configurando Identity con cookies...");

        services.AddIdentity<AppUser, IdentityRole<long>>(options => {
            // Password
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
 
            // Lockout
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            options.Lockout.MaxFailedAccessAttempts = 5;

            // User
            options.User.RequireUniqueEmail = true;
        })
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(options => {
            options.LoginPath = "/Account/Login";
            options.LogoutPath = "/Account/SignOut";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.SlidingExpiration = true;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
        });

        services.AddAuthorizationBuilder()
            .AddPolicy("RequireAdmin", policy =>
                policy.RequireRole("ADMIN"))
            .AddPolicy("RequireUser", policy =>
                policy.RequireRole("USER", "ADMIN"));

        Log.Information("Identity con cookies configurado correctamente.");
        return services;
    }
}
