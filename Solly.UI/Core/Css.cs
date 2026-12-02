using System.Globalization;
using System.Text;

namespace Solly.UI.Core;

/// <summary>Helpers for building class and style attribute values.</summary>
internal static class Css
{
    /// <summary>Joins non-empty class names with a single space.</summary>
    public static string Classes(params ReadOnlySpan<string?> parts)
    {
        var sb = new StringBuilder();
        foreach (var p in parts)
        {
            if (string.IsNullOrWhiteSpace(p)) continue;
            if (sb.Length > 0) sb.Append(' ');
            sb.Append(p.Trim());
        }
        return sb.ToString();
    }

    /// <summary>Joins non-empty declarations, making sure each ends with ';'. Null when empty.</summary>
    public static string? Styles(params ReadOnlySpan<string?> parts)
    {
        var sb = new StringBuilder();
        foreach (var p in parts)
        {
            if (string.IsNullOrWhiteSpace(p)) continue;
            var s = p.Trim();
            sb.Append(s);
            if (!s.EndsWith(';')) sb.Append(';');
        }
        return sb.Length == 0 ? null : sb.ToString();
    }

    /// <summary>Formats a number for CSS (invariant culture, up to 2 decimals).</summary>
    public static string Num(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Formats a number for HTML attributes such as min/max/step (invariant, full precision).</summary>
    public static string Attr(double value) => value.ToString("0.###########", CultureInfo.InvariantCulture);
}
