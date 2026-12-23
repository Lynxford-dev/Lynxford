using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// One of a list, in the browser's own drop-down: it opens without asking the server, and the keyboard and the phone work.
/// For a long list with a search use <see cref="LynxPick{T}"/>, for a few options always in sight <see cref="LynxChoice{T}"/>.
/// </summary>
/// <typeparam name="T">The value's type.</typeparam>
public sealed partial class LynxSelect<T> : LynxInput<T>
{
    /// <summary>What to choose from.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<LynxOption<T>> Options { get; set; } = [];

    /// <summary>The first line, for "nothing chosen" (null): <c>Empty="Not assigned"</c>. Without it a choice cannot be taken back.</summary>
    [Parameter] public string? Empty { get; set; }

    private string Chosen
    {
        get
        {
            for (var i = 0; i < Options.Count; i++)
                if (Same(Options[i].Value, Value))
                    return KeyOf(i);
            return "";
        }
    }

    // An option is known to the browser by its number and text: a value need not have a text form that can be read back, and a
    // number alone would mean another option once the page has changed the list.
    private string KeyOf(int i) => string.Create(CultureInfo.InvariantCulture, $"{i}:{Options[i].Text}");

    private Task ChooseAsync(string? key)
    {
        if (string.IsNullOrEmpty(key)) return SetAsync(default);
        for (var i = 0; i < Options.Count; i++)
            if (KeyOf(i) == key)
                return SetAsync(Options[i].Value);
        Redraw();
        return Task.CompletedTask;
    }
}
