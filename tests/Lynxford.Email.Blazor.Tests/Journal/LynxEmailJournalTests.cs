using System.Globalization;
using Bunit;
using Lynxford.Blazor;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Email.Blazor.Tests;

public sealed class LynxEmailJournalTests : PageTest
{
    [Fact]
    public void A_row_says_what_went_wrong_instead_of_the_subject()
    {
        Journal.Add(EmailStatus.Failed, tries: "550 no such mailbox");

        var row = Render<LynxEmailJournal>().Find("tbody tr");

        Assert.Contains("550 no such mailbox", row.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("Your bill", row.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_search_asks_the_journal_for_the_address()
    {
        var page = Render<LynxEmailJournal>();

        await page.Find("input[type=search]").ChangeAsync(new() { Value = "ann" });

        Assert.Equal("ann", Journal.Asked[^1].To);
    }

    [Fact]
    public void Without_the_permission_to_read_there_is_no_row()
    {
        Denied.Add(EmailPermissions.Read);
        Journal.Add(EmailStatus.Sent);

        Assert.DoesNotContain("ann@example.com", Render<LynxEmailJournal>().Markup, StringComparison.Ordinal);
        Assert.Empty(Journal.Asked);
    }

    [Fact]
    public async Task A_click_opens_the_letter_and_it_can_be_sent_again()
    {
        var email = Journal.Add(EmailStatus.Failed, tries: "550 no such mailbox");
        var host = Render<LynxHost>();
        var page = Render<LynxEmailJournal>();

        var click = page.Find("tbody tr").ClickAsync(new());
        await host.WaitForElementAsync("iframe");
        await host.FindAll("button").Single(b => b.TextContent.Trim() == "Send again").ClickAsync(new());
        await click;

        Assert.Equal(email.Summary.Id, Assert.Single(Journal.SentAgain));
    }

    [Theory]
    [InlineData(EmailStatus.Queued, true)]
    [InlineData(EmailStatus.Failed, false)]
    public async Task A_letter_still_on_its_way_or_unreadable_is_not_offered_again(EmailStatus status, bool readable)
    {
        Journal.Add(status, readable: readable);
        var host = Render<LynxHost>();

        _ = Render<LynxEmailJournal>().Find("tbody tr").ClickAsync(new());
        await host.WaitForElementAsync(".lynx-route");

        Assert.DoesNotContain(host.FindAll("button"), b => b.TextContent.Trim() == "Send again");
    }

    [Fact]
    public async Task A_letter_whose_text_is_not_kept_says_so()
    {
        Journal.Add(EmailStatus.Sent, kept: false);
        var host = Render<LynxHost>();
        var row = Render<LynxEmailJournal>().Find("tbody tr");

        Assert.Contains("Text not kept", row.TextContent, StringComparison.Ordinal);
        _ = row.ClickAsync(new());
        Assert.Contains("is not kept", (await host.WaitForElementAsync(".lynx-alert")).TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain(host.FindAll("button"), b => b.TextContent.Trim() == "Send again");
    }

    [Fact]
    public void Who_may_not_see_the_gallery_still_has_the_filter_of_letters()
    {
        Denied.Add(EmailPermissions.Samples);

        Assert.Equal(2, Render<LynxEmailJournal>().FindComponents<LynxFilter<string>>().Single().Instance.Options.Count);
    }

    [Fact]
    public void Its_times_are_written_in_the_language_of_the_components()
    {
        Services.GetRequiredService<LynxTexts>().Culture = CultureInfo.GetCultureInfo("uk-UA");
        var email = Journal.Add(EmailStatus.Sent, tries: [null]);

        Assert.Contains("10.01.2026 12:00:00", Render<EmailRoute>(p => p.Add(r => r.Email, email)).Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_the_names_of_the_letters_only_their_filter_is_missing()
    {
        Catalog.Broken = true;
        Journal.Add(EmailStatus.Sent);

        Assert.Contains("ann@example.com", Render<LynxEmailJournal>().Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void The_way_of_a_letter_ends_with_what_is_ahead()
    {
        var email = Journal.Add(EmailStatus.Queued, new(2026, 1, 10, 12, 30, 0, DateTimeKind.Utc), tries: ["503", "timeout"]);

        Assert.Equal(["Written and queued", "Attempt 1 failed", "Attempt 2 failed", "Next attempt"], Stops(email));
    }

    [Fact]
    public void The_way_of_a_bounced_letter_ends_with_the_answer_of_the_mailbox()
    {
        Assert.Equal(["Written and queued", "Taken by the mail service", "Bounced"], Stops(Journal.Add(EmailStatus.Bounced, tries: [null])));
        Assert.Equal(["Written and queued", "Taken by the mail service"], Stops(Journal.Add(EmailStatus.Sent, tries: [null])));
    }

    private IEnumerable<string> Stops(EmailDetails email) =>
        Render<EmailRoute>(p => p.Add(r => r.Email, email)).FindAll(".lynx-timeline__item > strong").Select(s => s.TextContent);
}
