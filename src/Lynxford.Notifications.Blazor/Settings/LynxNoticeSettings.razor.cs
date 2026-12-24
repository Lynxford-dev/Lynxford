using Lynxford.Blazor;
using Mediator;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Notifications.Blazor;

/// <summary>For the user's profile: which notices to get on the site and by email, or no letters at all. Every switch is saved at once.</summary>
public sealed partial class LynxNoticeSettings : ComponentBase
{
    private LynxLoad<NoticeSettings> load = default!;

    [Inject] private LynxNoticeTexts Texts { get; set; } = default!;
    [Inject] private LynxActions Actions { get; set; } = default!;

    /// <summary>Leaves out the kinds this user never gets, by their role: <c>k => k.Kind != nameof(ClientHandedOver)</c>. All when not given.</summary>
    [Parameter] public Func<NoticeSetting, bool>? Show { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    // Reloaded in both cases: after a refusal the switch goes back to what holds.
    private async Task ChooseAsync(IMessage choice)
    {
        await Actions.RunAsync(choice);
        await load.ReloadAsync();
    }
}
