using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace FunkoApiV._2.Infrastructure;

public static class LocalizationConfig {
    public static IServiceCollection AddAppLocation(this IServiceCollection service) {
        service.AddLocalization();
        service.Configure<RequestLocalizationOptions>(o => {
            var culturas = new[] {
                new CultureInfo("es-ES"),
                new CultureInfo("en-US"),
                new CultureInfo("ru-RU"),
                new CultureInfo("ja-JP"),
            };
            o.DefaultRequestCulture = new RequestCulture("es-ES");
            o.SupportedCultures = culturas;
            o.SupportedUICultures = culturas;
            o.ApplyCurrentCultureToResponseHeaders = true;
            var proveedorQuery = new QueryStringRequestCultureProvider() {
                QueryStringKey = "lang",
                UIQueryStringKey = "lang",
            };
            o.RequestCultureProviders = new List<IRequestCultureProvider> {
                proveedorQuery,
                new CookieRequestCultureProvider(),
                new AcceptLanguageHeaderRequestCultureProvider()
            };
        });
        return service;
    }

    public static IApplicationBuilder UseAppLocation(this IApplicationBuilder app) {
        app.UseRequestLocalization();
        return app;
    }
}