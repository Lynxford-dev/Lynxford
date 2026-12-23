namespace Lynxford.Email;

/// <summary>One attempt to send a letter.</summary>
/// <param name="At">When, UTC.</param>
/// <param name="Error">Why it failed; null when the mail service took the letter.</param>
public sealed record EmailTry(DateTime At, string? Error);
