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

    [Fact]
    public void Without_a_text_only_a_screen_reader_is_told()
    {
        Services.AddLynxfordBlazor();

        var loader = Render<LynxLoader>(p => p.Add(x => x.Text, "")).Find("[role=status]");

        Assert.Equal("", loader.TextContent.Trim());
        Assert.Equal("Loading…", loader.GetAttribute("aria-label"));
    }

    [Fact]
    public void The_gallery_shows_every_picture_of_the_app()
    {
        Services.AddLynxfordBlazor().AddLynxLoaders("img/wave.svg", "img/flip.svg");

        var gallery = Render<LynxLoaderGallery>();
        Assert.Equal(["img/wave.svg", "img/flip.svg"], gallery.FindAll("img").Select(i => i.GetAttribute("src")));
        Assert.Equal(["wave", "flip"], gallery.FindAll("figcaption").Select(c => c.TextContent.Trim()));

        gallery.Render(p => p.Add(x => x.ChildContent, image => $"<b>{image.Length}</b>"));
        Assert.Equal(["12", "12"], gallery.FindAll("figcaption b").Select(c => c.TextContent));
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
