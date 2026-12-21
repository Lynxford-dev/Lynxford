namespace Lynxford.Data.Tests.Model;

// Every supported type in an encrypted column, plus a plain lookup hash of the phone.
internal sealed class Person
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Phone { get; set; }
    public string? PhoneHash { get; set; }
    public bool? Pensioner { get; set; }
    public long TelegramId { get; set; }
    public DateOnly? BornOn { get; set; }
}
