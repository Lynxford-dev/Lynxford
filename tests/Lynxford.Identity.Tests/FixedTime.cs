namespace Lynxford.Identity.Tests;

// A clock a test moves by hand. Starts on a 5-minute boundary, where an emailed code's window begins.
internal sealed class FixedTime : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;
}
