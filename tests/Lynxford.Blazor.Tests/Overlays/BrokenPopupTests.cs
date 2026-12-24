using Bunit;

namespace Lynxford.Blazor.Tests;

public sealed class BrokenPopupTests : ComponentTest
{
    [Fact]
    public async Task What_breaks_in_a_popup_reaches_the_pages_own_error_boundary()
    {
        var broken = Render<BrokenPopupPage>();

        await broken.Find(".lynx-dropdown").ClickAsync(new());

        await broken.WaitForAssertionAsync(() => Assert.Equal("Cannot show this", broken.Find(".caught").TextContent));
        Assert.Empty(broken.FindAll(".lynx-popup"));
    }

    [Fact]
    public async Task A_menu_item_that_breaks_says_so_and_the_page_lives_on()
    {
        var broken = Render<BrokenPopupPage>();

        await broken.Find("[aria-haspopup=menu]").ClickAsync(new());
        await broken.Find("[role=menuitem]").ClickAsync(new());

        await broken.WaitForAssertionAsync(() => Assert.Equal("Something went wrong. Try again.", broken.Find(".lynx-toast span").TextContent));
        Assert.Single(broken.FindAll(".lynx-dropdown"));
    }
}
