using System.Globalization;

namespace Lynxford.Blazor.Tests;

public sealed class DateTextTests : IDisposable
{
    private readonly CultureInfo before = CultureInfo.CurrentCulture;

    [Theory]
    [InlineData("uk-UA", "23.02.2026")]
    [InlineData("uk-UA", "23.2.26")]
    [InlineData("uk-UA", "23 2 2026")]
    [InlineData("uk-UA", "23/02/2026")]
    [InlineData("uk-UA", "23022026")]
    [InlineData("uk-UA", "2026-02-23")]
    [InlineData("en-US", "2/23/2026")]
    [InlineData("en-US", "02232026")]
    [InlineData("en-US", "2026-02-23")]
    [InlineData("hu-HU", "2026.02.23")]
    [InlineData("hu-HU", "20260223")]
    public void A_date_is_read_in_the_order_of_the_language(string culture, string typed)
    {
        CultureInfo.CurrentCulture = new(culture);

        Assert.True(DateText.TryRead(typed, CultureInfo.CurrentCulture, out var day));
        Assert.Equal(new DateOnly(2026, 2, 23), day);
        Assert.True(DateText.TryRead(DateText.Show(day, CultureInfo.CurrentCulture), CultureInfo.CurrentCulture, out var again));
        Assert.Equal(day, again);
    }

    [Theory]
    [InlineData("31.02.2026")]
    [InlineData("23.02")]
    [InlineData("23.02.202")]
    [InlineData("23.02.20261")]
    [InlineData("2302202")]
    [InlineData("123.02.2026")]
    [InlineData("1.2.3.2026")]
    [InlineData("tomorrow")]
    public void What_is_no_date_is_not_guessed(string typed)
    {
        CultureInfo.CurrentCulture = new("uk-UA");
        Assert.False(DateText.TryRead(typed, CultureInfo.CurrentCulture, out _));
    }

    [Theory]
    [InlineData("uk-UA", "dd.MM.yyyy")]
    [InlineData("en-US", "MM/dd/yyyy")]
    [InlineData("hu-HU", "yyyy.MM.dd")]
    [InlineData("sv-SE", "yyyy-MM-dd")]
    public void The_pattern_follows_the_language(string culture, string pattern)
    {
        CultureInfo.CurrentCulture = new(culture);
        Assert.Equal(pattern, DateText.Pattern(CultureInfo.CurrentCulture));
    }

    public void Dispose() => CultureInfo.CurrentCulture = before;
}
