using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Lynxford.Blazor;

/// <summary>
/// A place to drop files on or to click and choose them. It checks the kind and the size and hands the files to
/// <see cref="OnFiles"/>; while that runs it is busy and takes no more. In a form it is <see cref="LynxFormField.PageOnly"/>, unless
/// the operation carries the file.
/// </summary>
public sealed partial class LynxFiles : LynxField
{
    private bool busy;
    // The form has stopped once because of the file that was not taken.
    private bool told;
    private TaskCompletionSource? reading;
    // Set for the code that OnFiles runs: a form saved from there must not wait for OnFiles to end.
    private static readonly AsyncLocal<LynxFiles?> Handing = new();

    [Inject] private LynxTexts Texts { get; set; } = default!;
    [Inject] private PageGuard Guard { get; set; } = default!;

    /// <summary>Takes the files. Read them here: <c>file.OpenReadStream(maxSize)</c>.</summary>
    [Parameter, EditorRequired] public EventCallback<IReadOnlyList<IBrowserFile>> OnFiles { get; set; }

    /// <summary>The kinds taken, as in HTML: <c>.pdf,.docx,image/*</c>. Checked for dropped files too.</summary>
    [Parameter] public string? Accept { get; set; }

    /// <summary>The largest file, in megabytes.</summary>
    [Parameter] public int MaxMegabytes { get; set; } = 10;

    /// <summary>How many at once.</summary>
    [Parameter] public int MaxCount { get; set; } = 1;

    /// <summary>What it says instead of "Drop a file here or choose one".</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    private Dictionary<string, object> Input
    {
        get
        {
            var input = new Dictionary<string, object>(Control);
            input["class"] = "lynx-files__input";
            if (Accept is not null) input["accept"] = Accept;
            if (MaxCount > 1) input["multiple"] = true;
            if (busy) input["disabled"] = true;
            return input;
        }
    }

    private async Task PickAsync(InputFileChangeEventArgs e)
    {
        if (busy || Disabled || e.FileCount == 0) return;
        told = false;
        Unreadable = Refusal(e);
        if (Unreadable is not null)
        {
            Form?.Tell();
            return;
        }
        busy = true;
        reading = new(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            // Said at the field too, so the form is not saved without the file.
            if (!await Guard.RunAsync(() => HandAsync(e.GetMultipleFiles(MaxCount)), nameof(OnFiles))) Unreadable = Texts.Failed;
        }
        finally
        {
            busy = false;
            reading.SetResult();
        }
        // "Add a file" under the field is out of date now.
        if (Form is not null) await Form.FieldChangedAsync(this);
    }

    private async Task HandAsync(IReadOnlyList<IBrowserFile> files)
    {
        Handing.Value = this;
        await OnFiles.InvokeAsync(files);
    }

    /// <summary>
    /// The operation carries the file, and the page is still reading it. A file that was not taken stops the form once, so that the
    /// user sees it; the next save goes without it, or there would be no way to save at all.
    /// </summary>
    [SuppressMessage("Usage", "VSTHRD003", Justification = "The task ends when the page has read the file; nothing is blocked meanwhile.")]
    internal override async Task FinishAsync()
    {
        if (reading is not null && Handing.Value != this) await reading.Task;
        if (told) Unreadable = null;
        told = Unreadable is not null;
    }

    private string? Refusal(InputFileChangeEventArgs e)
    {
        if (e.FileCount > MaxCount) return Format(Texts.TooManyFiles, MaxCount);
        foreach (var file in e.GetMultipleFiles(MaxCount))
        {
            if (!Takes(file)) return Format(Texts.WrongFile, file.Name);
            if (file.Size > MaxMegabytes * 1024L * 1024) return Format(Texts.FileTooBig, file.Name, MaxMegabytes);
        }
        return null;
    }

    // The browser checks this in its own window only, not for dropped files.
    private bool Takes(IBrowserFile file) => Accept is null || Accept
        .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .Any(kind => kind.StartsWith('.') ? file.Name.EndsWith(kind, StringComparison.OrdinalIgnoreCase)
            : kind.EndsWith("/*", StringComparison.Ordinal) ? file.ContentType.StartsWith(kind[..^1], StringComparison.OrdinalIgnoreCase)
            : file.ContentType.Equals(kind, StringComparison.OrdinalIgnoreCase));

    private string Format(string text, params object[] args) => string.Format(Texts.Culture, text, args);
}
