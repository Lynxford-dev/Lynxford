namespace Lynxford.Conventions.Tests.Samples.Billing;

internal sealed class InvoiceNumbering(TimeProvider time)
{
    public TimeProvider Time { get; } = time;
}
