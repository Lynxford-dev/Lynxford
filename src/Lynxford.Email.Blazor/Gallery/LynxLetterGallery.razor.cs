using Microsoft.AspNetCore.Components;

namespace Lynxford.Email.Blazor;

/// <summary>
/// Every letter the app can send, filled with its samples and drawn as it is sent. Put it on an admin page with a height of
/// its own: it fills it.
/// </summary>
public sealed partial class LynxLetterGallery : ComponentBase
{
    private LetterInfo? current;
    private int sample;
    private string? address;

    /// <summary>The address offered for samples: usually the admin's own.</summary>
    [Parameter] public string? SampleAddress { get; set; }

    /// <inheritdoc />
    protected override void OnInitialized() => address = SampleAddress;

    private void ShowFirst(IReadOnlyList<LetterInfo> letters) => current ??= letters.Count > 0 ? letters[0] : null;

    private void Show(LetterInfo letter) => (current, sample) = (letter, 0);

    private async Task SendAsync() => await Actions.RunAsync(new SendSample(current!.Key, sample, address ?? ""), Texts.SampleSent);
}
