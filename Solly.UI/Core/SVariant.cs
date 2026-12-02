namespace Solly.UI.Core;

/// <summary>Button style.</summary>
public enum SVariant
{
    Default,
    Primary,
    Ghost,
    Danger
}

internal static class SVariantExtensions
{
    public static string ToCssClass(this SVariant v) => v switch
    {
        SVariant.Primary => "s-v-primary",
        SVariant.Ghost   => "s-v-ghost",
        SVariant.Danger  => "s-v-danger",
        _                => "s-v-default"
    };
}
