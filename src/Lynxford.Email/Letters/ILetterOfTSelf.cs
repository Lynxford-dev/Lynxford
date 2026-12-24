namespace Lynxford.Email;

/// <summary>
/// A letter: a <c>.razor</c> with <c>@implements ILetter&lt;PasswordReset&gt;</c>, whose properties are the data its markup shows.
/// Or a record with the data, next to the <see cref="LetterView{TLetter}"/> that draws it. Name it for
/// the journal and the gallery with <c>[Display(Name = "…", Description = "when it is sent", GroupName = "…")]</c>; without a name the app does not start.
/// </summary>
/// <typeparam name="TSelf">The letter's own type.</typeparam>
public interface ILetter<TSelf> : ILetter where TSelf : ILetter<TSelf>
{
    /// <summary>
    /// The letter filled with made-up data, at least once: the gallery and the tests show it, so a letter without a sample
    /// does not compile. Several, when it looks different with different data.
    /// </summary>
    static abstract IReadOnlyList<TSelf> Samples { get; }
}
