using Lynxford.Operations;
using Mediator;

namespace Lynxford.Blazor.Tests;

/// <summary>An operation with a property of every type the fields fill.</summary>
internal sealed record BookVisit : IOperation<Result>
{
    public static string Permission => "visits.book";

    public decimal? Price { get; set; }
    public DateOnly? Date { get; set; }
    public TimeOnly? Time { get; set; }
    public Guid? DoctorId { get; set; }
    public Guid? NurseId { get; set; }
    public string? Room { get; set; }
    public VisitKind Kind { get; set; }
    public WeekDays Days { get; set; }
    public IReadOnlyList<string> Helpers { get; set; } = [];
    public bool Paid { get; set; }

    internal sealed class Handler(VisitServer server) : ICommandHandler<BookVisit, Result>
    {
        public ValueTask<Result> Handle(BookVisit command, CancellationToken cancellationToken)
        {
            server.Booked.Add(command);
            return ValueTask.FromResult(Result.Ok());
        }
    }
}

internal enum VisitKind { First, Repeated }

[Flags]
internal enum WeekDays { None = 0, Monday = 1, Tuesday = 2, Friday = 16 }

internal sealed class VisitServer
{
    public List<BookVisit> Booked { get; } = [];
}
