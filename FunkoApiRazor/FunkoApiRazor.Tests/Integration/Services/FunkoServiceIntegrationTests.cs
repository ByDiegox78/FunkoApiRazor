using CSharpFunctionalExtensions;
using FluentAssertions;
using FluentValidation;
using FunkoApiV._2.Dto;
using FunkoApiV._2.Entity;
using FunkoApiV._2.Error;
using FunkoApiV._2.Models;
using FunkoApiV._2.Repository;
using FunkoApiV._2.Service;
using FunkoApiV._2.Storage;
using FunkoApiV._2.Validator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using Moq;
using Testcontainers.PostgreSql;

namespace FunkoApiRazor.Tests.Integration.Services;

[TestFixture]
[Category("Integration")]
[NonParallelizable]
public class FunkoServiceIntegrationTests {
    private const string ProveedorId = "672f1a8b3c9d4e5f6a7b8c9d";
    private PostgreSqlContainer _postgres = null!;
    private ServiceProvider _sp = null!;
    private AppDbContext _db = null!;
    private IFunkoService _service = null!;
    private Mock<IStorageService> _storageMock = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp() {
        await DockerTestPrerequisite.StartContainerOrIgnoreAsync(async () => {
            _postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
            await _postgres.StartAsync();
        });
    }

    [SetUp]
    public async Task SetUp() {
        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(_postgres.GetConnectionString()));
        services.AddScoped<IFunkoRepository, FunkoRepository>();
        services.AddScoped<ICategoriaRepository, CategoriaRepository>();
        services.AddScoped<IProveedorRepository>(_ => {
            var m = new Mock<IProveedorRepository>();
            m.Setup(x => x.GetById(It.IsAny<string>()))
                .ReturnsAsync(Result.Success<Proveedor, DomainError>(new Proveedor {
                    Id = ObjectId.Parse(ProveedorId),
                    Nombre = "P",
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                }));
            return m.Object;
        });
        services.AddScoped<IFunkoService, FunkoService>();

        _storageMock = new Mock<IStorageService>();
        _storageMock.Setup(x => x.DeleteFileAsync(It.IsAny<string>()))
            .ReturnsAsync(Result.Success<bool, DomainError>(true));
        services.AddSingleton(_storageMock.Object);

        services.AddLogging();
        services.AddTransient<IValidator<FunkoCreateRequest>, FunkoCreateValidator>();
        services.AddTransient<IValidator<FunkoUpdateRequest>, FunkoUpdateValidator>();
        _sp = services.BuildServiceProvider();
        _db = _sp.GetRequiredService<AppDbContext>();
        await _db.Database.ExecuteSqlRawAsync("DROP SCHEMA public CASCADE; CREATE SCHEMA public;");
        await _db.Database.EnsureCreatedAsync();
        _db.Categorias.Add(new Categoria {
            Id = "VQGCKyvzIM4",
            Nombre = "Anime",
            Descripcion = "Personajes de series de anime y manga",
            CreatedAt = DateTime.UtcNow
        });
        _db.Funkos.Add(new Funko {
            Name = "Kirito",
            Precio = 15.99m,
            Stock = 10,
            Imagen = "/uploads/funkos/placeholder.png",
            CategoriaId = "VQGCKyvzIM4",
            ProveedorId = ProveedorId,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        _service = _sp.GetRequiredService<IFunkoService>();
    }

    [TearDown]
    public async Task TearDown() {
        if (_db is not null)
            await _db.DisposeAsync();
        if (_sp is not null)
            await _sp.DisposeAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown() {
        if (_postgres is not null)
            await _postgres.DisposeAsync();
    }

    [Test]
    public async Task CreateAsync_ConDatosValidos_CreaYDevuelveDto() {
        // Arrange
        var req = new FunkoCreateRequest {
            Name = "Asuna", Precio = 15.99m, Stock = 10,
            CategoriaId = "VQGCKyvzIM4", ProveedorId = ProveedorId,
            Imagen = "/uploads/funkos/placeholder.png"
        };

        // Act
        var r = await _service.Add(req);

        // Assert
        r.IsSuccess.Should().BeTrue();
        r.Value.Id.Should().BeGreaterThan(0);
        r.Value.CategoriaId.Should().Be("VQGCKyvzIM4");
    }

    [Test]
    public async Task CreateAsync_ConNombreDuplicado_DevuelveConflict() {
        // Arrange
        var req = new FunkoCreateRequest {
            Name = "Kirito", Precio = 15.99m, Stock = 10,
            CategoriaId = "VQGCKyvzIM4", ProveedorId = ProveedorId,
            Imagen = "/uploads/funkos/placeholder.png"
        };

        // Act
        var r = await _service.Add(req);

        // Assert
        r.IsFailure.Should().BeTrue();
        r.Error.Should().BeOfType<Conflict>();
    }

    [Test]
    public async Task GetById_Inexistente_DevuelveNotFound() {
        // Arrange & Act
        var r = await _service.GetById(999);

        // Assert
        r.IsFailure.Should().BeTrue();
        r.Error.Should().BeOfType<NotFound>();
    }

    [Test]
    public async Task Delete_MarcaComoBorrado() {
        // Arrange
        var id = 1L;

        // Act
        var r = await _service.Delete(id);

        // Assert
        r.IsSuccess.Should().BeTrue();
        (await _db.Funkos.IgnoreQueryFilters().FirstAsync(f => f.Id == id)).IsDeleted.Should().BeTrue();
        _storageMock.Verify(x => x.DeleteFileAsync("/uploads/funkos/placeholder.png"), Times.Once);
    }

    [Test]
    public async Task CreateAsync_ConCategoriaInexistente_DevuelveConflict() {
        // Arrange
        var req = new FunkoCreateRequest {
            Name = "Asuna", Precio = 15.99m, Stock = 10,
            CategoriaId = "NoExiste001", ProveedorId = ProveedorId,
            Imagen = "/uploads/funkos/placeholder.png"
        };

        // Act
        var r = await _service.Add(req);

        // Assert
        r.IsFailure.Should().BeTrue();
        r.Error.Should().BeOfType<Conflict>();
    }
}
