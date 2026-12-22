namespace Lynxford.Data.Tests.Model;

// Stamped on save and edited by row version at once.
internal sealed class Article : AuditableEntity<Guid, Guid>, IVersioned
{
    public string Title { get; set; } = "";
    public byte[] RowVersion { get; set; } = [];
}
