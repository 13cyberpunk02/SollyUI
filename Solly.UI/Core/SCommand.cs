namespace Solly.UI.Core;

/// <summary>An entry of the command palette.</summary>
public sealed record SCommand
{
    public string Title { get; init; } = "";
    public string? Group { get; init; }
    public string? Icon { get; init; }
    public string? Shortcut { get; init; }
    public string? Description { get; init; }

    /// <summary>Extra text matched by search but not displayed (aliases, keywords).</summary>
    public string? Keywords { get; init; }

    public Func<Task>? OnInvoke { get; init; }

    /// <summary>Navigation target; used if <see cref="OnInvoke"/> is null.</summary>
    public string? Href { get; init; }

    public bool Disabled { get; init; }
}
