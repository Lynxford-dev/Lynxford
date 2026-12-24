using System.ComponentModel.DataAnnotations;

namespace Lynxford.Notifications.Demo;

[Display(Name = "The password vault was reset", GroupName = "Safety")]
[NoticeRules(Always = true, Email = NoticeEmail.Always)]
internal sealed record VaultReset : INotice
{
    public string Title => "The password vault was reset";

    public string Text => "If it was not you, change your password now.";
}
