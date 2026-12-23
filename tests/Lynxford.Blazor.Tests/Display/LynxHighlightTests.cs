using Bunit;

namespace Lynxford.Blazor.Tests;

public sealed class LynxHighlightTests : BunitContext
{
    [Theory]
    [InlineData("Clara Kim", "k", "Clara [K]im")]
    [InlineData("Anna", " an ", "[An]na")]
    [InlineData("banana", "an", "b[an][an]a")]
    [InlineData("Клара Кім, 14", "кім 14", "Клара [Кім], [14]")]
    [InlineData("Anna", "an anna", "[Anna]")]
    [InlineData("a+b", "+", "a[+]b")]
    [InlineData("Ann", "bob", "Ann")]
    [InlineData("Ann", "", "Ann")]
    [InlineData("<b>", "b", "<[b]>")]
    [InlineData(null, "a", "")]
    public void What_is_searched_for_is_marked(string? text, string find, string expected)
    {
        var page = Render<LynxHighlight>(p => p.Add(x => x.Text, text).Add(x => x.Find, find));
        var shown = string.Concat(page.Nodes.Select(n => n.NodeName == "MARK" ? $"[{n.TextContent}]" : n.TextContent));
        Assert.Equal(expected, shown);
    }
}
