using FluentAssertions;
using FunkoApiV._2.Entity;
using FunkoApiV._2.Seeders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;
using Testcontainers.MongoDb;
using Testcontainers.PostgreSql;

namespace FunkoApiRazor.Tests.Integration.Seeders;

[TestFixture]
[Category("Integration")]
[NonParallelizable]
public class DbSeederTests {
    private PostgreSqlContainer? _postgresContainer;
    private AppDbContext _postgres = null!;
    private MongoDbContainer? _mongoContainer;
    private AppDbContextMongoDb _mongo = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp() {
        await DockerTestPrerequisite.StartContainerOrIgnoreAsync(async () => {
            _postgresContainer = new PostgreSqlBuilder("postgres:16-alpine").Build();
            await _postgresContainer.StartAsync();
        });
        await DockerTestPrerequisite.StartContainerOrIgnoreAsync(async () => {
            _mongoContainer = new MongoDbBuilder("mongo:7.0").Build();
            await _mongoContainer.StartAsync();
        });

        var pgOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgresContainer!.GetConnectionString())
            .Options;
        _postgres = new AppDbContext(pgOptions);

        var mongoOptions = new DbContextOptionsBuilder<AppDbContextMongoDb>()
            .UseMongoDB(_mongoContainer!.GetConnectionString(), $"db-seeder-{Guid.NewGuid():N}")
            .Options;
        _mongo = new AppDbContextMongoDb(mongoOptions);
    }

    [SetUp]
    public async Task SetUp() {
        _postgres.ChangeTracker.Clear();
        await _postgres.Database.ExecuteSqlRawAsync("DROP SCHEMA public CASCADE; CREATE SCHEMA public;");
        await _postgres.Database.EnsureCreatedAsync();

        var providers = await _mongo.Proveedor.ToListAsync();
        _mongo.Proveedor.RemoveRange(providers);
        await _mongo.SaveChangesAsync();
        _mongo.ChangeTracker.Clear();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown() {
        if (_postgres is not null)
            await _postgres.DisposeAsync();
        if (_postgresContainer is not null)
            await _postgresContainer.DisposeAsync();
        if (_mongo is not null)
            await _mongo.DisposeAsync();
        if (_mongoContainer is not null)
            await _mongoContainer.DisposeAsync();
    }

    [Test]
    public async Task SeedAsync_creaDatosInicialesYNoDuplicaAlEjecutarseDeNuevo() {
        // Arrange
        var logger = NullLogger.Instance;

        // Act
        await DbSeeder.SeedAsync(_postgres, _mongo, logger);
        await DbSeeder.SeedAsync(_postgres, _mongo, logger);

        // Assert
        (await _postgres.Roles.CountAsync()).Should().Be(2);
        (await _postgres.Categorias.CountAsync()).Should().Be(4);
        (await _mongo.Proveedor.CountAsync()).Should().Be(1);
        (await _postgres.Funkos.CountAsync()).Should().Be(4);
        (await _postgres.Funkos.Select(funko => funko.CategoriaId).Distinct().CountAsync())
            .Should().Be(3);

        var proveedor = await _mongo.Proveedor.SingleAsync();
        proveedor.Id.Should().Be(ObjectId.Parse("672f1a8b3c9d4e5f6a7b8c9d"));
        proveedor.Nombre.Should().Be("Proveedor Semilla");
        (await _postgres.Funkos.Select(f => f.ProveedorId).Distinct().SingleAsync())
            .Should().Be("672f1a8b3c9d4e5f6a7b8c9d");
    }
}
