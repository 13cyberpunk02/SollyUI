namespace Solly.UI.Core;

public enum STheme
{
    Dark,
    Light,
    /// <summary>Follow the operating-system preference.</summary>
    Auto
}

internal static class SThemeExtensions
{
    public static string ToJs(this STheme t) => t switch
    {
        STheme.Light => "light",
        STheme.Auto  => "auto",
        _            => "dark"
    };

    public static STheme? ParseTheme(string? value) => value switch
    {
        "dark"  => STheme.Dark,
        "light" => STheme.Light,
        "auto"  => STheme.Auto,
        _       => null
    };
}
