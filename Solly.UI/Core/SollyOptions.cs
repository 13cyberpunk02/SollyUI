namespace Solly.UI.Core;

/// <summary>Library-wide defaults, configured via <c>AddSollyUI(o =&gt; ...)</c>.</summary>
public sealed class SollyOptions
{
    /// <summary>Initial theme, used until the user picks one (the choice is persisted in localStorage).</summary>
    public STheme Theme { get; set; } = STheme.Dark;

    /// <summary>Initial accent palette. Teal by default.</summary>
    public SPalette Palette { get; set; } = SPalette.Teal;

    /// <summary>Custom hue 0–360, used when <see cref="Palette"/> is <see cref="SPalette.Custom"/>.</summary>
    public int Hue { get; set; } = 173;

    /// <summary>Custom saturation 0–100, used when <see cref="Palette"/> is <see cref="SPalette.Custom"/>.</summary>
    public int Saturation { get; set; } = 100;

    /// <summary>Custom lightness 0–100, used when <see cref="Palette"/> is <see cref="SPalette.Custom"/>.</summary>
    public int Lightness { get; set; } = 47;

    internal (int H, int S, int L) InitialPalette =>
        Palette == SPalette.Custom ? (Hue, Saturation, Lightness) : Palette.ToHsl();
}
