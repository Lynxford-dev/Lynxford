using System.Diagnostics.CodeAnalysis;
using Lynxford.Operations;
using Mediator;

namespace Lynxford.Blazor.Tests;

internal sealed record GetPrice(string Item) : IReadOperation<Result<int>>
{
    public static string Permission => "prices.read";

    internal sealed class Handler(PriceServer server) : IQueryHandler<GetPrice, Result<int>>
    {
        public async ValueTask<Result<int>> Handle(GetPrice query, CancellationToken cancellationToken) => await server.AskAsync(query.Item);
    }
}

/// <summary>Answers each question when the test says so.</summary>
internal sealed class PriceServer
{
    private readonly Dictionary<string, TaskCompletionSource<Result<int>>> questions = [];

    public List<string> Asked { get; } = [];

    [SuppressMessage("Usage", "VSTHRD003", Justification = "The test ends the task itself.")]
    public Task<Result<int>> AskAsync(string item)
    {
        Asked.Add(item);
        questions[item] = new(TaskCreationOptions.RunContinuationsAsynchronously);
        return questions[item].Task;
    }

    public void Answer(string item, Result<int> answer) => questions[item].SetResult(answer);

    public void Break(string item) => questions[item].SetException(new InvalidOperationException("Server=secret"));
}
