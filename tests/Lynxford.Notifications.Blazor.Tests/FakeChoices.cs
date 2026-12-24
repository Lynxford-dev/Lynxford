namespace Lynxford.Notifications.Blazor.Tests;

internal sealed class FakeChoices : INoticeChoices
{
    public List<string> Made { get; } = [];

    public bool Letters { get; set; } = true;

    public Task<NoticeSettings> GetAsync(Guid userId, CancellationToken ct) => Task.FromResult(new NoticeSettings(Letters,
    [
        new("KeyBroken", "A key stopped working", null, "Clients", true, true, true, NoticeEmail.On),
        new("VaultReset", "The vault was reset", null, "Security", true, false, true, NoticeEmail.Always),
    ]));

    public Task<Result> SetAsync(Guid userId, string kind, NoticeChannel channel, bool enabled, CancellationToken ct)
    {
        Made.Add($"{kind} {channel} {enabled}");
        return Task.FromResult(Result.Ok());
    }

    public Task SetLettersAsync(Guid userId, bool enabled, CancellationToken ct)
    {
        Letters = enabled;
        return Task.CompletedTask;
    }
}
