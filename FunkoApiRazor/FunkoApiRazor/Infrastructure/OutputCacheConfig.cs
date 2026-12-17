using System.Globalization;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Primitives;

namespace FunkoApiV._2.Infrastructure;

public static class OutputCacheConfig {
    private const int TiempoDeCaducidad = 120;
    private const string Etiqueta = "funkos";

    public static IServiceCollection AddOutputCacheConfig(this IServiceCollection services) {
        services.AddOutputCache(o => {
            o.AddPolicy(Etiqueta, politica => politica
                .Expire(TimeSpan.FromSeconds(TiempoDeCaducidad))
                .Tag(Etiqueta)
                .VaryByValue(_ => new KeyValuePair<string, string>(
                    "culture", CultureInfo.CurrentUICulture.Name))
                .AddPolicy<SoloAnonimosSinTempDataPolicy>()
            );
        });
        return services;
    }

    public static IApplicationBuilder UseOutputCacheConfig(this IApplicationBuilder app) {
        app.UseOutputCache();
        return app;
    }

    private sealed class SoloAnonimosSinTempDataPolicy : IOutputCachePolicy {
        public ValueTask CacheRequestAsync(OutputCacheContext context, CancellationToken cancellation) {
            var http = context.HttpContext;
            if (http.User.Identity?.IsAuthenticated == true ||
                http.Request.Cookies.ContainsKey(CookieTempDataProvider.CookieName)) {
                context.EnableOutputCaching = false;
                context.AllowCacheLookup = false;
                context.AllowCacheStorage = false;
            }
            return ValueTask.CompletedTask;
        }

        public ValueTask ServeFromCacheAsync(OutputCacheContext context, CancellationToken cancellation) =>
            ValueTask.CompletedTask;

        public ValueTask ServeResponseAsync(OutputCacheContext context, CancellationToken cancellation) {
            if (!StringValues.IsNullOrEmpty(context.HttpContext.Response.Headers.SetCookie)) {
                context.AllowCacheStorage = false;
            }
            return ValueTask.CompletedTask;
        }
    }
}