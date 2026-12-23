using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Blazor.Tests;

public sealed class LynxLoaderTests : BunitContext
{
    [Fact]
    public void Without_pictures_of_the_app_it_is_a_ring()
    {
        Services.AddLynxfordBlazor(t => t.Loading = "One moment");

        var loader = Render<LynxLoader>();

        Assert.Equal("One moment", loader.Find("[role=status]").TextContent.Trim());
        Assert.Single(loader.FindAll(".lynx-loader__ring"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_pictures_of_the_app_take_its_place_in_whatever_order_they_are_registered(bool first)
    {
        if (first) Services.AddLynxLoaders("a.svg", "b.svg");
        Services.AddLynxfordBlazor();
        if (!first) Services.AddLynxLoaders("a.svg", "b.svg");

        var shown = Enumerable.Range(0, 60).Select(_ => Render<LynxLoader>().Find("img").GetAttribute("src")).Distinct().Order();

        Assert.Equal(["a.svg", "b.svg"], shown);
        Assert.Equal("c.svg", Render<LynxLoader>(p => p.Add(x => x.Image, "c.svg")).Find("img").GetAttribute("src"));
    }
}
