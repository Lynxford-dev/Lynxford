using Lynxford.Blazor;

namespace Lynxford.Email.Blazor;

internal static class Tones
{
    public static LynxTone Of(EmailStatus status) => status switch
    {
        EmailStatus.Sent or EmailStatus.Delivered => LynxTone.Success,
        EmailStatus.Queued => LynxTone.Info,
        EmailStatus.Expired => LynxTone.Warning,
        _ => LynxTone.Danger,
    };

    public static string ClassOf(EmailStatus status) => Of(status) switch
    {
        LynxTone.Success => "lynx-tone--success",
        LynxTone.Info => "lynx-tone--info",
        LynxTone.Warning => "lynx-tone--warning",
        _ => "lynx-tone--danger",
    };
}
