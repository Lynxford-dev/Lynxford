using System.Diagnostics.Metrics;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lynxford.Operations.Tests;

public sealed class TelemetryBehaviorTests : IDisposable
{
    private readonly MeterListener listener = new();
    private readonly List<(string Operation, string Outcome)> recorded = [];

    public TelemetryBehaviorTests()
    {
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Meter.Name == OperationTelemetry.Name) l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<double>((_, _, tags, _) =>
        {
            var all = tags.ToArray();
            string Tag(string key) => (string)all.Single(t => t.Key == key).Value!;
            lock (recorded) recorded.Add((Tag("operation"), Tag("outcome")));
        });
        listener.Start();
    }

    public void Dispose() => listener.Dispose();

    [Fact]
    public async Task A_failed_operation_is_recorded_with_its_failure_kind()
    {
        var behavior = new TelemetryBehavior<CreateNote, Result<Guid>>(NullLogger<TelemetryBehavior<CreateNote, Result<Guid>>>.Instance);

        await behavior.Handle(new CreateNote("Hello"), Pipeline.Handler(() => { }, Failure.Conflict("Taken")), default);

        Assert.Contains(("CreateNote", "Conflict"), recorded);
    }

    [Fact]
    public async Task A_throwing_operation_is_recorded_and_the_exception_goes_on()
    {
        var behavior = new TelemetryBehavior<CreateNote, Result<Guid>>(NullLogger<TelemetryBehavior<CreateNote, Result<Guid>>>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await behavior.Handle(new CreateNote("Hello"), Pipeline.Handler(() => throw new InvalidOperationException()), default));

        Assert.Contains(("CreateNote", "exception"), recorded);
    }
}
