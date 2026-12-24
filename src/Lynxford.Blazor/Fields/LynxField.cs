using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>What every field on screen has around its value: a label, a hint, an error, CSS classes, HTML attributes.</summary>
public abstract class LynxField : LynxFormField
{
    /// <summary>Marks the label. Whether the field may be empty is the validator's rule.</summary>
    [Parameter] public bool Required { get; set; }

    /// <summary>The field is shown, but nothing can be changed in it, and the keyboard passes it by.</summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>A line of help under the field. An error takes its place.</summary>
    [Parameter] public string? Hint { get; set; }

    /// <summary>Small enough for a table row or a toolbar.</summary>
    [Parameter] public bool Dense { get; set; }

    /// <summary>CSS classes of the whole field.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>Any other HTML attribute (<c>placeholder</c>, <c>maxlength</c>); it goes to the input as it is. Not <c>@onchange</c>: that is the field's own, use <c>ValueChanged</c>.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    internal string LabelId => $"{Id}-label";
    internal string HelpId => $"{Id}-help";

    // An option was chosen from the start, so leaving the field cannot bring an error.
    private protected bool Answered { get; set; }

    // In a form the line is always there: one that appeared on leaving the field would push the button from under the click.
    internal bool HasHelp => (Form is not null && !Answered) || Error is not null || Hint is not null;

    /// <summary>
    /// The attributes of the element the user types in: <c>&lt;input @attributes="Control" … /&gt;</c>. The page's own ones,
    /// the id the label and the form look for, and what a screen reader says.
    /// </summary>
    protected virtual IReadOnlyDictionary<string, object> Control
    {
        get
        {
            var control = new Dictionary<string, object>(Attributes ?? new Dictionary<string, object>())
            {
                ["id"] = Id,
                ["class"] = "lynx-control",
            };
            if (HasHelp) control["aria-describedby"] = control.TryGetValue("aria-describedby", out var own) ? $"{own} {HelpId}" : HelpId;
            if (Disabled) control["disabled"] = true;
            if (Required) control["aria-required"] = "true";
            if (Error is not null) control["aria-invalid"] = "true";
            return control;
        }
    }
}
