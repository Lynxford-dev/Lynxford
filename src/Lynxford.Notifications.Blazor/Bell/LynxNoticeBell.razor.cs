using Lynxford.Blazor;
using Lynxford.Data;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Notifications.Blazor;

/// <summary>
/// The bell for the top of the page: how many notices have come since the last look, and the list on a click. A dot stays while something
/// is unread. A new one is also shown in the corner as it comes.
/// </summary>
public sealed partial class LynxNoticeBell : ComponentBase
{
    private readonly string id = $"lynx-{Guid.NewGuid():N}";
    private NoticeCounts counts = new(0, null);
    private NoticesOf? topic;
    private long? newest;
    private int asked;
    private int rung;
    private bool open;

    [Inject] private LynxNoticeTexts Texts { get; set; } = default!;
    [Inject] private LynxTexts Common { get; set; } = default!;
    [Inject] private LynxDialogs Dialogs { get; set; } = default!;
    [Inject] private LynxToasts Toasts { get; set; } = default!;
    [Inject] private SafeSender Sender { get; set; } = default!;
    [Inject] private ICurrentUserId<Guid> User { get; set; } = default!;

    /// <summary>Only the notices of this <see cref="INotice.Scope"/> and those without one; all when not given.</summary>
    [Parameter] public string? Scope { get; set; }

    /// <summary>Shows the title of a new notice in the corner of the page.</summary>
    [Parameter] public bool Announce { get; set; } = true;

    /// <summary>Under the list: a link to a page with all of them.</summary>
    [Parameter] public RenderFragment? Footer { get; set; }

    /// <summary>CSS classes of the button.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes of the button.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        if (await User.GetAsync(default) is not { } user) return;
        // Listens first: a notice that comes while the numbers are being read is not missed.
        topic = new(user);
        StateHasChanged();
        await ReloadAsync();
    }

    private async Task ShowAllAsync()
    {
        open = false;
        await Dialogs.ShowAsync<LynxNoticesDialog>(new() { { d => d.Scope, Scope } });
    }

    private async Task ReloadAsync()
    {
        var mine = ++asked;
        var result = await Sender.SendAsync(new CountNotices(Scope));
        // The old numbers stay when the new ones do not come, and an answer that was overtaken is dropped.
        if (mine != asked || result is not Result<NoticeCounts> { IsSuccess: true, Value: var now }) return;
        counts = now;
        if (newest is { } last && now.Newest is { } notice && notice.Id > last)
        {
            rung++;
            if (Announce && !open) Toasts.Info(notice.Title);
        }
        newest = Math.Max(newest ?? 0, now.Newest?.Id ?? 0);
    }
}
