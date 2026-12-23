namespace Lynxford.Blazor.Tests;

public sealed class NumberTextTests
{
    [Theory]
    [InlineData("1,5", 1.5)]
    [InlineData("1.5", 1.5)]
    [InlineData(" 12 345,50 ", 12345.5)]
    [InlineData("12\u00a0345", 12345)]
    [InlineData("-3", -3)]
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
