namespace Lynxford.Notifications.Blazor;

/// <summary>What the app's <c>IPermissionChecker</c> is asked before these components read or change anything.</summary>
public static class NoticePermissions
{
    /// <summary>Read one's own notices and choose what to get. For everybody who is signed in: nobody else's can be reached with it.</summary>
    public const string Own = "lynxford.notifications.own";
}
