using System.ComponentModel.DataAnnotations;

namespace Lynxford.Notifications.Tests;

[Display(Name = "A new message", GroupName = "Chats")]
[NoticeRules(Email = NoticeEmail.Off)]
internal sealed record NewMessage(int Chat) : INotice
{
    public string Title => "New message";

    public string Key => $"chat:{Chat}";
}
