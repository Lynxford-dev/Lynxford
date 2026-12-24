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
        // An option may stand for several bits ("weekend"), one of them set already: on means all of them.
        var bits = Value.HasFlag(flag) ? Bits(Value) & ~Bits(flag) : Bits(Value) | Bits(flag);
        return SetOrRedrawAsync((TEnum)Enum.ToObject(typeof(TEnum), bits));
    }

    private static ulong Bits(TEnum value) => Enum.GetUnderlyingType(typeof(TEnum)) == typeof(ulong)
        ? Convert.ToUInt64(value, CultureInfo.InvariantCulture)
        : unchecked((ulong)Convert.ToInt64(value, CultureInfo.InvariantCulture));
}
