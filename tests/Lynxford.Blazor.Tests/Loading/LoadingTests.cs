using Bunit;
using Lynxford.Operations;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Blazor.Tests;

public sealed class LoadingTests : BunitContext
{
    private readonly PriceServer server = new();
    private readonly List<int> loaded = [];

    public LoadingTests()
    {
        Services.AddMediator(o => o.ServiceLifetime = ServiceLifetime.Scoped);
        Services.AddOperationScopes();
        Services.AddSingleton(server);
        Services.AddSingleton(new VisitServer());
        Services.AddLynxfordBlazor();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public async Task It_loads_shows_and_tells_the_page()
    {
        var part = Load("tea");
        Assert.True(part.Find(".lynx-load").HasAttribute("aria-busy"));

        server.Answer("tea", 5);

        await part.WaitForAssertionAsync(() => Assert.Equal("5", part.Find(".lynx-load").TextContent.Trim()));
        Assert.False(part.Find(".lynx-load").HasAttribute("aria-busy"));
        Assert.Equal([5], loaded);
    }

    [Fact]
    public async Task An_equal_operation_is_not_loaded_again_and_another_one_is()
    {
        var part = Load("tea");
        server.Answer("tea", 5);
        await part.WaitForAssertionAsync(() => Assert.Contains("5", part.Markup, StringComparison.Ordinal));

        part.Render(p => p.Add(x => x.Operation, new GetPrice("tea")));
        Assert.Equal(["tea"], server.Asked);

        part.Render(p => p.Add(x => x.Operation, new GetPrice("milk")));
        Assert.Equal(["tea", "milk"], server.Asked);
        Assert.Equal("5", part.Find(".lynx-load[aria-busy]").TextContent.Trim());
    }

    [Fact]
    public async Task A_late_answer_to_the_previous_question_is_dropped()
    {
        var part = Load("tea");
        part.Render(p => p.Add(x => x.Operation, new GetPrice("milk")));

        server.Answer("milk", 2);
        await part.WaitForAssertionAsync(() => Assert.Equal([2], loaded));
        server.Answer("tea", 5);
        await Task.Delay(50);

        Assert.Equal([2], loaded);
        Assert.Equal("2", part.Find(".lynx-load").TextContent.Trim());
    }

    [Fact]
    public async Task An_exception_is_shown_without_its_details_and_can_be_tried_again()
    {
        var part = Load("tea");
        server.Break("tea");
        await part.WaitForAssertionAsync(() => Assert.Contains("Something went wrong", part.Find("[role=alert]").TextContent, StringComparison.Ordinal));
        Assert.DoesNotContain("secret", part.Markup, StringComparison.Ordinal);

        _ = part.Find("button").ClickAsync(new());
        server.Answer("tea", 5);

        await part.WaitForAssertionAsync(() => Assert.Equal("5", part.Find(".lynx-load").TextContent.Trim()));
    }

    [Fact]
    public async Task A_cancelled_question_that_breaks_is_only_cancelled()
    {
        // SQL Server's client answers a cancelled query with its own exception, not always with OperationCanceledException.
        using var left = new CancellationTokenSource();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            var asking = Services.GetRequiredService<SafeSender>().SendAsync(new GetPrice("tea"), left.Token);
            await left.CancelAsync();
            server.Break("tea");
            await asking;
        });
    }

    [Fact]
    public async Task An_action_says_how_it_ended()
    {
        var actions = Services.GetRequiredService<LynxActions>();
        var toasts = Services.GetRequiredService<LynxToasts>();

        Assert.True(await RunAsync(5, "Bought"));
        Assert.False(await RunAsync(Failure.Business("Sold out"), "Bought"));
        Assert.False(await RunAsync(Failure.Conflict("Version 3", FailureCodes.Concurrency), "Bought"));

        Assert.Equal(["Bought", "Sold out", new LynxTexts().ChangedMeanwhile], toasts.Shown.Select(t => t.Text));

        Task<bool> RunAsync(Result<int> answer, string done)
        {
            var running = actions.RunAsync(new GetPrice("tea"), done);
            server.Answer("tea", answer);
            return running;
        }
    }

    private IRenderedComponent<LynxLoad<int>> Load(string item) => Render<LynxLoad<int>>(p => p
        .Add(x => x.Operation, new GetPrice(item))
        .Add(x => x.OnLoaded, loaded.Add)
        .Add(x => x.ChildContent, price => $"<b>{price}</b>"));
}
