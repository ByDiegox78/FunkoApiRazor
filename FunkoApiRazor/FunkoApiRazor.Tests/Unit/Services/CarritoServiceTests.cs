using System.Security.Claims;
using FluentAssertions;
using FunkoApiRazor.Service.Carrito;
using FunkoApiV._2.Dto;
using Microsoft.AspNetCore.Http;

namespace FunkoApiRazor.Tests.Unit.Services;

[TestFixture]
[Category("Unit")]
public class CarritoServiceTests {
    private InMemorySession _session = null!;
    private DefaultHttpContext _httpContext = null!;
    private CarritoService _service = null!;

    [SetUp]
    public void SetUp() {
        _session = new InMemorySession();
        _httpContext = new DefaultHttpContext {
            Session = _session,
            User = CreatePrincipal("user1@user.com")
        };
        var accessor = new HttpContextAccessor { HttpContext = _httpContext };
        _service = new CarritoService(accessor);
    }

    [Test]
    public void GetCarritos_SinElementos_DevuelveListaVacia() {
        // Arrange & Act
        var carritos = _service.GetCarritos();

        // Assert
        carritos.Should().BeEmpty();
        _service.TotalCarritos.Should().Be(0);
    }

    [Test]
    public void AddCarrito_NuevoYRepetido_IncrementaCantidadYTotal() {
        // Arrange
        var funko = CreateFunkoDto(1, "Kirito", 15.99m);

        // Act
        var primera = _service.AddCarrito(funko);
        var segunda = _service.AddCarrito(funko);

        // Assert
        primera.IsSuccess.Should().BeTrue();
        segunda.IsSuccess.Should().BeTrue();
        primera.Value.cantidad.Should().Be(1);
        segunda.Value.cantidad.Should().Be(2);
        segunda.Value.GetPrice.Should().Be(31.98m);
        _service.GetCarritos().Should().ContainSingle();
        _service.TotalCarritos.Should().Be(2);
    }

    [Test]
    public void RemoveCarrito_ConExistenteEInexistente_DevuelveResultadoEsperado() {
        // Arrange
        _service.AddCarrito(CreateFunkoDto(1, "Kirito", 15.99m));

        // Act
        var eliminadoExistente = _service.RemoveCarrito(1);
        var eliminadoInexistente = _service.RemoveCarrito(999);

        // Assert
        eliminadoExistente.Should().BeTrue();
        eliminadoInexistente.Should().BeFalse();
        _service.GetCarritos().Should().BeEmpty();
    }

    [Test]
    public void Clear_VaciaSoloElCarritoDelUsuarioActual() {
        // Arrange
        _service.AddCarrito(CreateFunkoDto(1, "Kirito", 15.99m));
        _httpContext.User = CreatePrincipal("user2@user.com");
        _service.AddCarrito(CreateFunkoDto(2, "Asuna", 19.99m));

        // Act
        _service.Clear();

        // Assert
        _service.GetCarritos().Should().BeEmpty();
        _httpContext.User = CreatePrincipal("user1@user.com");
        _service.GetCarritos().Should().ContainSingle().Which.name.Should().Be("Kirito");
    }

    [Test]
    public void AislamientoPorUsuario_User1User2YAnonimoTienenCarritosSeparados() {
        // Arrange
        _service.AddCarrito(CreateFunkoDto(1, "Kirito", 15.99m));

        // Act
        _httpContext.User = CreatePrincipal("user2@user.com");
        _service.AddCarrito(CreateFunkoDto(2, "Asuna", 19.99m));

        _httpContext.User = new ClaimsPrincipal(new ClaimsIdentity());

        // Assert
        _service.GetCarritos().Should().BeEmpty();
        _httpContext.User = CreatePrincipal("user1@user.com");
        _service.GetCarritos().Should().ContainSingle().Which.funkoId.Should().Be(1);
        _httpContext.User = CreatePrincipal("user2@user.com");
        _service.GetCarritos().Should().ContainSingle().Which.funkoId.Should().Be(2);
    }

    private static ClaimsPrincipal CreatePrincipal(string userName) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.Name, userName)], "Cookies"));

    private static FunkoResponseDto CreateFunkoDto(long id, string name, decimal price) =>
        new(id, name, price, 10, "/uploads/funkos/a.png", "Anime", "VQGCKyvzIM4", "672f1a8b3c9d4e5f6a7b8c9d", DateTime.UtcNow, null);

    private sealed class InMemorySession : ISession {
        private readonly Dictionary<string, byte[]> _store = new(StringComparer.Ordinal);

        public string Id { get; } = Guid.NewGuid().ToString("N");
        public bool IsAvailable => true;
        public IEnumerable<string> Keys => _store.Keys;

        public void Clear() => _store.Clear();
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Remove(string key) => _store.Remove(key);
        public void Set(string key, byte[] value) => _store[key] = value;
        public bool TryGetValue(string key, out byte[] value) => _store.TryGetValue(key, out value!);
    }
}
