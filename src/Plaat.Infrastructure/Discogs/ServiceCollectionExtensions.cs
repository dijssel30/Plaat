using Microsoft.Extensions.DependencyInjection;

namespace Plaat.Infrastructure.Discogs;

public static class ServiceCollectionExtensions
{
    public static void AddDiscogsClient(this IServiceCollection services)
    {
        services.AddDiscogsApiClient(options =>
            {
                options.UserAgent = "Plaat/1.0";
            })
            .WithPatAuthentication();

        services.AddSingleton<IDiscogsService, DiscogsService>();
    }
}
