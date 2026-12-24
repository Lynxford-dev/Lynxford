using System.ComponentModel.DataAnnotations;

namespace Lynxford.Notifications.Demo;

[Display(Name = "A client is waiting for an answer", GroupName = "Clients")]
[NoticeRules(Email = NoticeEmail.Off)]
internal sealed record ChatWaiting(string Client) : INotice
{
    public string Title => $"{Client} has written";

    public string Link => $"/chats/{Client}";

    public string Key => $"chat:{Client}";
}
