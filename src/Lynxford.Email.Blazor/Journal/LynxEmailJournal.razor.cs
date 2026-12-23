using Lynxford.Blazor;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Email.Blazor;

/// <summary>
/// The journal: who got which letter, what became of it and why. A click opens the letter with its whole way. Put it on an
/// admin page with a height of its own: it fills it.
/// </summary>
public sealed partial class LynxEmailJournal : ComponentBase
{
    private LynxTable<EmailSummary> table = default!;
    private string? search;
    private IReadOnlyList<string> letters = [];
    private IReadOnlyList<EmailStatus> statuses = [];
    private IReadOnlyList<LynxOption<string>> letterOptions = [];

    [Inject] private SafeSender Sender { get; set; } = default!;

    private IReadOnlyList<LynxOption<EmailStatus>> StatusOptions => [.. Enum.GetValues<EmailStatus>().Select(s => new LynxOption<EmailStatus>(s, Texts.Of(s)))];

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        // Without them only the filter is missing; the table itself says why when the caller may not look.
        var found = await Sender.SendAsync(new ListJournalLetters());
        if (found is Result<IReadOnlyList<LetterInfo>> { IsSuccess: true } known) letterOptions = [.. known.Value.Select(l => new LynxOption<string>(l.Key, l.Name))];
    }

    private async Task OpenAsync(EmailSummary email)
    {
        if (await Dialogs.ShowAsync<EmailDialog>(new() { { d => d.Id, email.Id } })) await table.ReloadAsync();
    }
}
