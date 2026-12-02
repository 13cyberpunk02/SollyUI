using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;

namespace Solly.UI.Core.Interop;

/// <summary>
/// Typed access to <c>solly.js</c>. Scoped service; the module is imported lazily on first use.
/// </summary>
/// <remarks>
/// All calls are failure-tolerant: a disconnected circuit, a disposed runtime, cancellation or
/// prerendering never throw into components. Genuine JS errors are logged as warnings and the call
/// returns its default (no-op / null handle).
/// </remarks>
public sealed class SollyInterop : IAsyncDisposable, IDisposable
{
    /// <summary>Path of the ES module, relative to the app base.</summary>
    public const string ModulePath = "./_content/SollyUI/solly.js";

    private readonly IJSRuntime _js;
    private readonly ILogger _logger;
    private Task<IJSObjectReference>? _module;

    public SollyInterop(IJSRuntime js, ILogger<SollyInterop>? logger = null)
    {
        _js = js;
        _logger = logger ?? NullLogger<SollyInterop>.Instance;
    }

    private Task<IJSObjectReference> Module =>
        _module ??= _js.InvokeAsync<IJSObjectReference>("import", ModulePath).AsTask();

    // ---------------------------------------------------------------- general

    /// <summary>Loads the module and installs document-level behaviour (button glow). Idempotent.</summary>
    public ValueTask InitAsync()
    {
        if (_initRequested) return ValueTask.CompletedTask;
        _initRequested = true;
        return InvokeVoidAsync("init");
    }

    private bool _initRequested;

    public ValueTask FocusAsync(ElementReference element) => InvokeVoidAsync("focusEl", element);

    /// <summary>Sets the checkbox's <c>indeterminate</c> property (announced as "mixed").</summary>
    public ValueTask SetIndeterminateAsync(ElementReference checkbox, bool value) =>
        InvokeVoidAsync("setIndeterminate", checkbox, value);

    /// <summary>Scrolls the child of <paramref name="container"/> marked <c>data-sidx="{index}"</c> into view.</summary>
    public ValueTask ScrollItemIntoViewAsync(ElementReference container, int index) =>
        InvokeVoidAsync("scrollItemIntoView", container, index);

    // ---------------------------------------------------------------- floating elements

    /// <summary>Positions a fixed element next to an anchor, flipping to the opposite side if it doesn't fit.</summary>
    /// <remarks><c>fitHeight</c> constrains max-height to the available space (dropdown lists).</remarks>
    public ValueTask PositionAsync(ElementReference element, ElementReference anchor,
        SPlacement placement = SPlacement.Bottom, SAlign align = SAlign.Start, int gap = 6, bool fitHeight = false) =>
        InvokeVoidAsync("position", element, anchor, new PositionOptions(placement.ToJs(), align.ToJs(), gap, fitHeight));

    /// <summary>Moves an element to &lt;body&gt;. Disposing puts it back (or removes it when <paramref name="restore"/> is false).</summary>
    public ValueTask<JsHandle?> PortalAsync(ElementReference element, bool restore = true) =>
        InvokeHandleAsync("portal", element, restore);

    /// <summary>Calls <c>OnDismissAsync</c> on outside pointer-down, Escape, scroll or resize.</summary>
    public ValueTask<JsHandle?> RegisterDismissAsync<T>(ElementReference root, ElementReference panel,
        DotNetObjectReference<T> target) where T : class =>
        InvokeHandleAsync("registerDismiss", root, panel, target);

    /// <summary>Keeps Tab focus inside <paramref name="element"/>; calls <c>OnEscapeAsync</c> on Escape.</summary>
    public ValueTask<JsHandle?> TrapFocusAsync<T>(ElementReference element, DotNetObjectReference<T> target)
        where T : class =>
        InvokeHandleAsync("trapFocus", element, target);

    /// <summary>Locks page scrolling. Nested locks are reference-counted.</summary>
    public ValueTask<JsHandle?> LockScrollAsync() => InvokeHandleAsync("lockScroll");

    // ---------------------------------------------------------------- behaviours

    public ValueTask<JsHandle?> AutoGrowAsync(ElementReference textarea) => InvokeHandleAsync("autoGrow", textarea);

    /// <summary>
    /// Keeps arrows, Space, Home/End and PageUp/PageDown on <paramref name="element"/> from scrolling the page.
    /// Use on widgets that handle those keys themselves (comboboxes, grids).
    /// </summary>
    public ValueTask<JsHandle?> PreventScrollKeysAsync(ElementReference element) =>
        InvokeHandleAsync("preventScrollKeys", element);

