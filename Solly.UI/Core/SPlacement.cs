namespace Solly.UI.Core;

/// <summary>Side of the anchor a floating element is placed on.</summary>
public enum SPlacement
{
    Top,
    Bottom,
    Left,
    Right
}

internal static class SPlacementExtensions
{
    public static string ToJs(this SPlacement p) => p switch
    {
        SPlacement.Top   => "top",
        SPlacement.Left  => "left",
        SPlacement.Right => "right",
        _                => "bottom"
    };
}
