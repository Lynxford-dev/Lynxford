using System.ComponentModel.DataAnnotations;

namespace Lynxford.Notifications.Tests;

[Display(Name = "The vault was reset", GroupName = "Security")]
[NoticeRules(Always = true, Email = NoticeEmail.Always)]
internal sealed record VaultReset : INotice
{
    public string Title => "The vault was reset";
}
