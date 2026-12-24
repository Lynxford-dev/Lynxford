using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// One of a few options that are all in sight: yes or no, a status, which view of the page to show. Radio buttons drawn as
/// a row of buttons, so the arrow keys work.
/// </summary>
/// <typeparam name="T">The value's type.</typeparam>
public sealed partial class LynxChoice<T> : LynxInput<T>
{
    /// <summary>What to choose from.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<LynxOption<T>> Options { get; set; } = [];

    /// <summary>One under another, each with its hint, instead of a row.</summary>
    [Parameter] public bool Cards { get; set; }

    /// <summary>What an option looks like, when a text is not enough: a coloured status, a person with a photo.</summary>
    [Parameter] public RenderFragment<LynxOption<T>>? OptionContent { get; set; }

    /// <inheritdoc />
    protected override void OnInitialized() => Answered = Options.Any(o => Same(o.Value, Value));
}
