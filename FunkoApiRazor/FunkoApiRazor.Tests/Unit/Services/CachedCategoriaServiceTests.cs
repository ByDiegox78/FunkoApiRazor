using CSharpFunctionalExtensions;
using FluentAssertions;
using FunkoApiMongo.Cache;
using FunkoApiV._2.Dto;
using FunkoApiV._2.Dto.Common;
using FunkoApiV._2.Error;
using FunkoApiV._2.Service;
using Moq;

namespace FunkoApiRazor.Tests.Unit.Services;

[TestFixture]
[Category("Unit")]
public class CachedCategoriaServiceTests {
    private Mock<ICategoriaService> _inner = null!;
    private Mock<ICacheService> _cache = null!;
    private CachedCategoriaService _sut = null!;

    [SetUp]
    public void SetUp() {
        _inner = new Mock<ICategoriaService>();
        _cache = new Mock<ICacheService>();
        _sut = new CachedCategoriaService(_inner.Object, _cache.Object);
    }

    [Test]
    public async Task GetAll_DelegaSinCache() {
        // Arrange
        var filter = new CategoriaFilterRequest();
        var result = new PagedResult<CategoriaDto>();
        _inner.Setup(x => x.GetAll(filter)).ReturnsAsync(result);

        // Act
        var actual = await _sut.GetAll(filter);

        // Assert
        actual.Should().BeSameAs(result);
        _cache.Verify(x => x.GetAsync<CategoriaDto>(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task GetById_CacheHit_NoConsultaAlServicioInterno() {
        // Arrange
        var dto = new CategoriaDto("VQGCKyvzIM4", "Anime", null, DateTime.UtcNow, null);
        _cache.Setup(x => x.GetAsync<CategoriaDto>("categoria:VQGCKyvzIM4", default)).ReturnsAsync(dto);

        // Act
        var result = await _sut.GetById("VQGCKyvzIM4");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(dto);
        _inner.Verify(x => x.GetById(It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task GetById_CacheMiss_GuardaResultadoExitoso() {
        // Arrange
        var dto = new CategoriaDto("VQGCKyvzIM4", "Anime", null, DateTime.UtcNow, null);
        _cache.Setup(x => x.GetAsync<CategoriaDto>("categoria:VQGCKyvzIM4", default)).ReturnsAsync((CategoriaDto?)null);
        _inner.Setup(x => x.GetById("VQGCKyvzIM4"))
            .ReturnsAsync(Result.Success<CategoriaDto, DomainError>(dto));

        // Act
        var result = await _sut.GetById("VQGCKyvzIM4");

        // Assert
        result.IsSuccess.Should().BeTrue();
        _cache.Verify(x => x.SetAsync("categoria:VQGCKyvzIM4", dto, null, default), Times.Once);
    }

    [Test]
    public async Task GetById_ErrorInterno_NoGuardaEnCache() {
        // Arrange
        _cache.Setup(x => x.GetAsync<CategoriaDto>("categoria:missing", default)).ReturnsAsync((CategoriaDto?)null);
        _inner.Setup(x => x.GetById("missing"))
            .ReturnsAsync(Result.Failure<CategoriaDto, DomainError>(NotFound.FromId("missing", "Categoria")));

        // Act
        var result = await _sut.GetById("missing");

        // Assert
        result.IsFailure.Should().BeTrue();
        _cache.Verify(x => x.SetAsync(It.IsAny<string>(), It.IsAny<CategoriaDto>(), null, default), Times.Never);
    }

    [Test]
    public async Task Add_DelegaAlServicioInterno() {
        // Arrange
        var request = new CategoriaRequestDto { Nombre = "Anime" };
        var result = Result.Success<CategoriaDto, DomainError>(
            new CategoriaDto("VQGCKyvzIM4", "Anime", null, DateTime.UtcNow, null));
        _inner.Setup(x => x.Add(request)).ReturnsAsync(result);

        // Act
        var actual = await _sut.Add(request);

        // Assert
        actual.Should().Be(result);
        _inner.Verify(x => x.Add(request), Times.Once);
    }

    [Test]
    public async Task Update_Exitoso_InvalidaCacheDeId() {
        // Arrange
        var request = new CategoriaRequestDto { Nombre = "Anime" };
        var result = Result.Success<CategoriaDto, DomainError>(
            new CategoriaDto("VQGCKyvzIM4", "Anime", null, DateTime.UtcNow, null));
        _inner.Setup(x => x.Update("VQGCKyvzIM4", request)).ReturnsAsync(result);

        // Act
        var actual = await _sut.Update("VQGCKyvzIM4", request);

        // Assert
        actual.Should().Be(result);
        _cache.Verify(x => x.RemoveAsync("categoria:VQGCKyvzIM4", default), Times.Once);
    }

    [Test]
    public async Task Update_Falla_NoInvalidaCache() {
        // Arrange
        var request = new CategoriaRequestDto { Nombre = "Anime" };
        var result = Result.Failure<CategoriaDto, DomainError>(NotFound.FromId("missing", "Categoria"));
        _inner.Setup(x => x.Update("missing", request)).ReturnsAsync(result);

        // Act
        var actual = await _sut.Update("missing", request);

        // Assert
        actual.Should().Be(result);
        _cache.Verify(x => x.RemoveAsync(It.IsAny<string>(), default), Times.Never);
    }

    [Test]
    public async Task Delete_Exitoso_InvalidaCacheDeId() {
        // Arrange
        _inner.Setup(x => x.Delete("VQGCKyvzIM4"))
            .ReturnsAsync(Result.Success<bool, DomainError>(true));

        // Act
        var actual = await _sut.Delete("VQGCKyvzIM4");

        // Assert
        actual.IsSuccess.Should().BeTrue();
        _cache.Verify(x => x.RemoveAsync("categoria:VQGCKyvzIM4", default), Times.Once);
    }

    [Test]
    public async Task Delete_Falla_NoInvalidaCache() {
        // Arrange
        _inner.Setup(x => x.Delete("missing"))
            .ReturnsAsync(Result.Failure<bool, DomainError>(NotFound.FromId("missing", "Categoria")));

        // Act
        var actual = await _sut.Delete("missing");

        // Assert
        actual.IsFailure.Should().BeTrue();
        _cache.Verify(x => x.RemoveAsync(It.IsAny<string>(), default), Times.Never);
    }
}
