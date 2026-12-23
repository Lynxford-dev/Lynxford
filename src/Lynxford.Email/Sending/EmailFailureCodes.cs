namespace Lynxford.Email;

/// <summary>The codes of the failures of this package, for a caller that shows its own text for them.</summary>
public static class EmailFailureCodes
{
    /// <summary>The same letter went to the same address less than <see cref="ILetter.Cooldown"/> ago.</summary>
    public const string TooSoon = "Lynxford.Email.TooSoon";

    /// <summary>What the letter says is no longer true (<see cref="ILetter.ValidFor"/>), so it cannot be sent again.</summary>
    public const string Expired = "Lynxford.Email.Expired";

    /// <summary>What was written in the letter is not kept (<see cref="ILetter.KeepContent"/>), so it cannot be sent again.</summary>
    public const string NotKept = "Lynxford.Email.NotKept";
}
