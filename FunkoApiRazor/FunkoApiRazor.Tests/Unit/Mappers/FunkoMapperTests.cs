using FluentAssertions;
using FunkoApiV._2.Dto;
using FunkoApiV._2.Mapper;
using FunkoApiV._2.Models;

namespace FunkoApiRazor.Tests.Unit.Mappers;

[TestFixture]
[Category("Unit")]
public class FunkoMapperTests {
    [Test]
    public void ToDto_MapeaTodosLosCampos() {
        // Arrange
        var f = new Funko {
            Id = 1, Name = "Kirito", Precio = 15.99m, Stock = 10,
            Imagen = "/uploads/funkos/a.png", CategoriaId = "VQGCKyvzIM4",
            ProveedorId = "672f1a8b3c9d4e5f6a7b8c9d",
            Categoria = new Categoria { Id = "VQGCKyvzIM4", Nombre = "Anime" },
            CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        // Act
        var dto = f.ToDto();

        // Assert
        dto.Id.Should().Be(1);
        dto.Name.Should().Be("Kirito");
        dto.Categoria.Should().Be("Anime");
        dto.CategoriaId.Should().Be("VQGCKyvzIM4");
        dto.ProveedorId.Should().Be("672f1a8b3c9d4e5f6a7b8c9d");
        dto.Imagen.Should().Be("/uploads/funkos/a.png");
    }

    [Test]
    public void ToModel_DesdeCreateRequest_MapeaYMarcaNoBorrado() {
        // Arrange
        var req = new FunkoCreateRequest {
            Name = "Kirito", Precio = 15.99m, Stock = 10,
            CategoriaId = "VQGCKyvzIM4", ProveedorId = "672f1a8b3c9d4e5f6a7b8c9d",
            Imagen = "/uploads/funkos/a.png"
        };

        // Act
        var m = req.ToModel();

        // Assert
        m.Name.Should().Be("Kirito");
        m.IsDeleted.Should().BeFalse();
        m.UpdatedAt.Should().BeNull();
    }

    [Test]
    public void ToDto_SinCategoria_CategoriaVacia() {
        // Arrange & Act
        var dto = new Funko {
            Name = "Kirito",
            Categoria = null!
        }.ToDto();

        // Assert
        dto.Categoria.Should().BeEmpty();
    }

    [Test]
    public void ToModel_DesdeUpdateRequest_MapeaTodosLosCamposYMarcaActualizacionUtc() {
        // Arrange
        var req = new FunkoUpdateRequest {
            Name = "Kirito actualizado",
            Precio = 20m,
            Stock = 4,
            Imagen = "https://ejemplo.com/funko.png",
            CategoriaId = "VQGCKyvzIM4",
            ProveedorId = "672f1a8b3c9d4e5f6a7b8c9d"
        };

        // Act
        var model = req.ToModel();

        // Assert
        model.Name.Should().Be(req.Name);
        model.Precio.Should().Be(req.Precio);
        model.Stock.Should().Be(req.Stock);
        model.Imagen.Should().Be(req.Imagen);
        model.CategoriaId.Should().Be(req.CategoriaId);
        model.ProveedorId.Should().Be(req.ProveedorId);
        model.UpdatedAt.Should().NotBeNull();
        model.UpdatedAt!.Value.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Test]
    public void ToModel_DesdeCreateRequest_UsaFechaUtc() {
        // Arrange & Act
        var model = new FunkoCreateRequest {
            Name = "Kirito",
            Precio = 15m,
            Stock = 1,
            CategoriaId = "VQGCKyvzIM4",
            ProveedorId = "672f1a8b3c9d4e5f6a7b8c9d",
            Imagen = "/uploads/funkos/a.png"
        }.ToModel();

        // Assert
        model.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
    }
}
