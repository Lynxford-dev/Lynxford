using Bunit;

namespace Lynxford.Blazor.Tests.Display;

public sealed class LynxAvatarTests : BunitContext
{
    [Theory]
    [InlineData("iris novak", "IN")]
    [InlineData("  Iris  Maria Novak ", "IM")]
    [InlineData("Їжак", "Ї")]
    [InlineData("ТОВ «Колесо»", "ТК")]
    [InlineData(null, "")]
    public void Without_a_photo_it_shows_the_initials(string? name, string initials) =>
        Assert.Equal(initials, Render<LynxAvatar>(p => p.Add(x => x.Name, name)).Find("span").TextContent);

    [Fact]
    public void The_same_name_always_has_the_same_colour() =>
        Assert.Equal("--lynx-avatar:1.375rem;--lynx-hue:227;", Render<LynxAvatar>(p => p.Add(x => x.Name, "Iris").Add(x => x.Size, 22)).Find("span").GetAttribute("style"));

    [Fact]
    public void A_photo_takes_the_place_of_the_initials()
    {
        var photo = Render<LynxAvatar>(p => p.Add(x => x.Name, "Iris").Add(x => x.Image, "people/iris.svg")).Find("img");

        Assert.Equal("people/iris.svg", photo.GetAttribute("src"));
        Assert.Equal("", photo.GetAttribute("alt"));
    }

    [Fact]
    public void A_screen_reader_hears_only_an_avatar_that_stands_alone()
    {
        var beside = Render<LynxAvatar>(p => p.Add(x => x.Name, "Iris")).Find("span");
        var alone = Render<LynxAvatar>(p => p.Add(x => x.Name, "Iris").Add(x => x.Title, "Iris Novak")).Find("span");

        Assert.Equal("true", beside.GetAttribute("aria-hidden"));
        Assert.False(alone.HasAttribute("aria-hidden"));
        Assert.Equal("Iris Novak", alone.GetAttribute("aria-label"));
    }
}
