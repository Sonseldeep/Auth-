using Auth.Api.Services;

namespace Auth.Api.Extensions;


public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddTransient<TokenProvider>();
        services.AddMemoryCache();
        services.AddScoped<UserContext>();

        return services;
    }
}