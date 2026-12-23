namespace Lynxford.Email;

/// <summary>A letter the app can send, as the gallery and the journal name it.</summary>
/// <param name="Key">The name of its type; the journal keeps it.</param>
/// <param name="Name">What people call it.</param>
/// <param name="Description">When it is sent.</param>
/// <param name="Group">What it belongs with.</param>
/// <param name="Samples">How many samples it has.</param>
/// <param name="KeepContent">Whether the journal keeps what is written in it (<see cref="ILetter.KeepContent"/>), by its first sample.</param>
public sealed record LetterInfo(string Key, string Name, string? Description, string? Group, int Samples, bool KeepContent);
