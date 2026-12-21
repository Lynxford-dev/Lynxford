namespace Lynxford.Data.Tests.Model;

// Not soft-deleted: removing it really deletes the row. Its name is unique.
internal sealed class Tag
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
