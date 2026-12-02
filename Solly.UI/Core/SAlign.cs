namespace Solly.UI.Core;

/// <summary>Alignment along an axis: text in table cells, floating elements relative to their anchor.</summary>
public enum SAlign
{
    Start,
    Center,
    End
}

/// <summary>Distribution of items along a row.</summary>
public enum SJustify
{
    Start,
    Center,
    End,
    Between
}

internal static class SAlignExtensions
{
    public static string ToCssClass(this SAlign a) => a switch
    {
        SAlign.Center => "s-ta-center",
        SAlign.End    => "s-ta-end",
        _             => "s-ta-start"
    };

    public static string ToJs(this SAlign a) => a switch
    {
        SAlign.Center => "center",
        SAlign.End    => "end",
        _             => "start"
    };
}
