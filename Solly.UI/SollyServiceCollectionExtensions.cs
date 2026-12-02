using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Solly.UI.Core;
using Solly.UI.Core.Interop;

namespace Solly.UI;

public static class SollyServiceCollectionExtensions
{
    /// <summary>Registers SollyUI services: JS interop, theme and toast services.</summary>
    public static IServiceCollection AddSollyUI(this IServiceCollection services,
        Action<SollyOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = services.AddOptions<SollyOptions>();
        if (configure is not null) options.Configure(configure);

        services.TryAddScoped<SollyInterop>();
        services.TryAddScoped<SollyThemeService>();
        services.TryAddScoped<SToastService>();
        return services;
    }
}
