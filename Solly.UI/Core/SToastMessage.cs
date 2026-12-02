namespace Solly.UI.Core;

public sealed class SToastMessage
{
    public Guid Id { get; } = Guid.NewGuid();
    public string? Title { get; init; }
    public string Text { get; init; } = "";
    public SColor Color { get; init; } = SColor.Info;

    /// <summary>Auto-dismiss delay. 0 or less keeps the toast until it is dismissed.</summary>
    public int DurationMs { get; init; } = SToastService.DefaultDurationMs;

    public bool Dismissible { get; init; } = true;
    public string? ActionText { get; init; }
    public Func<Task>? OnAction { get; init; }
}
