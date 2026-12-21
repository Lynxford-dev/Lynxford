namespace Lynxford;

/// <summary>What went wrong, from the caller's point of view. The UI decides what to show by this, never by the message.</summary>
public enum FailureKind
{
    /// <summary>The input is wrong; <see cref="Failure.Errors"/> names the fields.</summary>
    Validation,

    /// <summary>The input is fine, but a business rule forbids the action.</summary>
    Business,

    /// <summary>The thing asked for does not exist, or the caller may not know it exists.</summary>
    NotFound,

    /// <summary>The caller is not allowed to do this.</summary>
    Forbidden,

    /// <summary>Someone else changed the data first; reload and try again.</summary>
    Conflict,
}
