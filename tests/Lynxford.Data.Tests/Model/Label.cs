namespace Lynxford.Data.Tests.Model;

// Its unique indexes say what to tell the user.
internal sealed class Label
{
    public const string Taken = "A label with this name already exists.";
    public const string HashTaken = "A label with this hash already exists.";

    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? NameHash { get; set; }
}
