namespace FunkoApiV._2.Infrastructure;

public static class OutputCacheConfig {
    private const int TiempoDeCaducidad = 120;

    private const string etiqueta = "funkos";

    public static IServiceCollection AddOutputCacheConfig(this IServiceCollection services) {
        services.AddOutputCache(o => {
            o.AddPolicy(etiqueta, politica => politica
                .Expire(TimeSpan.FromSeconds(TiempoDeCaducidad))
                .Tag(etiqueta)
                .SetVaryByHeader(new[] { "Cookie", "Accept-Language" })
            );
        });
        return services;
    }

    public static IApplicationBuilder UseOutputCacheConfig(this IApplicationBuilder app) {
        app.UseOutputCache();
        return app;
    }
}