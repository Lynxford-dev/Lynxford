using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>A <c>[Flags]</c> enum as a row of chips, one for each bit: which client types a rule is for.</summary>
/// <typeparam name="TEnum">The enum.</typeparam>
public sealed partial class LynxFlags<TEnum> : LynxInput<TEnum> where TEnum : struct, Enum
{
    /// <summary>The bits to show.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<LynxOption<TEnum>> Options { get; set; } = [];

    /// <summary>What a chip looks like, when a text is not enough: an icon beside it.</summary>
    [Parameter] public RenderFragment<LynxOption<TEnum>>? OptionContent { get; set; }

    private Task ToggleAsync(TEnum flag)
    {
        var bits = Convert.ToInt64(Value, CultureInfo.InvariantCulture) ^ Convert.ToInt64(flag, CultureInfo.InvariantCulture);
        return SetOrRedrawAsync((TEnum)Enum.ToObject(typeof(TEnum), bits));
    }
}
