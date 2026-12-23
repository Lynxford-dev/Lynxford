namespace Lynxford.Email;

/// <summary>
/// How the letters look and how long they are kept and retried, given to <c>AddLynxfordEmail</c>. The addresses, which differ
/// from server to server, are in <see cref="IEmailSettings"/>.
/// </summary>
public sealed class LynxfordEmailOptions
{
    /// <summary>How long the journal keeps a letter.</summary>
    public TimeSpan KeepFor { get; set; } = TimeSpan.FromDays(90);

    /// <summary>
    /// How long to wait after each failed attempt; when the list ends, the letter has failed. By default seven attempts
    /// within half a day.
    /// </summary>
    public IReadOnlyList<TimeSpan> RetryDelays { get; set; } =
    [
        TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15),
        TimeSpan.FromHours(1), TimeSpan.FromHours(3), TimeSpan.FromHours(8),
    ];

    /// <summary>The colours of the letters.</summary>
    public LetterTheme Theme { get; set; } = new();
}
