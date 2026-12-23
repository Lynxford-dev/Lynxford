namespace Lynxford.Email.Blazor;

/// <summary>What the app's <c>IPermissionChecker</c> is asked before these pages read or send anything.</summary>
public static class EmailPermissions
{
    /// <summary>See the letters and the journal, with every code and reset link in it: as good as access to every account.</summary>
    public const string Read = "lynxford.emails.read";

    /// <summary>Send a letter again, and samples to any address.</summary>
    public const string Send = "lynxford.emails.send";
}
