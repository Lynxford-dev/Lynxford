using Lynxford.Email.Tests.Model;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Email.Tests.Journal;

public class JournalTests
{
    [Fact]
    public async Task The_journal_finds_letters_by_address_kind_and_status()
    {
        await using var app = await TestApp.CreateAsync();
        await app.SendAsync("olena@example.com", Receipt.Samples[0]);
        await app.RunJobsAsync();
        app.Time.Now = app.Time.Now.AddMinutes(1);
        await app.SendAsync("bob@example.com", SignInCode.Samples[0]);

        Assert.Equal(["bob@example.com", "olena@example.com"], await FindAsync(app, new()));
        Assert.Equal(["olena@example.com"], await FindAsync(app, new() { To = "lena" }));
        Assert.Equal(["bob@example.com"], await FindAsync(app, new() { Letters = [nameof(SignInCode)] }));
        Assert.Equal(["olena@example.com"], await FindAsync(app, new() { Statuses = [EmailStatus.Sent, EmailStatus.Failed] }));
    }

    [Fact]
    public async Task A_page_of_the_journal_says_how_many_letters_there_are()
    {
        await using var app = await TestApp.CreateAsync();
        for (var i = 0; i < 3; i++) await app.SendAsync($"n{i}@example.com", Receipt.Samples[0]);

        var page = await app.AskAsync<IEmailJournal, PagedList<EmailSummary>>(j => j.FindAsync(new() { Skip = 2, Take = 2 }));
        Assert.Equal((1, 3), (page.Items.Count, page.Total));
    }

    [Fact]
    public async Task A_sent_letter_is_shown_exactly_as_it_went_out()
    {
        await using var app = await TestApp.CreateAsync();
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        await app.RunJobsAsync();

        var email = await app.ReadAsync(id);
        Assert.Equal("Receipt", email.Summary.LetterName);
        Assert.Equal(app.Mail.Taken[0].Html, email.Content!.MailHtml);
        Assert.Contains("data:image/png;base64,", email.Content.Html, StringComparison.Ordinal);
        Assert.Equal($"provider-{id}", email.ProviderId);
    }

    [Fact]
    public async Task Sending_again_adds_a_letter_that_points_to_the_first()
    {
        await using var app = await TestApp.CreateAsync();
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        Assert.False((await AgainAsync(app, id)).IsSuccess);
        await app.RunJobsAsync();

        var again = await AgainAsync(app, id);
        await app.RunJobsAsync();
        Assert.Equal(2, app.Mail.Taken.Count);
        Assert.Equal(app.Mail.Taken[0].Html, app.Mail.Taken[1].Html);
        Assert.Equal(id, (await app.ReadAsync(again.Value)).RepeatOf);
    }

    [Fact]
    public async Task A_letter_sent_again_keeps_its_pictures_as_long_as_itself()
    {
        await using var app = await TestApp.CreateAsync(o => o.KeepFor = TimeSpan.FromDays(90));
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        await app.RunJobsAsync();
        app.Time.Now = app.Time.Now.AddDays(80);
        var again = (await AgainAsync(app, id)).Value;
        await app.RunJobsAsync();

        app.Time.Now = app.Time.Now.AddDays(20);
        await app.DoAsync<EmailUpkeep>(u => u.DeleteOldAsync(CancellationToken.None));
        Assert.Single((await app.ReadAsync(again)).Content!.Pictures);

        app.Time.Now = app.Time.Now.AddDays(80);
        await app.DoAsync<EmailUpkeep>(u => u.DeleteOldAsync(CancellationToken.None));
        Assert.Equal(0, await app.AskAsync<EmailDatabase, int>(async database =>
        {
            await using var db = await database.OpenAsync(CancellationToken.None);
            return await db.Set<EmailRecord>().CountAsync() + await db.Set<EmailPicture>().CountAsync();
        }));
    }

    [Fact]
    public async Task A_dead_code_is_not_sent_again()
    {
        await using var app = await TestApp.CreateAsync();
        var id = (await app.SendAsync("olena@example.com", SignInCode.Samples[0])).Value;
        await app.RunJobsAsync();
        app.Time.Now = app.Time.Now.AddMinutes(11);

        Assert.Equal(EmailFailureCodes.Expired, (await AgainAsync(app, id)).Failure!.Code);
    }

