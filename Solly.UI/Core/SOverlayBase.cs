using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Solly.UI.Core.Interop;

namespace Solly.UI.Core;

/// <summary>
/// Shared lifecycle for full-screen overlays (modal, drawer, command palette):
/// mount → animate in → portal / scroll lock / focus trap; and the reverse on close.
/// Supports both <c>@bind-Open</c> and the imperative <see cref="OpenAsync"/> / <see cref="CloseAsync"/>.
/// </summary>
/// <remarks>
/// Derived components render their markup only while <see cref="IsRendered"/>, toggle the
/// "s-in"/"s-out" animation class with <see cref="IsVisible"/>, and set <see cref="OverlayElement"/>
/// (moved to &lt;body&gt;) and <see cref="FocusElement"/> (focus-trap root) via <c>@ref</c>.
/// Overrides of <see cref="OnAfterRenderAsync"/> must call the base implementation.
/// </remarks>
public abstract class SOverlayBase : SComponentBase, IAsyncDisposable
{
    private DotNetObjectReference<SOverlayBase>? _self;
    private JsHandle? _portal;
    private JsHandle? _scrollLock;
    private JsHandle? _focusTrap;
    private bool? _lastOpenParam;
    private bool _setupPending;
    private bool _closing;

    [Inject] protected SollyInterop Interop { get; set; } = default!;

    /// <summary>Supports <c>@bind-Open</c>.</summary>
    [Parameter] public bool Open { get; set; }
    [Parameter] public EventCallback<bool> OpenChanged { get; set; }

    /// <summary>Show the close button and allow Escape / backdrop to close.</summary>
    [Parameter] public bool Closable { get; set; } = true;

    /// <summary>Close when the backdrop is clicked (requires <see cref="Closable"/>).</summary>
    [Parameter] public bool CloseOnBackdrop { get; set; } = true;

    /// <summary>Called before a user-initiated close; return false to keep the overlay open.</summary>
    [Parameter] public Func<Task<bool>>? OnClosing { get; set; }

    /// <summary>Element moved to &lt;body&gt; while open.</summary>
    protected ElementReference OverlayElement;

    /// <summary>Element that receives the focus trap.</summary>
    protected ElementReference FocusElement;

    /// <summary>The markup is in the DOM (including during the closing animation).</summary>
    protected bool IsRendered { get; private set; }

    /// <summary>The "in" animation state.</summary>
    protected bool IsVisible { get; private set; }

    public bool IsOpen => IsRendered && !_closing;

    /// <summary>Must match the CSS exit transition.</summary>
    protected virtual int AnimationMs => 160;

    protected virtual bool UsesPortal => true;
    protected virtual bool LocksScroll => true;

    protected override async Task OnParametersSetAsync()
    {
        if (_lastOpenParam == Open) return;
        var first = _lastOpenParam is null;
        _lastOpenParam = Open;
        if (first && !Open) return;

        // the parent drives the state: don't echo OpenChanged, don't ask OnClosing
        if (Open) await ShowCoreAsync(notify: false);
        else await HideCoreAsync(notify: false, ask: false);
    }

    public Task OpenAsync() => ShowCoreAsync(notify: true);

    public Task CloseAsync() => HideCoreAsync(notify: true, ask: true);

    /// <summary>Called by the focus trap when Escape is pressed.</summary>
    [JSInvokable]
    public Task OnEscapeAsync() => Closable ? CloseAsync() : Task.CompletedTask;

    protected Task OnBackdropClickAsync() =>
        Closable && CloseOnBackdrop ? CloseAsync() : Task.CompletedTask;

    /// <summary>Runs after the overlay became visible.</summary>
    protected virtual Task OnOpenedAsync() => Task.CompletedTask;

    /// <summary>
    /// Runs synchronously before the overlay is first rendered. Reset state here, not in
    /// <see cref="OnOpenedAsync"/>: input that arrives while opening must not be overwritten.
    /// </summary>
    protected virtual void OnOpening() { }

    /// <summary>Runs after the overlay was removed from the DOM.</summary>
    protected virtual Task OnClosedAsync() => Task.CompletedTask;

    private async Task ShowCoreAsync(bool notify)
    {
        if (IsRendered) return;
        OnOpening();

        IsRendered = true;
        _setupPending = true;
        StateHasChanged();

        // let the element mount in its "out" state, then flip the class to animate in
        await Task.Yield();
        IsVisible = true;
        StateHasChanged();

        await OnOpenedAsync();
        if (notify) await OpenChanged.InvokeAsync(true);
    }

    private async Task HideCoreAsync(bool notify, bool ask)
    {
        if (!IsRendered || _closing) return;
        if (ask && OnClosing is not null && !await OnClosing()) return;

        _closing = true;
        try
        {
            IsVisible = false;
            StateHasChanged();

            await _focusTrap.ReleaseAsync();
            _focusTrap = null;
            await _scrollLock.ReleaseAsync();
            _scrollLock = null;

            await Task.Delay(AnimationMs);

            // put the element back before Blazor removes it
            await _portal.ReleaseAsync();
            _portal = null;

            IsRendered = false;
            _setupPending = false;
            StateHasChanged();
        }
        finally
        {
            _closing = false;
        }

        await OnClosedAsync();
        if (notify) await OpenChanged.InvokeAsync(false);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_setupPending || !IsRendered) return;
        _setupPending = false;

        _self ??= DotNetObjectReference.Create(this);
        if (UsesPortal) _portal = await Interop.PortalAsync(OverlayElement);
        if (LocksScroll) _scrollLock = await Interop.LockScrollAsync();
        _focusTrap = await Interop.TrapFocusAsync(FocusElement, _self);
    }

    public async ValueTask DisposeAsync()
    {
        await DisposeAsyncCore();
        GC.SuppressFinalize(this);
    }

    protected virtual async ValueTask DisposeAsyncCore()
    {
        await _focusTrap.ReleaseAsync();
        await _scrollLock.ReleaseAsync();
        await _portal.ReleaseAsync();
        _focusTrap = _scrollLock = _portal = null;
        _self?.Dispose();
    }
}
