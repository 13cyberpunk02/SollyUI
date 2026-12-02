namespace Solly.UI.Core;

/// <summary>Queue of toast notifications rendered by <c>SToastHost</c>. Scoped per user/circuit.</summary>
public sealed class SToastService
{
    public const int DefaultDurationMs = 4000;
    public const int ErrorDurationMs = 7000;

    private readonly List<SToastMessage> _items = [];
    private readonly Lock _lock = new();

    /// <summary>Snapshot of the current toasts.</summary>
    public IReadOnlyList<SToastMessage> Items
    {
        get
        {
            lock (_lock) return [.. _items];
        }
    }

    public event Action? Changed;

    public Guid Show(SToastMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        lock (_lock) _items.Add(message);
        Changed?.Invoke();
        return message.Id;
    }

    public Guid Info(string text, string? title = null) =>
        Show(new SToastMessage { Text = text, Title = title, Color = SColor.Info });

    public Guid Success(string text, string? title = null) =>
        Show(new SToastMessage { Text = text, Title = title, Color = SColor.Success });

    public Guid Warning(string text, string? title = null) =>
        Show(new SToastMessage { Text = text, Title = title, Color = SColor.Warning });

    public Guid Error(string text, string? title = null) =>
        Show(new SToastMessage { Text = text, Title = title, Color = SColor.Error, DurationMs = ErrorDurationMs });

    public void Remove(Guid id)
    {
        int removed;
        lock (_lock) removed = _items.RemoveAll(x => x.Id == id);
        if (removed > 0) Changed?.Invoke();
    }

    public void Clear()
    {
        lock (_lock)
        {
            if (_items.Count == 0) return;
            _items.Clear();
        }
        Changed?.Invoke();
    }
}
