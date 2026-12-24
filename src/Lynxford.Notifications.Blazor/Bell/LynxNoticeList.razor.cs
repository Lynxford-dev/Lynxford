using Lynxford.Blazor;
using Lynxford.Data;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Notifications.Blazor;

/// <summary>
/// The signed-in user's notices, the newest first: what the bell opens, and a page of its own. A click on a notice reads it; a shared one
/// is closed only by its button, because that closes it for the others too.
/// </summary>
public sealed partial class LynxNoticeList : ComponentBase
{
    private const int Step = 20;

    private LynxLoad<IReadOnlyList<NoticeItem>> load = default!;
    private NoticesOf? topic;
    private int take = Step;

    [Inject] private LynxNoticeTexts Texts { get; set; } = default!;
    [Inject] private LynxTexts Common { get; set; } = default!;
    [Inject] private LynxActions Actions { get; set; } = default!;
    [Inject] private SafeSender Sender { get; set; } = default!;
    [Inject] private TimeProvider Time { get; set; } = default!;
    [Inject] private ICurrentUserId<Guid> User { get; set; } = default!;

    /// <summary>Only the notices of this <see cref="INotice.Scope"/> and those without one; all when not given.</summary>
    [Parameter] public string? Scope { get; set; }

    /// <summary>Leaves out what is read.</summary>
    [Parameter] public bool UnreadOnly { get; set; }

    /// <summary>The user follows the link of a notice.</summary>
    [Parameter] public EventCallback OnLeave { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        if (await User.GetAsync(default) is { } user) topic = new(user);
    }

    // Quietly: if it fails, the number on the bell stays, and that is all.
    private async Task SeeAsync() => await Sender.SendAsync(new SeeNotices(Scope));

    private async Task ReadAsync(NoticeItem notice)
    {
        await Actions.RunAsync(new ReadNotice(notice.Id));
        await load.ReloadAsync();
    }

    private async Task ReadAllAsync()
    {
        await Actions.RunAsync(new ReadAllNotices(Scope));
        await load.ReloadAsync();
    }

    private async Task FollowAsync(NoticeItem notice)
    {
        if (notice is { Shared: false, ReadAt: null }) await Sender.SendAsync(new ReadNotice(notice.Id));
        await OnLeave.InvokeAsync();
    }

    private string When(DateTime utc)
    {
        var zone = Common.TimeZone ?? TimeZoneInfo.Local;
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);
        var today = TimeZoneInfo.ConvertTime(Time.GetUtcNow(), zone).Date;
        return local.ToString(local.Date == today ? "t" : "g", Common.Culture);
    }
}
