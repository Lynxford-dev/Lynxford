namespace Lynxford.Identity;

/// <summary>
/// The platform role every app on Lynxford has: who runs the system, not what a user does in it. An app adds its own
/// through <c>ApplyLynxfordIdentity</c>. Roles inside a company are not Identity roles.
/// </summary>
public static class LynxfordRoles
{
    /// <summary>Runs the platform: users, settings, everything.</summary>
    public const string Admin = "Admin";

    internal static readonly string[] All = [Admin];
}
