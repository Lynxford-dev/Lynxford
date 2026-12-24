using Bunit;

namespace Lynxford.Notifications.Blazor.Tests;

public sealed class LynxNoticeSettingsTests : PageTest
{
    [Fact]
    public async Task A_switch_is_saved_at_once_and_what_is_always_sent_has_none()
    {
        var page = Render<LynxNoticeSettings>();
        // All letters, then the site and the letter of the one kind that can be chosen.
        Assert.Equal(3, page.FindAll("input").Count);

        await page.FindAll("input")[1].ChangeAsync(new() { Value = false });
        await page.FindAll("input")[2].ChangeAsync(new() { Value = false });

        Assert.Equal(["KeyBroken Site False", "KeyBroken Email False"], Choices.Made);
    }

    [Fact]
    public async Task Without_letters_there_is_nothing_to_choose_about_them()
    {
        var page = Render<LynxNoticeSettings>();

        await page.FindAll("input")[0].ChangeAsync(new() { Value = false });

        Assert.False(Choices.Letters);
        await page.WaitForAssertionAsync(() => Assert.True(page.FindAll("input")[2].HasAttribute("disabled")));
    }

    [Fact]
    public void The_app_leaves_out_what_this_user_never_gets() =>
        Assert.DoesNotContain("The vault was reset",
            Render<LynxNoticeSettings>(p => p.Add(s => s.Show, k => k.Kind != "VaultReset")).Markup, StringComparison.Ordinal);
}