    [Theory]
    [InlineData(EmailStatus.Sent)]
    [InlineData(EmailStatus.Failed)]
    [InlineData(EmailStatus.Expired)]
    public async Task A_letter_with_a_code_is_never_shown_and_is_erased_at_its_end(EmailStatus end)
    {
        await using var app = await TestApp.CreateAsync();
        var id = (await app.SendAsync("olena@example.com", SignInCode.Samples[0])).Value;
        await HiddenAsync();
        Assert.NotEqual((0, 0), await StoredAsync());

        if (end == EmailStatus.Failed) app.Mail.Answer = _ => Failure.Business("No such mailbox.");
        if (end == EmailStatus.Expired) app.Time.Now = app.Time.Now.AddMinutes(11);
        await app.RunJobsAsync();

        Assert.Equal(end, (await HiddenAsync()).Summary.Status);
        Assert.Equal((0, 0), await StoredAsync());
        if (end == EmailStatus.Sent) Assert.Contains("482913", app.Mail.Taken[0].Html, StringComparison.Ordinal);
        if (end != EmailStatus.Expired) Assert.Equal(EmailFailureCodes.NotKept, (await AgainAsync(app, id)).Failure!.Code);

        async Task<EmailDetails> HiddenAsync()
        {
            var email = await app.ReadAsync(id);
            var row = (await app.AskAsync<IEmailJournal, PagedList<EmailSummary>>(j => j.FindAsync(new()))).Items.Single();
            Assert.Equal((null, null, null), (email.Content, email.Summary.Subject, row.Subject));
            Assert.False(email.Summary.KeepContent || row.KeepContent);
            return email;
        }

        async Task<(int Subject, int Body)> StoredAsync() => await app.AskAsync<EmailDatabase, (int, int)>(async database =>
        {
            await using var db = await database.OpenAsync(CancellationToken.None);
            var row = await db.Set<EmailRecord>().SingleAsync();
            return (row.Subject.Length, row.Body.Length);
        });
    }

    [Theory]
    [InlineData(true, EmailStatus.Delivered)]
    [InlineData(false, EmailStatus.Bounced)]
    public async Task A_report_of_the_mail_service_changes_the_status(bool delivered, EmailStatus status)
    {
        await using var app = await TestApp.CreateAsync();
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        await app.RunJobsAsync();

        Assert.True(await app.AskAsync<IEmailJournal, bool>(j => j.ReportAsync($"provider-{id}", delivered, "Said the service")));
        Assert.False(await app.AskAsync<IEmailJournal, bool>(j => j.ReportAsync("unknown", delivered)));
        var email = await app.ReadAsync(id);
        Assert.Equal((status, "Said the service"), (email.Summary.Status, email.Summary.Problem));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task A_report_without_an_id_is_about_no_letter(string? providerId)
    {
        await using var app = await TestApp.CreateAsync();
        app.Mail.Answer = _ => Result.Ok("");
        var sent = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        await app.RunJobsAsync();
        var queued = (await app.SendAsync("ivan@example.com", Receipt.Samples[0])).Value;

        Assert.False(await app.AskAsync<IEmailJournal, bool>(j => j.ReportAsync(providerId, delivered: true)));

        Assert.Equal(EmailStatus.Sent, (await app.ReadAsync(sent)).Summary.Status);
        Assert.Equal(EmailStatus.Queued, (await app.ReadAsync(queued)).Summary.Status);
    }

    [Fact]
    public async Task Old_letters_are_deleted_with_their_attempts_and_logos()
    {
        await using var app = await TestApp.CreateAsync(o => o.KeepFor = TimeSpan.FromDays(30));
        await app.SendAsync("old@example.com", Receipt.Samples[0]);
        await app.RunJobsAsync();
        app.Time.Now = app.Time.Now.AddDays(33);
        await app.SendAsync("new@example.com", SignInCode.Samples[0]);
        await app.DoAsync<EmailUpkeep>(u => u.DeleteOldAsync(CancellationToken.None));

        Assert.Equal(["new@example.com"], await FindAsync(app, new()));
    }

    private static Task<Result<Guid>> AgainAsync(TestApp app, Guid id) => app.AskAsync<IEmailJournal, Result<Guid>>(j => j.SendAgainAsync(id));

    private static Task<List<string>> FindAsync(TestApp app, EmailFilter filter) =>
        app.AskAsync<IEmailJournal, List<string>>(async j => [.. (await j.FindAsync(filter)).Items.Select(e => e.To)]);
}
