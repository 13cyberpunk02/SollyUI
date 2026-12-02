using Bunit;
using Microsoft.AspNetCore.Components;
using Solly.UI;
using Solly.UI.Core.Interop;

namespace SollyUI.Tests;

/// <summary>
/// Base context for component tests: registers SollyUI services and the JS module.
/// </summary>
/// <remarks>
/// JS interop runs in loose mode — unconfigured calls return default instead of throwing,
/// so components that register handles (portal, dismiss, focus trap) render without a browser.
/// The theme functions are set up explicitly because their results drive the theme service.
/// </remarks>
public abstract class SollyTestContext : BunitContext
{
    protected SollyTestContext()
    {
        Services.AddSollyUI();
        JSInterop.Mode = JSRuntimeMode.Loose;

        Module = JSInterop.SetupModule(SollyInterop.ModulePath);
        Module.Mode = JSRuntimeMode.Loose;
        Module.Setup<string?>("getStoredTheme", _ => true).SetResult(null);
        Module.Setup<string?>("getSystemTheme", _ => true).SetResult("dark");
        Module.Setup<int[]?>("getStoredPalette", _ => true).SetResult(null);
    }

    /// <summary>The mocked <c>solly.js</c> module; inspect <c>Module.Invocations</c> in tests.</summary>
    protected BunitJSModuleInterop Module { get; }

    /// <summary>Disambiguates Render&lt;T&gt;(Action&lt;...&gt;) from Render(RenderFragment).</summary>
    protected IRenderedComponent<T> RenderC<T>(
        Action<ComponentParameterCollectionBuilder<T>> configure) where T : IComponent
        => Render(configure);
}
