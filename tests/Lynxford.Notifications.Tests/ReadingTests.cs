namespace Lynxford.Notifications.Tests;

public sealed class ReadingTests
{
    [Fact]
    public async Task A_look_at_the_list_clears_the_number_and_reads_nothing()
    {
        await using var app = await TestApp.CreateAsync();
        await app.SendAsync(new KeyBroken(5), TestApp.Ann);
        await app.SendAsync(new KeyBroken(6), TestApp.Ann);
        var before = await app.CountAsync(TestApp.Ann);

        await app.DoAsync<INoticeFeed>(f => f.SeeAsync(TestApp.Ann, null, default));

        Assert.Equal((2, 2, "/clients/6"), (before.Unseen, before.Unread, before.Newest!.Link));
        Assert.Equal(new(0, 2, null), await app.CountAsync(TestApp.Ann));
    }

    [Fact]
    public async Task What_one_reads_stays_unread_for_the_others()
    {
        await using var app = await TestApp.CreateAsync();
        await app.SendAsync(new KeyBroken(5), TestApp.Ann, TestApp.Bob);

        await app.ReadNewestAsync(TestApp.Ann);

        Assert.Empty(await app.FeedAsync(TestApp.Ann, unreadOnly: true));
        Assert.Single(await app.FeedAsync(TestApp.Bob, unreadOnly: true));
    }

    [Fact]
    public async Task One_manager_confirms_for_all_managers_and_the_accountant_still_has_to()
    {
        await using var app = await TestApp.CreateAsync();
        await app.SendForAllAsync(new KeyBroken(5), TestApp.Ann, TestApp.Bob);
        await app.SendAsync(new KeyBroken(5), TestApp.Eve);
        var told = false;
        using var listening = app.Signals.Subscribe(new NoticesOf(TestApp.Bob), () => told = true);

        await app.ReadNewestAsync(TestApp.Ann);

        var forBob = Assert.Single(await app.FeedAsync(TestApp.Bob));
        Assert.Equal(TestApp.Ann, forBob.ReadBy);
        Assert.NotNull(forBob.ReadAt);
        Assert.True(told);
        Assert.Single(await app.FeedAsync(TestApp.Eve, unreadOnly: true));
    }

    [Fact]
    public async Task Somebody_it_was_not_sent_to_cannot_close_it()
    {
        await using var app = await TestApp.CreateAsync();
        await app.SendForAllAsync(new KeyBroken(5), TestApp.Ann);
        var id = (await app.FeedAsync(TestApp.Ann))[0].Id;

        await app.DoAsync<INoticeFeed>(f => f.ReadAsync(TestApp.Eve, id, default));

        Assert.Single(await app.FeedAsync(TestApp.Ann, unreadOnly: true));
    }

    [Fact]
    public async Task Reading_all_leaves_what_has_to_be_confirmed()
    {
        await using var app = await TestApp.CreateAsync();
        await app.SendForAllAsync(new KeyBroken(5), TestApp.Ann);
        await app.SendAsync(new KeyBroken(6), TestApp.Ann);

        await app.DoAsync<INoticeFeed>(f => f.ReadAllAsync(TestApp.Ann, null, default));

        Assert.Equal("/clients/5", Assert.Single(await app.FeedAsync(TestApp.Ann, unreadOnly: true)).Link);
    }

    [Fact]
    public async Task A_feed_of_one_company_holds_its_own_notices_and_those_of_no_company()
    {
        await using var app = await TestApp.CreateAsync();
        await app.SendAsync(new KeyBroken(5) { Scope = "company:1" }, TestApp.Ann);
        await app.SendAsync(new KeyBroken(6) { Scope = "company:2" }, TestApp.Ann);
        await app.SendAsync(new Tip("A new version"), TestApp.Ann);

        Assert.Equal(["A new version", "The key does not work"], (await app.FeedAsync(TestApp.Ann, "company:1")).Select(n => n.Title));
        Assert.Equal(3, (await app.FeedAsync(TestApp.Ann)).Count);
    }
}
