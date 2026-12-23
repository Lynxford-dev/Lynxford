using Microsoft.AspNetCore.Components;

namespace Lynxford.Email;

/// <summary>A name and a value in <see cref="LetterRows"/>.</summary>
public sealed partial class LetterRow : ComponentBase
{
    private string line = "";

    [CascadingParameter] private LetterTheme Theme { get; set; } = default!;

    [CascadingParameter] private LetterRows Rows { get; set; } = default!;

    /// <summary>The name.</summary>
    [Parameter, EditorRequired] public string Label { get; set; } = "";

    /// <summary>The value.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <inheritdoc />
    protected override void OnInitialized() => line = Rows.TakeFirst() ? "border:0" : $"border-top:1px solid {Theme.Line}";
}
