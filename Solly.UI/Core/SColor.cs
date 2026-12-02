using Solly.UI.Icons;

namespace Solly.UI.Core;

/// <summary>Semantic colour used by alerts, badges, chips, toasts, progress bars and timeline items.</summary>
public enum SColor
{
    /// <summary>The theme accent (palette hue).</summary>
    Accent,
    Neutral,
    Info,
    Success,
    Warning,
    Error
}

internal static class SColorExtensions
{
    /// <summary>Lower-case key used in CSS modifier classes, e.g. <c>s-alert-success</c>.</summary>
    public static string Key(this SColor color) => color switch
    {
        SColor.Neutral => "neutral",
        SColor.Info    => "info",
        SColor.Success => "success",
        SColor.Warning => "warning",
        SColor.Error   => "error",
        _              => "accent"
    };

    /// <summary>Default status icon for the colour.</summary>
    public static string Icon(this SColor color) => color switch
    {
        SColor.Success => SIcons.CircleCheck,
        SColor.Warning => SIcons.TriangleAlert,
        SColor.Error   => SIcons.CircleAlert,
        _              => SIcons.CircleInfo
    };
}