    /// <summary>Calls <c>OnHotkeyAsync</c> when the combo (e.g. "mod+k") is pressed.</summary>
    public ValueTask<JsHandle?> RegisterHotkeyAsync<T>(DotNetObjectReference<T> target, string combo)
        where T : class =>
        InvokeHandleAsync("registerHotkey", target, combo);

    /// <summary>Calls <c>OnPickAsync(x, y)</c> with normalized coordinates while dragging over the field.</summary>
    public ValueTask<JsHandle?> ColorFieldAsync<T>(ElementReference field, DotNetObjectReference<T> target)
        where T : class =>
        InvokeHandleAsync("colorField", field, target);

    /// <summary>Drag-resizes <paramref name="pane"/>; calls <c>OnResizedAsync(size)</c> on release.</summary>
    public ValueTask<JsHandle?> SplitterAsync<T>(ElementReference handle, ElementReference container,
        ElementReference pane, DotNetObjectReference<T> target, bool vertical, double min, double max)
        where T : class =>
        InvokeHandleAsync("splitter", handle, container, pane, target, vertical, min, max);

    /// <summary>Calls <c>OnSwipeAsync("left" | "right")</c> on horizontal swipes.</summary>
    public ValueTask<JsHandle?> SwipeAsync<T>(ElementReference element, DotNetObjectReference<T> target)
        where T : class =>
        InvokeHandleAsync("swipe", element, target);

    // ---------------------------------------------------------------- theme

    public ValueTask SetThemeAsync(STheme theme, bool persist = true) =>
        InvokeVoidAsync("setTheme", theme.ToJs(), persist);

    public async ValueTask<STheme?> GetStoredThemeAsync() =>
        SThemeExtensions.ParseTheme(await InvokeAsync<string>("getStoredTheme"));

    /// <summary>The OS colour-scheme preference; dark when it can't be determined.</summary>
    public async ValueTask<STheme> GetSystemThemeAsync() =>
        await InvokeAsync<string>("getSystemTheme") == "light" ? STheme.Light : STheme.Dark;

    public ValueTask SetPaletteAsync(int h, int s, int l, bool persist = true) =>
        InvokeVoidAsync("setPalette", h, s, l, persist);

    public async ValueTask<(int H, int S, int L)?> GetStoredPaletteAsync() =>
        await InvokeAsync<int[]>("getStoredPalette") is [var h, var s, var l] ? (h, s, l) : null;

    // ---------------------------------------------------------------- plumbing

    private async ValueTask InvokeVoidAsync(string identifier, params object?[] args)
    {
        try
        {
            var module = await Module;
            await module.InvokeVoidAsync(identifier, args);
        }
        catch (Exception ex) when (IsIgnorable(ex))
        {
        }
        catch (JSException ex)
        {
            _logger.LogWarning(ex, "solly.js: '{Function}' failed", identifier);
        }
    }

    private async ValueTask<T?> InvokeAsync<T>(string identifier, params object?[] args)
    {
        try
        {
            var module = await Module;
            return await module.InvokeAsync<T?>(identifier, args);
        }
        catch (Exception ex) when (IsIgnorable(ex))
        {
            return default;
        }
        catch (JSException ex)
        {
            _logger.LogWarning(ex, "solly.js: '{Function}' failed", identifier);
            return default;
        }
    }

    private async ValueTask<JsHandle?> InvokeHandleAsync(string identifier, params object?[] args)
    {
        var reference = await InvokeAsync<IJSObjectReference>(identifier, args);
        return reference is null ? null : new JsHandle(reference);
    }

    /// <summary>
    /// Failures that are expected during normal operation: the circuit went away, the runtime was
    /// disposed, the call was cancelled, or JS interop isn't available yet (prerendering).
    /// </summary>
    internal static bool IsIgnorable(Exception ex) =>
        ex is JSDisconnectedException or ObjectDisposedException or OperationCanceledException
            or InvalidOperationException;

    public async ValueTask DisposeAsync()
    {
        if (_module is null) return;
        try
        {
            var module = await _module;
            await module.DisposeAsync();
        }
        catch (Exception ex) when (IsIgnorable(ex) || ex is JSException)
        {
        }
    }

    /// <summary>
    /// For containers disposed synchronously (e.g. test hosts). The JS module can't be released
    /// without awaiting; the browser frees it with the page.
    /// </summary>
    public void Dispose() => _module = null;

    private sealed record PositionOptions(string Placement, string Align, int Gap, bool Fit);
}
