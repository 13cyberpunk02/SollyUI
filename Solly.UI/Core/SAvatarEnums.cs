namespace Solly.UI.Core;

public enum SAvatarSize { XSmall, Small, Medium, Large, XLarge }

public enum SAvatarStatus { None, Online, Away, Busy, Offline }

internal static class SAvatarExtensions
{
    public static string ToCssClass(this SAvatarSize size) => size switch
    {
        SAvatarSize.XSmall => "s-avatar-xs",
        SAvatarSize.Small  => "s-avatar-sm",
        SAvatarSize.Large  => "s-avatar-lg",
        SAvatarSize.XLarge => "s-avatar-xl",
        _                  => "s-avatar-md"
    };

    public static int IconSize(this SAvatarSize size) => size switch
    {
        SAvatarSize.XSmall => 12,
        SAvatarSize.Small  => 14,
        SAvatarSize.Large  => 22,
        SAvatarSize.XLarge => 28,
        _                  => 18
    };

    public static string ToCssClass(this SAvatarStatus status) => status switch
    {
        SAvatarStatus.Online  => "s-status-online",
        SAvatarStatus.Away    => "s-status-away",
        SAvatarStatus.Busy    => "s-status-busy",
        SAvatarStatus.Offline => "s-status-offline",
        _                     => ""
    };
}
