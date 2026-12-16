using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace FunkoApiRazor.Tests.E2E.Funkos;

/// <summary>
/// Tests E2E del flujo de creación de funkos con imagen (requiere rol ADMIN).
/// </summary>
[Parallelizable(ParallelScope.Self)]
[TestFixture]
public class FunkoCreationTests : E2ETestBase
{
    private const string CategoriaAnimeId = "VQGCKyvzIM4";
    private const string ProveedorSemillaId = "672f1a8b3c9d4e5f6a7b8c9d";

    [Test]
    public async Task AdminCanCreateFunkoWithImage()
    {
        // Arrange: iniciar sesión como ADMIN
        await LoginAsAdminAsync();

        // Máximo 20 caracteres según FunkoCreateValidator
        string funkoName = $"Goku {DateTime.UtcNow:HHmmss}";

        await Page.GotoAsync($"{BaseTestUrl}/Funkos/Crear");
        await CaptureScreenshotAsync("01-create-page-loaded");

        // Act: rellenar el formulario y adjuntar la imagen PNG desde Fixtures/
        await Page.Locator("#Funko_Name").FillAsync(funkoName);
        await Page.Locator("#Funko_Precio").FillAsync("25");
        await Page.Locator("#Funko_Stock").FillAsync("5");
        await Page.Locator("#Funko_CategoriaId").SelectOptionAsync(CategoriaAnimeId);
        await Page.Locator("#Funko_ProveedorId").SelectOptionAsync(ProveedorSemillaId);

        string imagePath = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Fixtures", "test-funko.png"));
        Assert.That(File.Exists(imagePath), Is.True, $"No se encontró la imagen de prueba en: {imagePath}");

        await Page.Locator("input[type='file']").SetInputFilesAsync(imagePath);
        await CaptureScreenshotAsync("02-form-filled-with-image");

        await Page.Locator("main button[type='submit']").ClickAsync();
        await CaptureScreenshotAsync("03-after-submit");

        // Assert: redirige al catálogo, muestra alerta de éxito y tarjeta con imagen subida
        await Expect(Page).ToHaveURLAsync(
            new Regex(".*/Funkos/IndexModel.*", RegexOptions.IgnoreCase),
            new PageAssertionsToHaveURLOptions { Timeout = 20000 });

        await Expect(Page.Locator(".alert-success")).ToContainTextAsync(
            funkoName,
            new LocatorAssertionsToContainTextOptions { Timeout = 10000 });

        ILocator tarjetaCreada = Page.Locator(".card", new PageLocatorOptions { HasTextString = funkoName }).First;
        await Expect(tarjetaCreada).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });

        ILocator imagenFunko = tarjetaCreada.Locator("img");
        await Expect(imagenFunko).ToHaveAttributeAsync("src", new Regex(@"^/uploads/funkos/(?!placeholder\.png).+\.png$"));
    }

    private async Task LoginAsAdminAsync()
    {
        await Page.GotoAsync($"{BaseTestUrl}/Account/Login");
        await Page.TestId("email").FillAsync(AdminEmail);
        await Page.TestId("password").FillAsync(AdminPassword);
        await Page.TestId("boton-entrar").ClickAsync();

        await Expect(Page.TestId("usuario-actual")).ToContainTextAsync(
            AdminEmail,
            new LocatorAssertionsToContainTextOptions { Timeout = 10000 });
    }

        [Test]
    public async Task AdminCanCreateFunkoWithoutImage()
    {
        await LoginAsAdminAsync();

        string funkoName = $"Vader {DateTime.UtcNow:HHmmss}";

        await Page.GotoAsync($"{BaseTestUrl}/Funkos/Crear");
        await Page.Locator("#Funko_Name").FillAsync(funkoName);
        await Page.Locator("#Funko_Precio").FillAsync("19");
        await Page.Locator("#Funko_Stock").FillAsync("4");
        await Page.Locator("#Funko_CategoriaId").SelectOptionAsync(CategoriaAnimeId);
        await Page.Locator("#Funko_ProveedorId").SelectOptionAsync(ProveedorSemillaId);

        await Page.Locator("main button[type='submit']").ClickAsync();
        await CaptureScreenshotAsync("01-created-without-image");

        await Expect(Page).ToHaveURLAsync(
            new Regex(".*/Funkos/IndexModel.*", RegexOptions.IgnoreCase),
            new PageAssertionsToHaveURLOptions { Timeout = 20000 });

        ILocator tarjetaCreada = Page.Locator(".card:has(h2.card-title)", new PageLocatorOptions { HasTextString = funkoName }).First;
        await Expect(tarjetaCreada).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
        await Expect(tarjetaCreada.Locator("img")).ToHaveAttributeAsync("src", "/uploads/funkos/placeholder.png");
    }

    [Test]
    public async Task RegularUser_AccessingCreatePage_ShouldSeeAccessDenied()
    {
        await Page.GotoAsync($"{BaseTestUrl}/Account/Login");
        await Page.TestId("email").FillAsync(UserEmail);
        await Page.TestId("password").FillAsync(UserPassword);
        await Page.TestId("boton-entrar").ClickAsync();
        await Expect(Page.TestId("usuario-actual")).ToContainTextAsync(
            UserEmail,
            new LocatorAssertionsToContainTextOptions { Timeout = 10000 });

        await Page.GotoAsync($"{BaseTestUrl}/Funkos/Crear");
        await CaptureScreenshotAsync("01-access-denied");

        await Expect(Page).ToHaveURLAsync(new Regex(".*/Account/AccessDenied.*", RegexOptions.IgnoreCase));
        await Expect(Page.TestId("aviso-denegado")).ToBeVisibleAsync();
    }
}