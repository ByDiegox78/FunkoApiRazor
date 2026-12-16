using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace FunkoApiRazor.Tests.E2E;

/// <summary>
/// Tests E2E para el carrito de compras (añadir, quitar, vaciar y control de acceso).
/// </summary>
[NonParallelizable]
[TestFixture]
public class CartTests : E2ETestBase
{
    private const string FunkoConStock = "Aizen";

    [Test]
    public async Task AnonymousUser_AccessingCart_ShouldRedirectToLogin()
    {
        await Page.GotoAsync($"{BaseTestUrl}/Carrito/CarritoCompra");
        await CaptureScreenshotAsync("01-redirect-login");

        await Expect(Page).ToHaveURLAsync(new Regex(".*/Account/Login.*", RegexOptions.IgnoreCase));
    }

    [Test]
    public async Task UserCanAddFunkoToCart()
    {
        await LoginAsUserAsync();
        await AddFunkoToCartAsync(FunkoConStock);

        await Expect(Page).ToHaveURLAsync(new Regex(".*/Carrito/CarritoCompra.*", RegexOptions.IgnoreCase));
        await Expect(Page.TestId("mensaje-exito")).ToContainTextAsync(FunkoConStock);
        await Expect(Page.TestId("tabla-carrito")).ToBeVisibleAsync();
        await Expect(Page.TestId("linea-carrito").First).ToContainTextAsync(FunkoConStock);
        await Expect(Page.TestId("total-carrito")).ToContainTextAsync("1 unidad");
        await Expect(Page.TestId("contador-carrito")).ToHaveTextAsync("1");
    }

    [Test]
    public async Task UserCanRemoveFunkoFromCart()
    {
        await LoginAsUserAsync();
        await AddFunkoToCartAsync(FunkoConStock);

        await Page.Locator("button[data-testid^='quitar-']").First.ClickAsync();
        await CaptureScreenshotAsync("03-after-remove");

        await Expect(Page.TestId("carrito-vacio")).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
    }

    [Test]
    public async Task UserCanClearCart()
    {
        await LoginAsUserAsync();
        await AddFunkoToCartAsync(FunkoConStock);

        await Page.TestId("boton-vaciar").ClickAsync();
        await CaptureScreenshotAsync("03-after-clear");

        await Expect(Page.TestId("mensaje-exito")).ToContainTextAsync("Carrito vaciado");
        await Expect(Page.TestId("carrito-vacio")).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
    }

    private async Task LoginAsUserAsync()
    {
        await Page.GotoAsync($"{BaseTestUrl}/Account/Login");
        await Page.TestId("email").FillAsync(UserEmail);
        await Page.TestId("password").FillAsync(UserPassword);
        await Page.TestId("boton-entrar").ClickAsync();

        await Expect(Page.TestId("usuario-actual")).ToContainTextAsync(
            UserEmail,
            new LocatorAssertionsToContainTextOptions { Timeout = 10000 });
    }

    private async Task AddFunkoToCartAsync(string funkoName)
    {
        await Page.GotoAsync($"{BaseTestUrl}/Funkos/IndexModel");
        await CaptureScreenshotAsync("01-catalog-page");

        ILocator tarjeta = Page.Locator(".card:has(h2.card-title)", new PageLocatorOptions { HasTextString = funkoName }).First;
        ILocator botonAnadir = tarjeta.Locator("button[data-testid^='boton-anadir-carrito-']");
        await Expect(botonAnadir).ToBeEnabledAsync();

        await botonAnadir.ClickAsync();
        await CaptureScreenshotAsync("02-added-to-cart");
    }
}