namespace Lynxford.Email;

/// <summary>What every letter has, whatever is written in it. A letter itself implements <see cref="ILetter{TSelf}"/>.</summary>
public interface ILetter
{
    /// <summary>The subject line.</summary>
    string Subject { get; }

    /// <summary>
    /// How long the letter makes sense: a code that works for ten minutes must not arrive in an hour. Not sent by then, it
    /// is not sent at all. Null: no limit.
    /// </summary>
    TimeSpan? ValidFor => null;

    /// <summary>
    /// How soon the same person may get this letter again: a "send again" button pressed ten times sends one. Zero: at once.
    /// </summary>
    TimeSpan Cooldown => TimeSpan.Zero;

    /// <summary>
    /// What this one is for, when the same letter serves several things: a code to sign in and a code to change the password.
    /// Each has a <see cref="Cooldown"/> of its own. At most 64 characters. Null: the letter has one purpose.
    /// </summary>
    string? Purpose => null;

    /// <summary>
    /// Whether the journal keeps what is written in it. When not, nobody sees the subject or the text there, both are erased
    /// once the letter is sent or given up, and it cannot be sent again: the journal says only who got it and when. By default
    /// a letter with <see cref="ValidFor"/> is not kept, because what expires is a code or a link that lets somebody in.
    /// </summary>
    bool KeepContent => ValidFor is null;
}
