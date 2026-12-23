using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Email.Blazor;

/// <summary>The way of a letter, stop by stop, as a parcel is tracked: queued, every attempt, what the mailbox answered.</summary>
public sealed partial class EmailRoute : ComponentBase
{
    /// <summary>The letter.</summary>
    [Parameter, EditorRequired] public EmailDetails Email { get; set; } = default!;

    private IEnumerable<Stop> Stops()
    {
        var summary = Email.Summary;
        yield return new(Texts.RouteQueued, summary.QueuedAt, null, "lynx-tone--success");
        for (var i = 0; i < Email.Tries.Count; i++)
        {
            var (at, error) = Email.Tries[i];
            yield return error is null
                ? new(Texts.RouteSent, at, null, "lynx-tone--success")
                : new(string.Format(CultureInfo.CurrentCulture, Texts.RouteFailed, i + 1), at, error, "lynx-tone--danger");
        }
        if (summary.NextAttemptAt is { } next)
            yield return new(Texts.RouteNext, next, null, "lynx-tone--info", Ahead: true);
        else if (summary.Status != EmailStatus.Sent)
            yield return new(Texts.Of(summary.Status), null, Email.Tries.Any(t => t.Error is null) ? summary.Problem : null, Tones.ClassOf(summary.Status));
    }

    private sealed record Stop(string Title, DateTime? At, string? Details, string Tone, bool Ahead = false);
}
