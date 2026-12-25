namespace Lynxford.Blazor;

// The axis from zero up to a round number: 0, 50, 100, 150 for a highest value of 130.
internal sealed class ChartScale
{
    private const int Intervals = 4;

    public ChartScale(double highest, bool whole)
    {
        var step = highest > 0 ? Round(highest / Intervals) : 1;
        // There is no half of a call.
        if (whole) step = Math.Max(1, step);
        var count = Math.Max(1, (int)Math.Ceiling(highest / step - 1e-9));
        Top = step * count;
        Ticks = [.. Enumerable.Range(0, count + 1).Select(i => i * step)];
    }

    public double Top { get; }

    public IReadOnlyList<double> Ticks { get; }

    /// <summary>How high it stands, in percent.</summary>
    public double At(double value) => Math.Clamp(value / Top, 0, 1) * 100;

    // The next of 1, 2, 5, 10, 20, 50...
    private static double Round(double value)
    {
        var power = Math.Pow(10, Math.Floor(Math.Log10(value)));
        var digit = value / power;
        return power * (digit <= 1 ? 1 : digit <= 2 ? 2 : digit <= 5 ? 5 : 10);
    }
}
