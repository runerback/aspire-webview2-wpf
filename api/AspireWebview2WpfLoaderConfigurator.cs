
using Microsoft.Extensions.DependencyInjection;

namespace aspire_webview2_wpf;

public static class AspireWebview2WpfLoaderConfigurator
{
    public static IServiceCollection ConfigureAspireWebview2WpfLoader(this IServiceCollection services)
    {
        services.AddTransient<IAspireUrlResolver, DefaultAspireUrlResolver>();
        services.AddTransient<IAspireWebview2WpfLoader, AspireWebview2WpfLoader>();

        return services;
    }
}