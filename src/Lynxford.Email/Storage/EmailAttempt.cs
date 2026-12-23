using Lynxford.Data;

namespace Lynxford.Email;

internal sealed class EmailAttempt : Entity<Guid>
{
    public Guid EmailId { get; init; }

    public required DateTime At { get; init; }

    // Null: the mail service took the letter.
    public string? Error { get; init; }
}
