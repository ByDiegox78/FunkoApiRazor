using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace FunkoApiRazor.Tests.E2E;

[Parallelizable(ParallelScope.Self)]
[TestFixture]
public class AuthTests : E2ETestBase {
    [SetUp]
    public async Task SetUp() {
        await Page.GotoAsync($"{BaseTestUrl}/Account/Login");
        await CaptureScreenshotAsync("01-login-page-loaded");
    }

    [Test]
    public async Task EmptyFields_ShouldShowValidationErrors() {
        // Act
        await Page.TestId("boton-entrar").ClickAsync();
        await CaptureScreenshotAsync("02-validation-errors");

        // Assert
        ILocator error = Page.Locator(".text-danger:not(:empty), .field-validation-error").First;
        await Expect(error).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions {
            Timeout = 10000
        });
    }

    [Test]
    public async Task AdminLogin_ShouldSucceed() {
        await Page.TestId("email").FillAsync(AdminEmail);
        await Page.TestId("password").FillAsync(AdminPassword);
        await CaptureScreenshotAsync("03-credentials-filled");

        await Page.TestId("boton-entrar").ClickAsync();
        await CaptureScreenshotAsync("04-after-login");

        await Expect(Page).ToHaveURLAsync(new Regex(".*/Funkos/IndexModel.*", RegexOptions.IgnoreCase));
        await Expect(Page.TestId("usuario-actual")).ToContainTextAsync(AdminEmail,
            new LocatorAssertionsToContainTextOptions { Timeout = 10000
        });
    }

    [Test]
    public async Task InvalidCredentials_ShouldErrorMessage() {
        await Page.TestId("email").FillAsync("invalid@example.com");
        await Page.TestId("password").FillAsync("ClaveMala123!");
        await CaptureScreenshotAsync("05-invalid-credentials");

        await Page.TestId("boton-entrar").ClickAsync();
        await CaptureScreenshotAsync("06-error-message");


        ILocator errorSummary = Page.Locator(".validation-summary-errors");
        await Expect(errorSummary).ToContainTextAsync(
            new Regex("Incorrecto", RegexOptions.IgnoreCase),
            new LocatorAssertionsToContainTextOptions { Timeout = 10000 }
        );
    }

        [Test]
    public async Task UserLogin_ShouldSucceed_AndHideAdminControls()
    {
        await Page.TestId("email").FillAsync(UserEmail);
        await Page.TestId("password").FillAsync(UserPassword);
        await Page.TestId("boton-entrar").ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex(".*/Funkos/IndexModel.*", RegexOptions.IgnoreCase));
        await Expect(Page.TestId("usuario-actual")).ToContainTextAsync(
            UserEmail,
            new LocatorAssertionsToContainTextOptions { Timeout = 10000 });
        await Expect(Page.Locator("a[href='/Funkos/Crear']")).Not.ToBeVisibleAsync();
    }

    [Test]
    public async Task Register_WithValidData_ShouldCreateAccountAndSignIn()
    {
        string newEmail = $"e2e_{Guid.NewGuid():N}"[..16] + "@test.com";

        await Page.GotoAsync($"{BaseTestUrl}/Account/Register");
        await CaptureScreenshotAsync("01-register-page");

        await Page.TestId("email").FillAsync(newEmail);
        await Page.TestId("password").FillAsync("Prueba123!");
        await Page.TestId("confirm-password").FillAsync("Prueba123!");
        await Page.TestId("boton-registro").ClickAsync();
        await CaptureScreenshotAsync("02-after-register");

        await Expect(Page).ToHaveURLAsync(new Regex(".*/Funkos/IndexModel.*", RegexOptions.IgnoreCase));
        await Expect(Page.TestId("usuario-actual")).ToContainTextAsync(
            newEmail,
            new LocatorAssertionsToContainTextOptions { Timeout = 10000 });
    }

    [Test]
    public async Task Logout_ShouldRedirectToLogin()
    {
        await Page.TestId("email").FillAsync(UserEmail);
        await Page.TestId("password").FillAsync(UserPassword);
        await Page.TestId("boton-entrar").ClickAsync();

        await Expect(Page.TestId("boton-salir")).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });

        await Page.TestId("boton-salir").ClickAsync();
        await CaptureScreenshotAsync("02-after-logout");

        await Expect(Page).ToHaveURLAsync(new Regex(".*/Account/Login.*", RegexOptions.IgnoreCase));
        await Expect(Page.TestId("nav-login")).ToBeVisibleAsync();
    }
}