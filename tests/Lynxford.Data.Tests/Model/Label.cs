namespace Lynxford.Data.Tests.Model;

// Its unique index says what to tell the user.
internal sealed class Label
{
    public const string Taken = "A label with this name already exists.";

    public int Id { get; set; }
    public string Name { get; set; } = "";
}
