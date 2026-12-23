using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// One of many, found by typing: a client among thousands, a tax office by its code. Give it either all the
/// <see cref="Options"/>, or <see cref="Search"/> when they are looked up on the way.
/// </summary>
/// <typeparam name="T">The value's type.</typeparam>
public sealed partial class LynxPick<T> : LynxInput<T>
{
    // What the user is typing; null while they are not, and the field shows the value.
    private string? typed;
    private bool open;
    private IReadOnlyList<LynxOption<T>> found = [];
    private LynxOption<T>? picked;
    private CancellationTokenSource? searching;
    private string? broken;

    [Inject] private LynxTexts Texts { get; set; } = default!;
    [Inject] private SafeSender Sender { get; set; } = default!;

    /// <summary>Everything there is to choose from; the text and the hint are searched.</summary>
    [Parameter] public IReadOnlyList<LynxOption<T>>? Options { get; set; }

    /// <summary>Finds the options for what was typed; an empty text when the field has just been opened.</summary>
    [Parameter] public Func<string, CancellationToken, Task<IReadOnlyList<LynxOption<T>>>>? Search { get; set; }

    /// <summary>With <see cref="Search"/>: what the field shows for the value it was opened with, before anything is searched.</summary>
    [Parameter] public string? Text { get; set; }

    /// <summary>What an option of the list looks like, when a text is not enough: a person with a photo. The field shows the text.</summary>
    [Parameter] public RenderFragment<LynxOption<T>>? OptionContent { get; set; }

    /// <summary>
    /// Makes a value of a text that is not on the list: <c>Other="code => code"</c>. Without it only an option can be chosen,
    /// and a text left unfinished gives way to the value.
    /// </summary>
    [Parameter] public Func<string, T>? Other { get; set; }

    private string? Shown => typed ?? TextOf(Value);

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (Options is null == Search is null)
            throw new InvalidOperationException($"{nameof(LynxPick<>)} \"{Label}\" needs either {nameof(Options)} or {nameof(Search)}.");
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) searching?.Dispose();
    }

    private string? TextOf(T? value)
    {
        if (value is null) return null;
        if (picked is not null && Same(picked.Value, value)) return picked.Text;
        return Options?.FirstOrDefault(o => Same(o.Value, value))?.Text ?? Text ?? value.ToString();
    }

    private async Task OpenAsync()
    {
        if (!open) await FindAsync("");
    }

    private async Task TypeAsync(string? text)
    {
        typed = text ?? "";
        // Leaving the field reports the text once more, and by then there is nothing to look up.
        if (typed != TextOf(Value)) await FindAsync(typed);
    }

    private async Task FindAsync(string text)
    {
        // An answer to earlier letters may come after the answer to later ones.
        if (searching is not null) await searching.CancelAsync();
        searching?.Dispose();
        var mine = searching = new CancellationTokenSource();
        try
        {
            var options = Options is not null ? Result.Ok(Among(Options, text))
                : await Sender.AskAsync(() => Search!(text, mine.Token), $"{nameof(LynxPick<>)} \"{Label}\"", mine.Token);
            if (mine != searching) return;
            found = options.IsSuccess ? options.Value : [];
            broken = options.Failure?.Message;
            open = true;
        }
        catch (OperationCanceledException) when (mine.IsCancellationRequested)
        {
            // Another search has taken over.
        }
    }

    private static IReadOnlyList<LynxOption<T>> Among(IReadOnlyList<LynxOption<T>> options, string text) =>
        [.. options.Where(o => $"{o.Text} {o.Hint}".Contains(text.Trim(), StringComparison.CurrentCultureIgnoreCase))];

    private Task PickAsync(LynxOption<T> option)
    {
        picked = option;
        Close();
        typed = null;
        return SetOrRedrawAsync(option.Value);
    }

    /// <summary>Enter: the user believes the text is chosen, so one that is not on the list is an error, not dropped in silence.</summary>
    internal override async Task FinishAsync()
    {
        if (!await TakeTypedAsync()) await RejectAsync(Texts.NotOnTheList);
    }

    private async Task LeaveAsync()
    {
        if (await TakeTypedAsync()) return;
        typed = null;
        // The value is back on the screen, and there is nothing wrong with it.
        Unreadable = null;
    }

    /// <summary>False when the text means no value.</summary>
    private async Task<bool> TakeTypedAsync()
    {
        Close();
        if (typed is null) return true;
        var text = typed.Trim();
        if (text == TextOf(Value)) Unreadable = null;
        else
        {
            var option = (Options ?? found).FirstOrDefault(o => o.Text.Equals(text, StringComparison.OrdinalIgnoreCase));
            if (text.Length > 0 && option is null && Other is null) return false;
            picked = option;
            typed = null;
            await SetOrRedrawAsync(text.Length == 0 ? default : option is not null ? option.Value : Other!(text));
        }
        typed = null;
        return true;
    }

    private void Close()
    {
        open = false;
        // A search still under way must not open the list again.
        searching?.Cancel();
        searching = null;
    }
}
