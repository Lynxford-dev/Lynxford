using Microsoft.AspNetCore.Components;

namespace Lynxford.Email;

/// <summary>
/// The base of the component that draws a letter whose data is a type of its own: <c>@inherits LetterView&lt;PasswordReset&gt;</c>. Its markup is a
/// <see cref="LetterLayout"/> with blocks inside. Styles have to be inline: mail programs drop the rest.
/// </summary>
/// <typeparam name="TLetter">The letter.</typeparam>
public abstract class LetterView<TLetter> : ComponentBase where TLetter : ILetter<TLetter>
{
    /// <summary>The letter to draw.</summary>
    [Parameter, EditorRequired] public TLetter Letter { get; set; } = default!;
}
