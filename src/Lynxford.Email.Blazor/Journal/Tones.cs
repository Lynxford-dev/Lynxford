namespace Lynxford.Email.Blazor;

internal static class Tones
{
    public static string ClassOf(EmailStatus status) => status switch
    {
        EmailStatus.Sent or EmailStatus.Delivered => "lynx-tone--success",
        EmailStatus.Queued => "lynx-tone--info",
        EmailStatus.Expired => "lynx-tone--warning",
        _ => "lynx-tone--danger",
    };
}
