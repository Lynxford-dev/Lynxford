using Lynxford.Operations;

namespace Lynxford.Email.Blazor;

/// <summary>A page of the journal.</summary>
public sealed record FindEmails(string? To, IReadOnlyList<string> Letters, IReadOnlyList<EmailStatus> Statuses, int Skip, int Take)
    : IReadOperation<Result<PagedList<EmailSummary>>>
{
    /// <inheritdoc />
    public static string Permission => EmailPermissions.Read;
}
