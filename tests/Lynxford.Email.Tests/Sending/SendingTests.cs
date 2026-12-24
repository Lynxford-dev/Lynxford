using Lynxford.Data;
using Lynxford.Email.Tests.Model;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Email.Tests.Sending;

public class SendingTests
{
    [Fact]
    public async Task A_letter_reaches_the_mail_service_with_its_text_and_pictures()
    {
        await using var app = await TestApp.CreateAsync();
        var id = (await app.SendAsync("olena@example.com", Receipt.Samples[0])).Value;
        await app.RunJobsAsync();

        var sent = Assert.Single(app.Mail.Taken);
        Assert.Equal((id, "olena@example.com", "Receipt for Олена"), (sent.Id, sent.To, sent.Subject));
        Assert.Equal("The Shop", sent.From.DisplayName);
        Assert.Contains($"cid:{Receipt.Logo.Id}", sent.Html, StringComparison.Ordinal);
        Assert.Contains("Hello, Олена.", sent.Text, StringComparison.Ordinal);
        Assert.Equal(Receipt.Logo.Content.ToArray(), Assert.Single(sent.Pictures).Content.ToArray());
    }

    [Fact]
    public async Task What_a_letter_says_is_not_readable_in_the_database()
    {
        await using var app = await TestApp.CreateAsync();
        await app.SendAsync("olena@example.com", SignInCode.Samples[0]);

        var stored = await app.AskAsync<IDbContextFactory<ShopDbContext>, EmailRecord>(async f =>
        {
            await using var db = await f.CreateDbContextAsync();
            return await db.Set<EmailRecord>().SingleAsync();
        });
        Assert.DoesNotContain("482913", System.Text.Encoding.UTF8.GetString(stored.Subject), StringComparison.Ordinal);
        Assert.DoesNotContain("482913", System.Text.Encoding.UTF8.GetString(stored.Body), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_letter_saved_with_data_leaves_only_when_the_data_is_committed()
    {
        await using var app = await TestApp.CreateAsync();
        var refused = await OrderAsync(app, Failure.Business("Out of stock"));
        Assert.False(refused.IsSuccess);
        Assert.Empty(app.Jobs.Queue);

        await OrderAsync(app, Result.Ok());
        Assert.Single(app.Jobs.Queue);
    }

    [Theory]
    [InlineData("nobody")]
    [InlineData("Olena <olena@example.com>")]
    [InlineData("a@example.com, b@example.com")]
    [InlineData("")]
    public async Task A_wrong_address_is_refused(string address)
    {
        await using var app = await TestApp.CreateAsync();

        Assert.Equal(FailureKind.Validation, (await app.SendAsync(address, Receipt.Samples[0])).Failure!.Kind);
    }

    [Fact]
    public async Task An_address_longer_than_any_mailbox_is_refused()
    {
        await using var app = await TestApp.CreateAsync();

        Assert.Equal(FailureKind.Validation, (await app.SendAsync($"{new string('a', 320)}@example.com", Receipt.Samples[0])).Failure!.Kind);
    }

    [Fact]
    public async Task The_same_letter_is_not_repeated_within_its_cooldown()
    {
        await using var app = await TestApp.CreateAsync();
        Assert.True((await app.SendAsync("olena@example.com", new SignInCode("1"))).IsSuccess);

        Assert.Equal(EmailFailureCodes.TooSoon, (await app.SendAsync("olena@example.com", new SignInCode("2"))).Failure!.Code);
        Assert.True((await app.SendAsync("bob@example.com", new SignInCode("3"))).IsSuccess);
        app.Time.Now = app.Time.Now.AddMinutes(1);
        Assert.True((await app.SendAsync("olena@example.com", new SignInCode("4"))).IsSuccess);
    }

    [Fact]
    public async Task Each_purpose_of_a_letter_has_a_cooldown_of_its_own()
    {
        await using var app = await TestApp.CreateAsync();
        Assert.True((await app.SendAsync("olena@example.com", new SignInCode("1") { Purpose = "sign-in" })).IsSuccess);

        Assert.True((await app.SendAsync("olena@example.com", new SignInCode("2") { Purpose = "new-password" })).IsSuccess);
        Assert.Equal(EmailFailureCodes.TooSoon, (await app.SendAsync("olena@example.com", new SignInCode("3") { Purpose = "sign-in" })).Failure!.Code);
    }

    [Fact]
    public async Task Outside_of_production_every_letter_goes_to_one_address()
    {
        await using var app = await TestApp.CreateAsync(settings: new() { RedirectAllTo = "dev@example.com" });
        await app.SendAsync("customer@example.com", Receipt.Samples[1]);
        await app.RunJobsAsync();

        var sent = Assert.Single(app.Mail.Taken);
        Assert.Equal(("dev@example.com", "[customer@example.com] Receipt for Bob"), (sent.To, sent.Subject));
    }

    [Fact]
    public async Task A_logo_is_stored_once_for_all_letters()
    {
        await using var app = await TestApp.CreateAsync();
        await app.SendAsync("a@example.com", Receipt.Samples[0]);
        await app.SendAsync("b@example.com", Receipt.Samples[1]);

        Assert.Equal(1, await app.AskAsync<IDbContextFactory<ShopDbContext>, int>(async f =>
        {
            await using var db = await f.CreateDbContextAsync();
            return await db.Set<EmailPicture>().CountAsync();
        }));
    }

    [Fact]
    public async Task Letters_with_a_new_logo_sent_at_one_moment_are_all_saved()
    {
        await using var app = await TestApp.CreateAsync();
        var sent = await Task.WhenAll(Enumerable.Range(0, 12).Select(i => app.SendAsync($"n{i}@example.com", Receipt.Samples[0])));

        Assert.All(sent, s => Assert.True(s.IsSuccess));
    }

    private static Task<Result> OrderAsync(TestApp app, Result outcome) =>
        app.AskAsync<ILetterSender, Result>(letters => app.AskAsync<IDbContextFactory<ShopDbContext>, Result>(f =>
            f.ExecuteInTransactionAsync(async (db, ct) =>
            {
                db.Orders.Add(new Order());
                await letters.SendWithSaveAsync(db, "olena@example.com", Receipt.Samples[0], ct);
                await db.SaveChangesAsync(ct);
                return outcome;
            })));
}
