namespace Solly.UI.Core;

/// <summary>Built-in accent palettes. Each is an HSL triple.</summary>
public enum SPalette
{
    /// <summary>Neon teal — the default.</summary>
    Teal,
    Cyan,
    Violet,
    Magenta,
    Amber,
    Lime,
    /// <summary>Use <see cref="SollyOptions.Hue"/>, <see cref="SollyOptions.Saturation"/> and <see cref="SollyOptions.Lightness"/>.</summary>
    Custom
}

public static class SPaletteExtensions
{
    /// <summary>HSL values of a built-in palette. <see cref="SPalette.Custom"/> returns the default teal.</summary>
    public static (int H, int S, int L) ToHsl(this SPalette palette) => palette switch
    {
        SPalette.Cyan    => (190, 100, 50),
        SPalette.Violet  => (265, 100, 65),
        SPalette.Magenta => (320, 100, 62),
        SPalette.Amber   => (38, 100, 55),
        SPalette.Lime    => (95, 85, 55),
        _                => (173, 100, 47),
    };
}
