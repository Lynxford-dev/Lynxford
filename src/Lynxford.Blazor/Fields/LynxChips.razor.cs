using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>Any number of a few options, each a chip that is on or off: who does the task, on which days it repeats.</summary>
/// <typeparam name="T">The type of one value; the field holds a list of them.</typeparam>
public sealed partial class LynxChips<T> : LynxInput<IReadOnlyList<T>>
{
    /// <summary>What to choose from.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<LynxOption<T>> Options { get; set; } = [];

    /// <summary>What a chip looks like, when a text is not enough: a person with a photo.</summary>
    [Parameter] public RenderFragment<LynxOption<T>>? OptionContent { get; set; }

    private bool Has(T value) => Value?.Contains(value) == true;

    private protected override bool Taken(IReadOnlyList<T>? chosen, IReadOnlyList<T>? kept) => (chosen ?? []).SequenceEqual(kept ?? []);

    // A new list each time: the operation the form has already sent keeps the old one.
    private Task ToggleAsync(T value) =>
        SetOrRedrawAsync(Has(value) ? [.. Value!.Where(v => !EqualityComparer<T>.Default.Equals(v, value))] : [.. Value ?? [], value]);
}
