namespace Lynxford.Data.Tests.Model;

// Not soft-deleted: removing it really deletes the row. Its name is unique, and its edits are checked by row version.
internal sealed class Tag : IVersioned
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public byte[] RowVersion { get; set; } = [];
}
