using KicktippIntegration.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace KicktippIntegration;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddKicktippClient(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.AddOptions<KicktippOptions>();
        services.TryAddTransient<KicktippAuthenticationHandler>();

        var origin = new Uri(KicktippAuthenticationHandler.DefaultBaseUrl);
        services
            .AddHttpClient<IKicktippClient, KicktippClient>(client =>
            {
                client.BaseAddress = origin;
                client.Timeout = TimeSpan.FromMinutes(2);
                client.DefaultRequestHeaders.Add("User-Agent",
                    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36");
            })
            .ConfigurePrimaryHttpMessageHandler(provider => new HttpClientHandler
            {
                AllowAutoRedirect = false,
                CookieContainer = KicktippAuthenticationHandler.CreateCookieContainer(
                    origin, provider.GetRequiredService<IOptions<KicktippOptions>>().Value.LoginCookie)
            })
            .AddHttpMessageHandler<KicktippAuthenticationHandler>();

        return services;
    }
}
