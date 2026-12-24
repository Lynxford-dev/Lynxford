using Lynxford.Data;

namespace Lynxford.Notifications;

internal sealed class NoticeRecord : Entity<long>
{
    public const int LongestTitle = 300;
    public const int LongestText = 2000;
    public const int LongestLink = 500;
    public const int LongestKey = 200;

    public required string Kind { get; init; }

    public required string Title { get; init; }

    public string? Text { get; init; }

    public string? Link { get; init; }

    public string? Key { get; init; }

    public string? Scope { get; init; }

    public bool Shared { get; init; }

    public DateTime SentAt { get; init; }

    public ICollection<NoticeRecipient> Recipients { get; } = [];

    public static NoticeRecord From(string kind, INotice notice, bool shared, DateTime now) => new()
    {
        Kind = kind,
        Title = Cut(notice.Title, LongestTitle)!,
        Text = Cut(notice.Text, LongestText),
        Link = Checked(notice.Link),
        Key = Short(notice.Key, nameof(INotice.Key)),
        Scope = Short(notice.Scope, nameof(INotice.Scope)),
        Shared = shared,
        SentAt = now,
    };

    // Cut, not refused: the notice is saved with the user's data, and a client with a long name must not stop that.
    private static string? Cut(string? text, int most) => text?.Length > most ? text[..(most - 1)] + "…" : text;

    // Refused: two matters cut to one key would push each other out.
    private static string? Short(string? value, string what) => value?.Length > LongestKey
        ? throw new InvalidOperationException($"{what} of a notice is longer than {LongestKey} characters.") : value;

    // It becomes an href: "javascript:" would run in the reader's browser, "//evil.com" looks like a path and is not one.
    private static string? Checked(string? link) =>
        link is null || (link.Length <= LongestLink && (IsPath(link) || IsWeb(link))) ? link
            : throw new InvalidOperationException($"The link of a notice is a path in the app or an http(s) address of at most {LongestLink} characters, not \"{link}\".");

    private static bool IsPath(string link) => link is ['/', ..] and not ['/', '/' or '\\', ..] && !link.Any(char.IsControl);

    private static bool IsWeb(string link) =>
        Uri.TryCreate(link, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}
