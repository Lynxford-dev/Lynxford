using Bunit;

namespace Lynxford.Email.Blazor.Tests;

public sealed class LynxLetterGalleryTests : PageTest
{
    [Fact]
    public void Every_letter_is_listed_under_its_group_and_the_first_is_open()
    {
        var page = Render<LynxLetterGallery>();

        Assert.Equal(["Account", "Other"], page.FindAll(".lynx-gallery__group").Select(g => g.TextContent));
        Assert.Equal(2, page.FindAll(".lynx-gallery__item").Count);
        Assert.Equal("Welcome 0", page.Find(".lynx-letter__subject").TextContent);
    }

    [Fact]
    public async Task A_letter_with_several_samples_shows_the_chosen_one()
    {
        var page = Render<LynxLetterGallery>();
        await page.FindAll(".lynx-gallery__item")[1].ClickAsync(new());

        await page.FindAll(".lynx-gallery__bar input[type=radio]")[1].ChangeAsync(new() { Value = "on" });

        Assert.Equal("Bill 1", page.Find(".lynx-letter__subject").TextContent);
    }

    [Fact]
    public void A_letter_lives_in_a_document_of_its_own_where_nothing_runs_and_no_link_opens()
    {
        var frame = Render<LynxLetterGallery>().Find("iframe");

        Assert.Equal("", frame.GetAttribute("sandbox"));
        Assert.Contains("<base target=\"_blank\" />", frame.GetAttribute("srcdoc"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_sample_goes_to_the_address_in_the_field()
    {
        var page = Render<LynxLetterGallery>(p => p.Add(g => g.SampleAddress, "me@example.com"));

        await page.Find(".lynx-gallery__send button").ClickAsync(new());

        Assert.Equal(("Welcome", 0, "me@example.com"), Assert.Single(Catalog.Sent));
    }

    [Fact]
    public async Task Without_the_permission_to_send_no_sample_leaves()
    {
        Denied.Add(EmailPermissions.Send);
        var page = Render<LynxLetterGallery>(p => p.Add(g => g.SampleAddress, "me@example.com"));

        await page.Find(".lynx-gallery__send button").ClickAsync(new());

        Assert.Empty(Catalog.Sent);
    }

    [Fact]
    public void The_gallery_has_a_permission_of_its_own()
    {
        Denied.Add(EmailPermissions.Read);
        Assert.Equal(2, Render<LynxLetterGallery>().FindAll(".lynx-gallery__item").Count);

        Denied.Add(EmailPermissions.Samples);
        Assert.Empty(Render<LynxLetterGallery>().FindAll(".lynx-gallery__item"));
    }

    [Fact]
    public async Task A_letter_whose_text_will_not_be_kept_says_so()
    {
        var page = Render<LynxLetterGallery>();
        Assert.Contains("will not keep", page.Find(".lynx-gallery__view > .lynx-alert").TextContent, StringComparison.Ordinal);

        await page.FindAll(".lynx-gallery__item")[1].ClickAsync(new());

        Assert.Empty(page.FindAll(".lynx-gallery__view > .lynx-alert"));
    }

    [Fact]
    public void A_letter_gmail_would_cut_off_carries_a_warning()
    {
        Assert.Empty(Render<LynxLetterPreview>(p => p.Add(x => x.Letter, FakeCatalog.Letter("Small"))).FindAll(".lynx-alert"));
        Assert.Contains("Gmail", Render<LynxLetterPreview>(p => p.Add(x => x.Letter, FakeCatalog.Letter("Large", 110_000))).Find(".lynx-alert").TextContent, StringComparison.Ordinal);
    }
}
