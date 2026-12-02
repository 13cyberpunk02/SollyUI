using Microsoft.AspNetCore.Components;

namespace Solly.UI.Core;

/// <summary>
/// Base for all Solly components. Provides the common <c>Class</c>, <c>Style</c> and
/// splatted <c>Attributes</c> parameters, plus a render-stable unique id.
/// </summary>
/// <remarks>
/// Convention: <see cref="Class"/>, <see cref="Style"/> and <see cref="Attributes"/> go on the
/// component's root element — build them with <see cref="RootClass"/> and <see cref="RootStyle"/>.
/// </remarks>
public abstract class SComponentBase : ComponentBase
{
    /// <summary>Additional HTML attributes, applied to the root element.</summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    /// <summary>Extra CSS classes for the root element.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>Extra inline style for the root element.</summary>
    [Parameter] public string? Style { get; set; }

    /// <summary>Unique id, stable for the component's lifetime.</summary>
    protected string Uid { get; } = NewId();

    /// <summary>Builds the root class list: the given parts followed by <see cref="Class"/>.</summary>
    protected string RootClass(params ReadOnlySpan<string?> parts) => Css.Classes([.. parts, Class]);

    /// <summary>Builds the root style: the given declarations followed by <see cref="Style"/>.</summary>
    protected string? RootStyle(params ReadOnlySpan<string?> parts) => Css.Styles([.. parts, Style]);

    internal static string NewId() => $"s{Guid.NewGuid():N}"[..9];
}
