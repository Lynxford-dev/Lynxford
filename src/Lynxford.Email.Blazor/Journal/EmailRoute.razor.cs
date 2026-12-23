using System.Globalization;
using Lynxford.Blazor;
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
        yield return new(Texts.RouteQueued, Time(summary.QueuedAt), null, LynxTone.Success);
        for (var i = 0; i < Email.Tries.Count; i++)
        {
            var (at, error) = Email.Tries[i];
            yield return error is null
                ? new(Texts.RouteSent, Time(at), null, LynxTone.Success)
                : new(string.Format(CultureInfo.CurrentCulture, Texts.RouteFailed, i + 1), Time(at), error, LynxTone.Danger);
        }
        if (summary.NextAttemptAt is { } next)
            yield return new(Texts.RouteNext, Time(next), null, LynxTone.Info, Ahead: true);
        else if (summary.Status != EmailStatus.Sent)
            yield return new(Texts.Of(summary.Status), null, Email.Tries.Any(t => t.Error is null) ? summary.Problem : null, Tones.Of(summary.Status));
    }

    private string Time(DateTime utc) => Texts.Local(utc).ToString("G", CultureInfo.CurrentCulture);

    private sealed record Stop(string Title, string? Time, string? Problem, LynxTone Tone, bool Ahead = false);
}
