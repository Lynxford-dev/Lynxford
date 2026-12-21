namespace Lynxford.Data.Tests.Model;

// The usual entity: the auditable base plus soft delete.
internal sealed class Note : AuditableEntity<Guid, Guid>, ISoftDelete
{
    public string Text { get; set; } = "";
    public Address Address { get; set; } = new();
    public List<Comment> Comments { get; } = [];
    public List<Attachment> Attachments { get; } = [];
    public DateTime? DeletedAt { get; set; }
}
