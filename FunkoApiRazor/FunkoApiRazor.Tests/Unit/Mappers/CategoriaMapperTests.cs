using FluentAssertions;
using FunkoApiV._2.Mapper;
using FunkoApiV._2.Models;

namespace FunkoApiRazor.Tests.Unit.Mappers;

[TestFixture]
[Category("Unit")]
public class CategoriaMapperTests {
    [Test]
    public void ToDto_MapeaTodosLosCampos() {
        // Arrange
        var c = new Categoria { Id = "VQGCKyvzIM4", Nombre = "Anime", Descripcion = "Series", CreatedAt = DateTime.UtcNow };

        // Act
        var dto = c.ToDto();

        // Assert
        dto.Id.Should().Be("VQGCKyvzIM4");
        dto.Nombre.Should().Be("Anime");
        dto.Descripcion.Should().Be("Series");
    }
}
