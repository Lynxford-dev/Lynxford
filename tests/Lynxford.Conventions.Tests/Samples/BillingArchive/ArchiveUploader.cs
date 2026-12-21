namespace Lynxford.Conventions.Tests.Samples.BillingArchive;

// Its namespace only starts like Billing's: the Billing rule does not reach it.
internal sealed class ArchiveUploader(HttpClient http)
{
    public HttpClient Http { get; } = http;
}
