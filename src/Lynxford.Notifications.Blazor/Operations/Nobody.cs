namespace Lynxford.Notifications.Blazor;

internal static class Nobody
{
    // Read each time, in the language of the moment.
    public static Failure SignedIn => Failure.Forbidden(LynxNoticeTexts.Say("SignIn"));
}
