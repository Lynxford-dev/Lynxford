namespace Lynxford.Timings;

// One operation, one outcome, one hour, one step of duration. The steps are what makes a percentile possible: averages of
// averages do not add up, counts do.
internal sealed class OperationTotal
{
    public required DateTime Hour { get; init; }
    public required string Operation { get; init; }
    public required string Outcome { get; init; }
    public required int UpToMs { get; init; }
    public long Calls { get; set; }
    public double TotalMs { get; set; }
    public double MaxMs { get; set; }
}
