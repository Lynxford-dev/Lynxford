using Lynxford.Blazor;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Email.Blazor;

/// <summary>One letter of the journal: its way on the left, the letter itself on the right. True when it was sent again.</summary>
public sealed partial class EmailDialog : ComponentBase
{
    private EmailDetails? email;

    [CascadingParameter] private LynxDialogHandle Dialog { get; set; } = default!;

    /// <summary>The letter's id.</summary>
    [Parameter, EditorRequired] public Guid Id { get; set; }

    private async Task SendAgainAsync()
    {
        if (await Actions.RunAsync(new SendEmailAgain(Id), Texts.SentAgain)) Dialog.Done();
    }
}
