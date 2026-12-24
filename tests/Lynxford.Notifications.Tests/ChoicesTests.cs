namespace Lynxford.Notifications.Tests;

public sealed class ChoicesTests
{
    [Fact]
    public async Task A_kind_switched_off_on_the_site_no_longer_comes()
    {
        await using var app = await TestApp.CreateAsync();
        await app.ChooseAsync(TestApp.Ann, nameof(KeyBroken), NoticeChannel.Site, false);

        await app.SendAsync(new KeyBroken(5), TestApp.Ann, TestApp.Bob);

        Assert.Empty(await app.FeedAsync(TestApp.Ann));
        Assert.Single(await app.FeedAsync(TestApp.Bob));
        // The letter is a choice of its own.
        Assert.Equal([(nameof(KeyBroken), TestApp.Ann), (nameof(KeyBroken), TestApp.Bob)], app.Mailer.Queued);
    }

    [Fact]
    public async Task Letters_follow_the_kind_until_the_user_decides()
    {
        await using var app = await TestApp.CreateAsync();
        await app.ChooseAsync(TestApp.Ann, nameof(KeyBroken), NoticeChannel.Email, false);
        await app.ChooseAsync(TestApp.Ann, nameof(NewMessage), NoticeChannel.Email, true);

        await app.SendAsync(new KeyBroken(5), TestApp.Ann, TestApp.Bob);
        await app.SendAsync(new NewMessage(1), TestApp.Ann, TestApp.Bob);
        await app.SendAsync(new Tip("Hello"), TestApp.Ann, TestApp.Bob);

        Assert.Equal([(nameof(KeyBroken), TestApp.Bob), (nameof(NewMessage), TestApp.Ann)], app.Mailer.Queued);
    }

    [Fact]
    public async Task No_letters_at_all_still_lets_the_important_one_through_and_forgets_no_choice()
    {
        await using var app = await TestApp.CreateAsync();
        await app.ChooseAsync(TestApp.Ann, nameof(NewMessage), NoticeChannel.Email, true);
        await LettersAsync(app, false);
        await app.SendAsync(new KeyBroken(5), TestApp.Ann);
        await app.SendAsync(new NewMessage(1), TestApp.Ann);
        await app.SendAsync(new VaultReset(), TestApp.Ann);
        await LettersAsync(app, true);
        await app.SendAsync(new NewMessage(1), TestApp.Ann);

        Assert.Equal([nameof(VaultReset), nameof(NewMessage)], app.Mailer.Queued.Select(q => q.Kind));
    }

    [Theory]
    [InlineData(nameof(VaultReset), NoticeChannel.Site)]
    [InlineData(nameof(VaultReset), NoticeChannel.Email)]
    [InlineData(nameof(Tip), NoticeChannel.Email)]
    [InlineData("Nonsense", NoticeChannel.Site)]
    [InlineData("", NoticeChannel.Email)]
    public async Task What_may_not_be_chosen_is_refused(string kind, NoticeChannel channel)
    {
        await using var app = await TestApp.CreateAsync();

        Assert.False((await app.ChooseAsync(TestApp.Ann, kind, channel, false)).IsSuccess);
    }

    [Fact]
    public async Task The_settings_list_every_kind_by_its_name_with_what_holds()
    {
        await using var app = await TestApp.CreateAsync();
        await app.ChooseAsync(TestApp.Ann, nameof(KeyBroken), NoticeChannel.Site, false);
        await app.ChooseAsync(TestApp.Ann, nameof(KeyBroken), NoticeChannel.Site, true);
        await app.ChooseAsync(TestApp.Ann, nameof(KeyBroken), NoticeChannel.Email, false);

        var settings = await app.AskAsync<INoticeChoices, NoticeSettings>(c => c.GetAsync(TestApp.Ann, default));

        Assert.True(settings.Letters);
        Assert.Equal(["A tip", "A new message", "A key stopped working", "The vault was reset"], settings.Kinds.Select(k => k.Name));
        Assert.Equal((true, false), (settings.Kinds[2].OnSite, settings.Kinds[2].ByEmail));
        Assert.Equal((false, false), (settings.Kinds[3].CanChooseSite, settings.Kinds[3].CanChooseEmail));
    }

    private static Task LettersAsync(TestApp app, bool enabled) => app.DoAsync<INoticeChoices>(c => c.SetLettersAsync(TestApp.Ann, enabled, default));
}
