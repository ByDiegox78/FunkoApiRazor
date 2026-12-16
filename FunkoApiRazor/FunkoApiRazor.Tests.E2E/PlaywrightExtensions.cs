using Microsoft.Playwright;

namespace FunkoApiRazor.Tests.E2E;

public static class PlaywrightExtensions {
    public static ILocator TestId(this IPage page, string id) {
        return page.GetByTestId(id);
    }

    public static ILocator TestId(this ILocator locator, string id) {
        return locator.GetByTestId(id);
    }
}