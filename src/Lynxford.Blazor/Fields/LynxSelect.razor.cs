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

    // An option is known to the browser by its number: a value need not have a text form that can be read back.
    private string Chosen
    {
        get
        {
            for (var i = 0; i < Options.Count; i++)
                if (Same(Options[i].Value, Value))
                    return i.ToString(CultureInfo.InvariantCulture);
            return "";
        }
    }

    private Task ChooseAsync(string? number) =>
        SetAsync(int.TryParse(number, CultureInfo.InvariantCulture, out var i) ? Options[i].Value : default);
}
