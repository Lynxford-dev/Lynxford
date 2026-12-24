using Hangfire;

namespace Lynxford.Email;

internal static class DeliveryJobs
{
    // Without a queue of its own the plain call: not every storage of Hangfire knows how to put a job into a named one.
    public static void Enqueue(this IBackgroundJobClient jobs, Guid email, LynxfordEmailOptions options)
    {
        if (options.Queue is { } queue) jobs.Enqueue<EmailDelivery>(queue, d => d.RunAsync(email, CancellationToken.None));
        else jobs.Enqueue<EmailDelivery>(d => d.RunAsync(email, CancellationToken.None));
    }

    public static void Schedule(this IBackgroundJobClient jobs, Guid email, TimeSpan delay, LynxfordEmailOptions options)
    {
        if (options.Queue is { } queue) jobs.Schedule<EmailDelivery>(queue, d => d.RunAsync(email, CancellationToken.None), delay);
        else jobs.Schedule<EmailDelivery>(d => d.RunAsync(email, CancellationToken.None), delay);
    }
}
