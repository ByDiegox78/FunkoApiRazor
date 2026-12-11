namespace FunkoApiV._2.Infrastructure;

public static class SessionConfig {
    public static IServiceCollection AddSessionState(this IServiceCollection services, string nombreCockie) {
        services.AddDistributedMemoryCache();
        services.AddSession(o => {
            o.IdleTimeout = TimeSpan.FromMinutes(20);
            o.Cookie.Name = nombreCockie;
            o.Cookie.HttpOnly = true;
            o.Cookie.IsEssential = true;
        });
        services.AddHttpContextAccessor();
        return services;
    }
}