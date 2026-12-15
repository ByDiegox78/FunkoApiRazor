using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace FunkoApiRazor.Pages;

public class Idioma(IOptions<RequestLocalizationOptions> options) : PageModel {
    public IActionResult OnGet(string? language) {
        var cultura = options.Value.SupportedCultures ?? [];
        CultureInfo? cultureInfo = null;
        if (!string.IsNullOrWhiteSpace(language)) {
            try {
                cultureInfo = new CultureInfo(language);
            } catch (CultureNotFoundException) {
                cultureInfo = null;
            }
        }

        if (cultureInfo is null || !cultura.Any(c => c.Name == cultureInfo.Name)) {
            cultureInfo = new CultureInfo("es-ES");
        }
        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName, CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(cultureInfo)), 
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1) });
        return Redirect("/");
    }
}