using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;

namespace FunkoApiRazor.Tests.E2E;

/// <summary>
/// Clase base para los tests E2E de FunkoApiRazor.
/// Hereda de PageTest para gestionar automáticamente Playwright, navegador y contexto.
/// </summary>
public abstract class E2ETestBase : PageTest
{
    private const string DefaultBaseUrl = "http://localhost:5119";

    // Credenciales semilla (copia de Seeders/IdentitySeeder.cs, sin referenciar la app)
    protected const string AdminEmail = "admin@admin.com";
    protected const string AdminPassword = "Admin123!";
    protected const string UserEmail = "user@user.com";
    protected const string UserPassword = "User123!";

    /// <summary>
    /// URL base de la app (configurable con E2E_BASE_URL o ASPNETCORE_URLS).
    /// </summary>
    protected string BaseTestUrl =>
        Environment.GetEnvironmentVariable("E2E_BASE_URL")
        ?? Environment.GetEnvironmentVariable("ASPNETCORE_URLS")
        ?? DefaultBaseUrl;

    /// <summary>
    /// Configura el contexto de navegador de cada test (cultura, HTTPS dev y grabación de vídeo).
    /// </summary>
    public override BrowserNewContextOptions ContextOptions()
    {
        return new BrowserNewContextOptions
        {
            Locale = "es-ES",
            TimezoneId = "Europe/Madrid",
            IgnoreHTTPSErrors = true,
            RecordVideoDir = "TestVideos"
        };
    }

    /// <summary>
    /// Captura una pantalla completa del paso actual dentro de TestScreenshots/{TestName}/.
    /// </summary>
    protected async Task CaptureScreenshotAsync(string stepName)
    {
        string screenshotPath = Path.Combine("TestScreenshots", TestContext.CurrentContext.Test.Name);
        Directory.CreateDirectory(screenshotPath);
        await Page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = Path.Combine(screenshotPath, $"{stepName}.png"),
            FullPage = true
        });
    }
}