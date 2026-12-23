using Hangfire;
using Hangfire.Common;
using Hangfire.States;

namespace Lynxford.Email.Tests;

// Hangfire's queue as a list: what was put into it, and in how long it is due.
internal sealed class FakeJobs : IBackgroundJobClient
{
    public List<(Guid Email, TimeSpan? Delay)> Queue { get; } = [];

    public bool IsAway { get; set; }

    public string Create(Job job, IState state)
    {
        if (IsAway) throw new InvalidOperationException("Hangfire is away");
        Queue.Add(((Guid)job.Args[0], (state as ScheduledState) is { } later ? TimeSpan.FromSeconds(Math.Round((later.EnqueueAt - later.ScheduledAt).TotalSeconds)) : null));
        return Queue.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    public bool ChangeState(string jobId, IState state, string expectedState) => true;
}
