namespace Lynxford.Blazor;

/// <summary>Whose version stays.</summary>
internal enum ConflictAnswer
{
    /// <summary>Not decided: the user went back to the form.</summary>
    None = 0,
    Theirs,
    Mine,
}
