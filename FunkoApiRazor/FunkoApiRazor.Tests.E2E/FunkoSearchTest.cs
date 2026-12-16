using Microsoft.Playwright;

namespace FunkoApiRazor.Tests.E2E.Funkos;

/// <summary>
/// Tests E2E de catálogo, búsqueda por nombre y filtrado por categoría.
/// </summary>
[NonParallelizable]
[TestFixture]
public class FunkoSearchTests : E2ETestBase
{
    private const string CategoriaAnimeId = "VQGCKyvzIM4";

    [Test]
    public async Task Catalog_LoadsSeededFunkosAndDisablesOutOfStock()
    {
        await Page.GotoAsync($"{BaseTestUrl}/Funkos/IndexModel");
        await CaptureScreenshotAsync("01-catalog-loaded");

        ILocator tarjetas = Page.Locator(".card:has(h2.card-title)");
        Assert.That(await tarjetas.CountAsync(), Is.GreaterThanOrEqualTo(4));

        // Ulquiorra tiene Stock = 0 en DbSeeder -> botón deshabilitado
        ILocator tarjetaUlquiorra = tarjetas.Filter(new LocatorFilterOptions { HasTextString = "Ulquiorra" }).First;
        ILocator botonUlquiorra = tarjetaUlquiorra.Locator("button[data-testid^='boton-anadir-carrito-']");
        await Expect(botonUlquiorra).ToBeDisabledAsync();
    }

    [Test]
    public async Task SearchByName_ShouldFilterFunkos()
    {
        await Page.GotoAsync($"{BaseTestUrl}/Funkos/IndexModel");

        await Page.Locator("#Filter_Nombre").FillAsync("Aizen");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Filtrar" }).ClickAsync();
        await CaptureScreenshotAsync("02-search-aizen");

        ILocator tarjetas = Page.Locator(".card:has(h2.card-title)");
        await Expect(tarjetas).ToHaveCountAsync(1);
        await Expect(tarjetas.First).ToContainTextAsync("Aizen");
    }

    [Test]
    public async Task FilterByCategory_ShouldShowMatchingFunkos()
    {
        await Page.GotoAsync($"{BaseTestUrl}/Funkos/IndexModel");

        await Page.Locator("#Filter_CategoriaId").SelectOptionAsync(CategoriaAnimeId);
        await CaptureScreenshotAsync("03-filter-anime");

        ILocator tarjetas = Page.Locator(".card:has(h2.card-title)");
        await Expect(tarjetas.Filter(new LocatorFilterOptions { HasTextString = "Aizen" }).First).ToBeVisibleAsync();
        await Expect(tarjetas.Filter(new LocatorFilterOptions { HasTextString = "Darth Vader" })).ToHaveCountAsync(0);
    }
}