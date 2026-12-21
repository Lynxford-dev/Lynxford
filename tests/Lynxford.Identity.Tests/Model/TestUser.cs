namespace Lynxford.Identity.Tests.Model;

// An app's user: the Lynxford base plus a field of its own.
internal sealed class TestUser : LynxfordUser
{
    public string? FirstName { get; set; }

    protected override void Anonymize() => FirstName = null;
}
