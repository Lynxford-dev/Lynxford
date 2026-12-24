using System.Reflection;
using Lynxford.Email.Tests.Model;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Email.Tests.Sending;

// What the audit of December 2026 found in the sending.
public class DeliveryEdgeTests
{
    [Fact]
    public async Task A_letter_whose_answer_is_lost_goes_out_twice_at_most()
    {
        await using var app = await TestApp.CreateAsync();
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        var sent = 0;
        app.Mail.Arriving = () =>
        {
            sent++;
            return RunSqlAsync(app, "EXEC sp_rename 'email.EmailAttempts.Error', 'Lost'");
        };
        for (var i = 0; i < 4; i++)
        {
            await Record.ExceptionAsync(app.RunJobsAsync);
            await RunSqlAsync(app, "IF COL_LENGTH('email.EmailAttempts', 'Lost') IS NOT NULL EXEC sp_rename 'email.EmailAttempts.Lost', 'Error'");
            app.Time.Now = app.Time.Now.AddMinutes(12);
            await app.DoAsync<EmailUpkeep>(u => u.FindForgottenAsync(CancellationToken.None));
        }

        Assert.Equal((2, EmailStatus.Failed), (sent, (await app.ReadAsync(id)).Summary.Status));
    }

    [Fact]
    public async Task A_database_away_for_a_moment_does_not_lose_the_answer()
    {
        await using var app = await TestApp.CreateAsync();
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        Task back = Task.CompletedTask;
        app.Mail.Arriving = async () =>
        {
            await RunSqlAsync(app, "EXEC sp_rename 'email.EmailAttempts.Error', 'Lost'");
            back = Task.Run(async () =>
            {
                await Task.Delay(300);
                await RunSqlAsync(app, "EXEC sp_rename 'email.EmailAttempts.Lost', 'Error'");
            });
        };

        await app.RunJobsAsync();
        await back;

        Assert.Equal(EmailStatus.Sent, (await app.ReadAsync(id)).Summary.Status);
    }

    [Fact]
    public async Task No_delay_means_at_once_not_never()
    {
        await using var app = await TestApp.CreateAsync(o => o.RetryDelays = [TimeSpan.Zero, TimeSpan.FromMinutes(5)]);
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        app.Mail.GoDown();

        await app.RunJobsAsync();

        Assert.Equal((id, TimeSpan.Zero), Assert.Single(app.Jobs.Queue));
    }

    [Fact]
    public async Task A_server_whose_clock_is_a_little_behind_sends_too()
    {
        await using var app = await TestApp.CreateAsync();
        await app.SendAsync("olena@example.com", SignInCode.Samples[0]);
        app.Time.Now = app.Time.Now.AddMilliseconds(-100);

        await app.RunJobsAsync();

        Assert.Single(app.Mail.Taken);
    }

    [Fact]
    public async Task Of_twenty_requests_at_once_one_gets_a_code()
    {
        await using var app = await TestApp.CreateAsync();

        var answers = await Task.WhenAll(Enumerable.Range(0, 20).Select(i => Task.Run(() => app.SendAsync("olena@example.com", new SignInCode($"{i}")))));

        Assert.Single(answers, a => a.IsSuccess);
        Assert.All(answers.Where(a => !a.IsSuccess), a => Assert.Equal(EmailFailureCodes.TooSoon, a.Failure!.Code));
    }

    [Fact]
    public async Task A_letter_that_came_back_stays_so_when_an_older_report_arrives()
    {
        await using var app = await TestApp.CreateAsync();
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        await app.RunJobsAsync();
        await app.AskAsync<IEmailJournal, bool>(j => j.ReportAsync($"provider-{id}", delivered: false, "550 no mailbox"));

        Assert.True(await app.AskAsync<IEmailJournal, bool>(j => j.ReportAsync($"provider-{id}", delivered: true)));

        var summary = (await app.ReadAsync(id)).Summary;
        Assert.Equal((EmailStatus.Bounced, "550 no mailbox"), (summary.Status, summary.Problem));
    }

    [Fact]
    public async Task A_letter_that_cannot_be_opened_is_not_promised_again()
    {
        await using var app = await TestApp.CreateAsync();
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        await app.RunJobsAsync();
        await RunSqlAsync(app, "UPDATE email.Emails SET Subject = 0x01, Body = 0x01");

        Assert.Equal(EmailFailureCodes.NotKept, (await app.AskAsync<IEmailJournal, Result<Guid>>(j => j.SendAgainAsync(id))).Failure?.Code);
    }

    [Fact]
    public async Task A_journal_kept_for_ever_is_not_an_error()
    {
        await using var app = await TestApp.CreateAsync(o => o.KeepFor = TimeSpan.MaxValue);
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        await app.RunJobsAsync();

        await app.DoAsync<EmailUpkeep>(u => u.DeleteOldAsync(CancellationToken.None));

        Assert.Equal(id, (await app.ReadAsync(id)).Summary.Id);
    }

    [Fact]
    public void A_picture_is_found_by_its_whole_name_and_keeps_its_type()
    {
        var resources = new Resources("Shop.logo.png", "Shop.dark-logo.png", "Shop.photo.jpg");

        Assert.Equal("image/png", LetterPicture.FromResource(resources, "logo.png").ContentType);
        Assert.Equal("image/jpeg", LetterPicture.FromResource(resources, "photo.jpg").ContentType);
        Assert.Throws<InvalidOperationException>(() => LetterPicture.FromResource(resources, "go.png"));
    }

    private static Task RunSqlAsync(TestApp app, string sql) => app.DoAsync<IDbContextFactory<ShopDbContext>>(async f =>
    {
        await using var db = await f.CreateDbContextAsync();
        await db.Database.ExecuteSqlRawAsync(sql);
    });

    private sealed class Resources(params string[] names) : Assembly
    {
        public override string[] GetManifestResourceNames() => names;

        public override Stream? GetManifestResourceStream(string name) => new MemoryStream([1, 2, 3]);

        public override AssemblyName GetName() => new("Shop");
    }
}
