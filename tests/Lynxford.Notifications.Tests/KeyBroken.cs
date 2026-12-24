using System.ComponentModel.DataAnnotations;

namespace Lynxford.Notifications.Tests;

[Display(Name = "A key stopped working", GroupName = "Clients")]
[NoticeRules(Email = NoticeEmail.On)]
internal sealed record KeyBroken(int Client, string Title = "The key does not work") : INotice
{
    public string Link => $"/clients/{Client}";

    public string Key => $"key:{Client}";

    public string? Scope { get; init; }
}
