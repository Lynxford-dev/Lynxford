using Lynxford.Email.Tests.Model;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Email.Tests.Sending;

public class DeliveryTests
{
    [Fact]
    public async Task While_the_mail_service_is_down_a_letter_waits_longer_after_each_attempt()
    {
        await using var app = await TestApp.CreateAsync(o => o.RetryDelays = [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5)]);
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        app.Mail.GoDown();

        await app.RunJobsAsync();
        Assert.Equal((id, TimeSpan.FromMinutes(1)), Assert.Single(app.Jobs.Queue));
        app.Time.Now = app.Time.Now.AddMinutes(1);
        await app.RunJobsAsync();
        Assert.Equal((id, TimeSpan.FromMinutes(5)), Assert.Single(app.Jobs.Queue));

        app.Mail.ComeBack();
        app.Time.Now = app.Time.Now.AddMinutes(5);
        await app.RunJobsAsync();
        var email = await app.ReadAsync(id);
        Assert.Equal(EmailStatus.Sent, email.Summary.Status);
        Assert.Equal(["HttpRequestException: The mail service is down", "HttpRequestException: The mail service is down", null], email.Tries.Select(t => t.Error));
        Assert.Single(app.Mail.Taken);
    }

    [Fact]
    public async Task After_the_last_attempt_the_letter_has_failed()
    {
        await using var app = await TestApp.CreateAsync(o => o.RetryDelays = [TimeSpan.FromMinutes(1)]);
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        app.Mail.GoDown();
        await app.RunJobsAsync();
        app.Time.Now = app.Time.Now.AddMinutes(1);
        await app.RunJobsAsync();

        Assert.Empty(app.Jobs.Queue);
        Assert.Equal(EmailStatus.Failed, (await app.ReadAsync(id)).Summary.Status);
    }

    [Fact]
    public async Task A_letter_the_service_will_never_take_is_not_tried_again()
    {
        await using var app = await TestApp.CreateAsync();
        app.Mail.Answer = _ => Failure.Business("No such mailbox");
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        await app.RunJobsAsync();

        var email = await app.ReadAsync(id);
        Assert.Equal((EmailStatus.Failed, "No such mailbox", 1), (email.Summary.Status, email.Summary.Problem, email.Tries.Count));
        Assert.Empty(app.Jobs.Queue);
    }

    [Fact]
    public async Task A_code_that_no_longer_works_is_not_sent()
    {
        await using var app = await TestApp.CreateAsync();
        var id = (await app.SendAsync("olena@example.com", SignInCode.Samples[0])).Value;
        app.Time.Now = app.Time.Now.AddMinutes(10);
        await app.RunJobsAsync();

        Assert.Empty(app.Mail.Taken);
        Assert.Equal(EmailStatus.Expired, (await app.ReadAsync(id)).Summary.Status);
    }

    [Fact]
    public async Task A_letter_whose_next_attempt_would_be_too_late_expires_at_once()
    {
        await using var app = await TestApp.CreateAsync(o => o.RetryDelays = [TimeSpan.FromMinutes(15)]);
        app.Mail.GoDown();
        var id = (await app.SendAsync("olena@example.com", SignInCode.Samples[0])).Value;
        await app.RunJobsAsync();

        Assert.Equal(EmailStatus.Expired, (await app.ReadAsync(id)).Summary.Status);
        Assert.Empty(app.Jobs.Queue);
    }

    [Fact]
    public async Task A_letter_queued_many_times_is_sent_once()
    {
        await using var app = await TestApp.CreateAsync();
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => app.DoAsync<EmailDelivery>(d => d.RunAsync(id, CancellationToken.None))));

        Assert.Single(app.Mail.Taken);
    }

    [Fact]
    public async Task A_letter_is_free_again_when_the_app_stops_in_the_middle_of_an_attempt()
    {
        await using var app = await TestApp.CreateAsync();
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        using var stop = new CancellationTokenSource();
        app.Mail.Answer = _ =>
        {
            stop.Cancel();
            throw new OperationCanceledException(stop.Token);
        };
        await Assert.ThrowsAsync<OperationCanceledException>(() => app.DoAsync<EmailDelivery>(d => d.RunAsync(id, stop.Token)));

        app.Mail.ComeBack();
        await app.RunJobsAsync();
        Assert.Single(app.Mail.Taken);
    }

    [Fact]
    public async Task A_letter_whose_job_was_lost_is_found_again()
    {
        await using var app = await TestApp.CreateAsync();
        app.Jobs.IsAway = true;
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        app.Jobs.IsAway = false;
        await app.DoAsync<EmailUpkeep>(u => u.FindForgottenAsync(CancellationToken.None));
        Assert.Empty(app.Jobs.Queue);

        app.Time.Now = app.Time.Now.AddMinutes(2);
        await app.DoAsync<EmailUpkeep>(u => u.FindForgottenAsync(CancellationToken.None));
        Assert.Equal(id, Assert.Single(app.Jobs.Queue).Email);
        await app.RunJobsAsync();
        Assert.Single(app.Mail.Taken);
    }

    [Fact]
    public async Task A_queue_that_is_late_does_not_get_the_same_letter_every_minute()
    {
        await using var app = await TestApp.CreateAsync();
        await app.SendAsync("olena@example.com", Receipt.Samples[0]);

        for (var i = 0; i < 15; i++)
        {
            app.Time.Now = app.Time.Now.AddMinutes(1);
            await app.DoAsync<EmailUpkeep>(u => u.FindForgottenAsync(CancellationToken.None));
        }

        // Its own job, one after two minutes and one ten minutes later.
        Assert.Equal(3, app.Jobs.Queue.Count);
    }

    [Fact]
    public async Task A_long_id_from_the_service_does_not_send_the_letter_again()
    {
        await using var app = await TestApp.CreateAsync();
        var providerId = new string('x', 300);
        app.Mail.Answer = _ => Result.Ok(providerId);
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        await app.RunJobsAsync();

        Assert.Equal(EmailStatus.Sent, (await app.ReadAsync(id)).Summary.Status);
        Assert.True(await app.AskAsync<IEmailJournal, bool>(j => j.ReportAsync(providerId, delivered: true)));
    }

    [Fact]
    public async Task A_letter_whose_attempts_never_end_is_given_up_after_the_last_one()
    {
        await using var app = await TestApp.CreateAsync(o => o.RetryDelays = [TimeSpan.FromMinutes(1)]);
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        var sent = 0;
        // The letter goes out, but its answer cannot be written down: as if the app had died in between.
        app.Mail.Arriving = () =>
        {
            sent++;
            return RunSqlAsync(app, "EXEC sp_rename 'email.EmailAttempts.Error', 'Lost'");
        };
        for (var i = 0; i < 5; i++)
        {
            await Record.ExceptionAsync(app.RunJobsAsync);
            await RunSqlAsync(app, "IF COL_LENGTH('email.EmailAttempts', 'Lost') IS NOT NULL EXEC sp_rename 'email.EmailAttempts.Lost', 'Error'");
            app.Time.Now = app.Time.Now.AddMinutes(12);
            await app.DoAsync<EmailUpkeep>(u => u.FindForgottenAsync(CancellationToken.None));
        }

        Assert.Equal((2, EmailStatus.Failed), (sent, (await app.ReadAsync(id)).Summary.Status));
    }

    [Fact]
    public async Task Letters_queued_before_the_redirect_go_to_it_too()
    {
        await using var app = await TestApp.CreateAsync(settings: new() { RedirectAllTo = "me@example.com" });
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        // A copy of the production database: its letters were queued for real people.
        await RunSqlAsync(app, "UPDATE email.Emails SET RedirectedTo = NULL");
        await app.RunJobsAsync();

        Assert.Equal("me@example.com", Assert.Single(app.Mail.Taken).To);
        Assert.Equal("me@example.com", (await app.ReadAsync(id)).RedirectedTo);
    }

    private static Task RunSqlAsync(TestApp app, string sql) => app.DoAsync<IDbContextFactory<ShopDbContext>>(async f =>
    {
        await using var db = await f.CreateDbContextAsync();
        await db.Database.ExecuteSqlRawAsync(sql);
    });
}
