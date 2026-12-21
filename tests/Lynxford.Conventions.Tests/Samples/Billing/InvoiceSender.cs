namespace Lynxford.Conventions.Tests.Samples.Billing;

internal sealed class InvoiceSender(HttpClient http)
{
    public HttpClient Http { get; } = http;
}
