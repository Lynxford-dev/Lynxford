using System.Globalization;

namespace Lynxford.Blazor.Tests;

public sealed class NumberTextTests
{
    [Theory]
    [InlineData("1,5", 1.5)]
    [InlineData("1.5", 1.5)]
    [InlineData(" 12 345,50 ", 12345.5)]
    [InlineData("12\u00a0345", 12345)]
    [InlineData("-3", -3)]
    [InlineData("\u22123,5", -3.5)]
    [InlineData("\u200e-3", -3)]
    public void A_comma_and_a_dot_are_both_decimal_and_spaces_do_not_matter(string text, double number)
    {
        Assert.True(NumberText.TryRead<decimal>(text, out var value));
        Assert.Equal((decimal)number, value);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1,234.56")]
    [InlineData("12 pcs")]
    public void Text_that_would_need_a_guess_is_not_a_number(string text) =>
        Assert.False(NumberText.TryRead<decimal?>(text, out _));

    [Theory]
    [InlineData("1,234", "en-US", true)]
    [InlineData("-12.345", "de-DE", true)]
    [InlineData("1,234", "de-DE", false)]
    [InlineData("1,234", "uk-UA", false)]
    [InlineData("0,234", "en-US", false)]
    [InlineData("1,23", "en-US", false)]
    [InlineData("1234,567", "en-US", false)]
    public void A_separator_that_may_stand_between_thousands_is_unclear(string text, string culture, bool unclear) =>
        Assert.Equal(unclear, NumberText.IsUnclear(text, CultureInfo.GetCultureInfo(culture)));

    [Fact]
    public void A_fraction_is_not_a_whole_number() => Assert.False(NumberText.TryRead<int>("1,5", out _));

    [Fact]
    public void An_empty_text_is_null_where_the_number_may_be_absent()
    {
        Assert.True(NumberText.TryRead<int?>("", out var value));
        Assert.Null(value);
        Assert.False(NumberText.TryRead<int>(" ", out _));
    }
}
