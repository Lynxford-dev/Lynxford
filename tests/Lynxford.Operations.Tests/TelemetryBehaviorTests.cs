using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lynxford.Operations.Tests;

public sealed class TelemetryBehaviorTests : IDisposable
{
    private readonly MeterListener listener = new();
    private readonly List<(string Operation, string Outcome)> recorded = [];
    private readonly AsyncLocal<List<Activity>?> activities = new();
    private readonly ActivityListener tracing;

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

        tracing = new ActivityListener
        {
            ShouldListenTo = source => source.Name == OperationTelemetry.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            // Only this test's own: a listener hears every test that runs beside it.
            ActivityStopped = activity => activities.Value?.Add(activity),
        };
        ActivitySource.AddActivityListener(tracing);
    }

    public void Dispose()
    {
        listener.Dispose();
        tracing.Dispose();
    }

    [Fact]
    public async Task A_failed_operation_is_recorded_with_its_failure_kind()
    {
        var behavior = new TelemetryBehavior<CreateNote, Result<Guid>>(NullLogger<TelemetryBehavior<CreateNote, Result<Guid>>>.Instance, []);

        await behavior.Handle(new CreateNote("Hello"), Pipeline.Handler(() => { }, Failure.Conflict("Taken")), default);

        Assert.Contains(("CreateNote", "Conflict"), recorded);
    }

    [Fact]
    public async Task A_recorder_that_breaks_does_not_take_the_answer_away()
    {
        var behavior = new TelemetryBehavior<CreateNote, Result<Guid>>(NullLogger<TelemetryBehavior<CreateNote, Result<Guid>>>.Instance, [new BrokenRecorder()]);

        Assert.True((await behavior.Handle(new CreateNote("Hello"), Pipeline.Handler(() => { }), default)).IsSuccess);
    }

    private sealed class BrokenRecorder : IOperationRecorder
    {
        public ValueTask RecordAsync(OperationCall finished) => throw new InvalidOperationException();
    }

    [Fact]
    public async Task A_throwing_operation_is_recorded_and_the_exception_goes_on()
    {
        var behavior = new TelemetryBehavior<CreateNote, Result<Guid>>(NullLogger<TelemetryBehavior<CreateNote, Result<Guid>>>.Instance, []);

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await behavior.Handle(new CreateNote("Hello"), Pipeline.Handler(() => throw new InvalidOperationException()), default));

        Assert.Contains(("CreateNote", "exception"), recorded);
    }

    [Fact]
    public async Task Only_an_exception_marks_the_activity_as_an_error()
    {
        var refused = await ActivityOfAsync(() => Failure.Conflict("Taken"));
        var broken = await ActivityOfAsync(() => throw new InvalidOperationException("Olena's note"));

        Assert.Equal(ActivityStatusCode.Unset, refused.Status);
        Assert.Equal("Conflict", refused.GetTagItem("operation.outcome"));
        Assert.Equal(ActivityStatusCode.Error, broken.Status);
        Assert.Equal("System.InvalidOperationException", broken.GetTagItem("error.type"));
        Assert.DoesNotContain(broken.TagObjects, t => t.Value is string text && text.Contains("Olena", StringComparison.Ordinal));
    }

    // SQL Server's client answers a cancelled query with a SqlException as often as with a cancellation.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_operation_its_caller_cancelled_is_not_an_error(bool saysSo)
    {
        using var gone = new CancellationTokenSource();

        var cancelled = await ActivityOfAsync(() =>
        {
            gone.Cancel();
            throw saysSo ? new OperationCanceledException(gone.Token) : new InvalidOperationException("The query was ended");
        }, gone.Token);

        Assert.Equal("cancelled", cancelled.GetTagItem("operation.outcome"));
        Assert.Equal(ActivityStatusCode.Unset, cancelled.Status);
    }

    [Fact]
    public async Task Every_recorder_is_told_how_the_operation_ended()
    {
        var recorder = new ListRecorder();
        var behavior = new TelemetryBehavior<CreateNote, Result<Guid>>(
            NullLogger<TelemetryBehavior<CreateNote, Result<Guid>>>.Instance, [recorder]);

        await behavior.Handle(new CreateNote("Hello"), Pipeline.Handler(() => { }), default);
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await behavior.Handle(new CreateNote("Hello"), Pipeline.Handler(() => throw new InvalidOperationException()), default));

        Assert.Equal(["ok", "exception"], recorder.Calls.Select(c => c.Outcome));
        Assert.Equal([null, "System.InvalidOperationException"], recorder.Calls.Select(c => c.ErrorType));
    }

    private sealed class ListRecorder : IOperationRecorder
    {
        public List<OperationCall> Calls { get; } = [];

        public ValueTask RecordAsync(OperationCall finished)
        {
            Calls.Add(finished);
            return ValueTask.CompletedTask;
        }
    }

    private async Task<Activity> ActivityOfAsync(Func<Result<Guid>> handler, CancellationToken ct = default)
    {
        activities.Value = [];
        var behavior = new TelemetryBehavior<CreateNote, Result<Guid>>(NullLogger<TelemetryBehavior<CreateNote, Result<Guid>>>.Instance, []);
        await Record.ExceptionAsync(async () =>
            await behavior.Handle(new CreateNote("Hello"), (_, _) => ValueTask.FromResult(handler()), ct));
        return Assert.Single(activities.Value);
    }
}
