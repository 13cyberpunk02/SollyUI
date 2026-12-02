using Microsoft.JSInterop;

namespace Solly.UI.Core.Interop;

/// <summary>
/// A JS-side resource (event listeners, moved DOM node, scroll lock…) returned by
/// <see cref="SollyInterop"/>. Disposing it calls the JS <c>dispose()</c> and releases the reference.
/// Safe to dispose more than once and after the circuit is gone.
/// </summary>
public sealed class JsHandle : IAsyncDisposable
{
    private IJSObjectReference? _reference;

    internal JsHandle(IJSObjectReference reference) => _reference = reference;

    public async ValueTask DisposeAsync()
    {
        var reference = Interlocked.Exchange(ref _reference, null);
        if (reference is null) return;

        try
        {
            await reference.InvokeVoidAsync("dispose");
        }
        catch (Exception ex) when (SollyInterop.IsIgnorable(ex) || ex is JSException)
        {
        }

        try
        {
            await reference.DisposeAsync();
        }
        catch (Exception ex) when (SollyInterop.IsIgnorable(ex) || ex is JSException)
        {
        }
    }
}

public static class JsHandleExtensions
{
    /// <summary>Disposes the handle if there is one. Use as <c>await _h.ReleaseAsync(); _h = null;</c></summary>
    public static ValueTask ReleaseAsync(this JsHandle? handle) =>
        handle?.DisposeAsync() ?? ValueTask.CompletedTask;
}
