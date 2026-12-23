namespace Lynxford.Email.Blazor;

/// <summary>What the app's <c>IPermissionChecker</c> is asked before these pages read or send anything.</summary>
public static class EmailPermissions
{
    /// <summary>See the gallery: every letter the app can send, filled with made-up data. Nobody's letter is in it.</summary>
    public const string Samples = "lynxford.emails.samples";

    /// <summary>See the journal: who got which letter, and what was written in it unless <see cref="ILetter.KeepContent"/> is false.</summary>
    public const string Read = "lynxford.emails.read";

    /// <summary>Send a letter again, and samples to any address.</summary>
    public const string Send = "lynxford.emails.send";
}
