using System.ComponentModel.DataAnnotations;

namespace Lynxford.Notifications.Demo;

[Display(Name = "A client's key stopped working", Description = "Reports of this client cannot be sent", GroupName = "Clients")]
[NoticeRules(Email = NoticeEmail.On)]
internal sealed record KeyBroken(string Client) : INotice
{
    public string Title => $"{Client}: the key does not work";

    public string Text => "The tax office refuses it. Upload a new one.";

    public string Link => $"/clients/{Client}";

    public string Key => $"key:{Client}";
}
