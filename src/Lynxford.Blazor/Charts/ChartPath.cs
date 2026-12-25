using System.Globalization;
using System.Text;

namespace Lynxford.Blazor;

// The line and the area under it in a box of 100 by 100, which the browser stretches to the width it has.
internal sealed record ChartPath(string Line, string Area, string Dots)
{
    /// <summary>A line through the points; a null breaks it, and a point alone between two gaps is a dot.</summary>
    public static ChartPath Through(IReadOnlyList<(double X, double Y)?> points)
    {
        var line = new StringBuilder();
        var area = new StringBuilder();
        var dots = new StringBuilder();
        for (var i = 0; i < points.Count; i++)
        {
            if (points[i] is not { } first) continue;
            var end = i;
            while (end + 1 < points.Count && points[end + 1] is not null) end++;
            if (end == i) dots.Append(Dot(first.X, first.Y));
            else
            {
                var way = string.Join('L', Enumerable.Range(i, end - i + 1).Select(n => At(points[n]!.Value.X, points[n]!.Value.Y)));
                line.Append('M').Append(way);
                area.Append('M').Append(At(first.X, 0)).Append('L').Append(way).Append('L').Append(At(points[end]!.Value.X, 0)).Append('Z');
            }
            i = end;
        }
        return new(line.ToString(), area.ToString(), dots.ToString());
    }

    // A line of no length with round ends is a circle, and stays one when the box is stretched.
    public static string Dot(double x, double y) => $"M{At(x, y)}h.001";

    // In SVG the zero is at the top.
    private static string At(double x, double y) => string.Create(CultureInfo.InvariantCulture, $"{x:0.##} {100 - y:0.##}");
}
