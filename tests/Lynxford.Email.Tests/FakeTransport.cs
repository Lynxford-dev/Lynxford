namespace Lynxford.Email.Tests;

// A mail service a test can switch off.
internal sealed class FakeTransport : IEmailTransport
{
    public List<OutgoingEmail> Taken { get; } = [];

    public Func<OutgoingEmail, Result<string>> Answer { get; set; } = e => Result.Ok($"provider-{e.Id}");

    public Task<Result<string>> SendAsync(OutgoingEmail email, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var answer = Answer(email);
        if (answer.IsSuccess) Taken.Add(email);
        return Task.FromResult(answer);
    }

    public void GoDown() => Answer = _ => throw new HttpRequestException("The mail service is down");

    public void ComeBack() => Answer = e => Result.Ok($"provider-{e.Id}");
}
