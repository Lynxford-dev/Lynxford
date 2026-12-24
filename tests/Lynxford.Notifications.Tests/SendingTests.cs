using Lynxford.Data;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Notifications.Tests;

public sealed class SendingTests
{
    [Fact]
    public async Task A_notice_reaches_everybody_it_was_sent_to_and_nobody_else()
    {
        await using var app = await TestApp.CreateAsync();

        await app.SendAsync(new KeyBroken(5), TestApp.Ann, TestApp.Bob, TestApp.Ann);

        var item = Assert.Single(await app.FeedAsync(TestApp.Ann));
        Assert.Equal(("The key does not work", "/clients/5", 1), (item.Title, item.Link, item.Times));
        Assert.Single(await app.FeedAsync(TestApp.Bob));
        Assert.Empty(await app.FeedAsync(TestApp.Eve));
    }

    [Fact]
    public async Task It_is_saved_with_the_data_or_not_at_all()
    {
        await using var app = await TestApp.CreateAsync();

        Assert.True(await OrderAsync(app, "first"));
        Assert.False(await OrderAsync(app, "first"));

        Assert.Single(await app.FeedAsync(TestApp.Ann));
    }

    [Fact]
    public async Task Pages_learn_of_it_only_after_the_commit()
    {
        await using var app = await TestApp.CreateAsync();
        var signals = 0;
        using var listening = app.Signals.Subscribe(new NoticesOf(TestApp.Ann), () => signals++);

        await app.DoAsync<IDbContextFactory<ShopDbContext>>(async f =>
        {
            await using var db = await f.CreateDbContextAsync();
            await using var transaction = await db.Database.BeginTransactionAsync();
            await app.DoAsync<INoticeSender>(s => s.SendWithSaveAsync(db, new Tip("Hello"), [TestApp.Ann]));
            await db.SaveChangesAsync();
            Assert.Equal(0, signals);
            await transaction.CommitAsync();
        });

        Assert.Equal(1, signals);
    }

    [Fact]
    public async Task A_new_notice_takes_the_place_of_the_unread_one_about_the_same_matter()
    {
        await using var app = await TestApp.CreateAsync();
        await app.SendAsync(new NewMessage(1), TestApp.Ann, TestApp.Bob);
        await app.ReadNewestAsync(TestApp.Bob);
        await app.SendAsync(new NewMessage(2), TestApp.Ann);
        await app.SendAsync(new NewMessage(1), TestApp.Ann, TestApp.Bob);
        await app.SendAsync(new NewMessage(1), TestApp.Ann);

        Assert.Equal([3, 1], (await app.FeedAsync(TestApp.Ann)).Select(n => n.Times));
        // Bob had read the first: it is history, and the second counts from one.
        Assert.Equal([1, 1], (await app.FeedAsync(TestApp.Bob)).Select(n => n.Times));
    }

    [Fact]
    public async Task Many_at_once_about_one_matter_leave_one()
    {
        await using var app = await TestApp.CreateAsync();

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => app.SendAsync(new NewMessage(1), TestApp.Ann)));

        Assert.Single(await app.FeedAsync(TestApp.Ann));
    }

    [Fact]
    public async Task A_settled_matter_leaves_the_unread_lists_and_stays_in_the_history()
    {
        await using var app = await TestApp.CreateAsync();
        await app.SendAsync(new KeyBroken(5), TestApp.Ann, TestApp.Bob);
        await app.SendAsync(new KeyBroken(6), TestApp.Ann);
        await app.ReadNewestAsync(TestApp.Bob);

        await app.DoAsync<INoticeSender>(s => s.WithdrawAsync("key:5"));

        Assert.Equal("/clients/6", Assert.Single(await app.FeedAsync(TestApp.Ann)).Link);
        Assert.Single(await app.FeedAsync(TestApp.Bob));
    }

    [Fact]
    public async Task Somebody_who_left_the_company_keeps_nothing_about_it()
    {
        await using var app = await TestApp.CreateAsync();
        await app.SendAsync(new KeyBroken(5) { Scope = "company:1" }, TestApp.Ann, TestApp.Bob);
        await app.SendAsync(new KeyBroken(6) { Scope = "company:2" }, TestApp.Ann);

        await app.DoAsync<INoticeSender>(s => s.RemoveAsync(TestApp.Ann, "company:1"));

        Assert.Equal("/clients/6", Assert.Single(await app.FeedAsync(TestApp.Ann)).Link);
        Assert.Single(await app.FeedAsync(TestApp.Bob));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("//evil.example")]
    [InlineData("/\\evil.example")]
    [InlineData("clients/5")]
    public async Task A_link_that_could_lead_astray_is_refused(string link)
    {
        await using var app = await TestApp.CreateAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.SendAsync(new Tip("Hello", Link: link), TestApp.Ann));
    }

    [Fact]
    public async Task A_text_that_is_too_long_is_cut_and_the_data_is_saved()
    {
        await using var app = await TestApp.CreateAsync();

        await app.SendAsync(new Tip(new string('a', 1000), new string('b', 5000), "https://example.com"), TestApp.Ann);

        var item = Assert.Single(await app.FeedAsync(TestApp.Ann));
        Assert.Equal((300, 2000), (item.Title.Length, item.Text!.Length));
    }

    [Fact]
    public async Task Old_notices_are_deleted()
    {
        await using var app = await TestApp.CreateAsync();
        await app.SendAsync(new KeyBroken(5), TestApp.Ann);
        app.Time.Now = app.Time.Now.AddDays(60);
        await app.SendAsync(new KeyBroken(6), TestApp.Ann);
        app.Time.Now = app.Time.Now.AddDays(60);

        await app.Upkeep.DeleteOldAsync(default);

        Assert.Equal("/clients/6", Assert.Single(await app.FeedAsync(TestApp.Ann)).Link);
    }

    private static Task<bool> OrderAsync(TestApp app, string name) => app.AskAsync<IDbContextFactory<ShopDbContext>, bool>(async f =>
    {
        await using var db = await f.CreateDbContextAsync();
        db.Orders.Add(new() { Name = name });
        await app.DoAsync<INoticeSender>(s => s.SendWithSaveAsync(db, new Tip($"Order {name}"), [TestApp.Ann]));
        return (await db.SaveAsync(default)).IsSuccess;
    });
}
