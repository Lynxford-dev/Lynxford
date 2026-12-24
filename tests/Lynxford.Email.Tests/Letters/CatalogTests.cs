using Lynxford.Email.Tests.Model;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Email.Tests.Letters;

public class CatalogTests
{
    [Fact]
    public async Task Every_letter_of_the_app_is_listed_with_its_name()
    {
        await using var app = await TestApp.CreateAsync();
        var letters = await app.AskAsync<ILetterCatalog, IReadOnlyList<LetterInfo>>(c => Task.FromResult(c.Letters));

        Assert.Equal(
            [
                new("SignInCode", "A code to sign in", null, null, 1, false),
                new("Welcome", "Welcome", null, null, 1, true),
                new("Receipt", "Receipt", "After an order is paid", "Shop", 2, true),
            ], letters);
    }

    [Fact]
    public async Task Every_sample_can_be_drawn()
    {
        await using var app = await TestApp.CreateAsync();
        await app.DoAsync<ILetterCatalog>(async catalog =>
        {
            foreach (var letter in catalog.Letters)
                for (var i = 0; i < letter.Samples; i++)
                    Assert.True((await catalog.RenderSampleAsync(letter.Key, i)).IsSuccess);
        });
    }

    [Theory]
    [InlineData("Receipt", 2)]
    [InlineData("Receipt", -1)]
    [InlineData("Nothing", 0)]
    public async Task A_sample_that_does_not_exist_is_not_found(string key, int sample)
    {
        await using var app = await TestApp.CreateAsync();
        var drawn = await app.AskAsync<ILetterCatalog, Result<RenderedLetter>>(c => c.RenderSampleAsync(key, sample));

        Assert.Equal(FailureKind.NotFound, drawn.Failure!.Kind);
    }

    [Fact]
    public async Task A_sample_can_be_sent_to_a_real_address_as_often_as_one_likes()
    {
        await using var app = await TestApp.CreateAsync();
        for (var i = 0; i < 2; i++)
            Assert.True((await app.AskAsync<ILetterCatalog, Result<Guid>>(c => c.SendSampleAsync("SignInCode", 0, "me@example.com"))).IsSuccess);
        await app.RunJobsAsync();

        Assert.Equal(["482913 is your code", "482913 is your code"], app.Mail.Taken.Select(e => e.Subject));
    }

    [Fact]
    public void A_letter_without_a_view_stops_the_app()
    {
        var error = Assert.Throws<InvalidOperationException>(() => new LetterRegistry([new OnlyTypes(typeof(Receipt))]));

        Assert.Contains("exactly one view", error.Message, StringComparison.Ordinal);
        Assert.Contains(nameof(Receipt), error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_letter_in_one_file_is_refused_when_it_expects_what_only_a_view_gets()
    {
        Assert.Contains("draw themselves", Refusal(typeof(ViewOfItself<int>)), StringComparison.Ordinal);
        Assert.Contains("draw themselves", Refusal(typeof(WithService<int>)), StringComparison.Ordinal);

        static string Refusal(Type letter) => Assert.Throws<InvalidOperationException>(() => new LetterRegistry([new OnlyTypes(letter)])).Message;
    }

    [Fact]
    public void A_letter_in_one_file_that_waits_for_its_start_is_refused() =>
        Assert.Contains("OnInitialized", Assert.Throws<InvalidOperationException>(() => new LetterRegistry([new OnlyTypes(typeof(WithStart<int>))])).Message, StringComparison.Ordinal);

    [Fact]
    public void A_letter_without_a_name_stops_the_app()
    {
        var error = Assert.Throws<InvalidOperationException>(() => new LetterRegistry([new OnlyTypes(typeof(Nameless<int>))]));

        Assert.Contains("[Display(Name", error.Message, StringComparison.Ordinal);
        Assert.Contains("Nameless", error.Message, StringComparison.Ordinal);
    }

    // Generic, so that the tests' own app does not take them for its letters.
    private sealed class ViewOfItself<T> : LetterView<ViewOfItself<T>>, ILetter<ViewOfItself<T>>
    {
        public static IReadOnlyList<ViewOfItself<T>> Samples { get; } = [new()];

        public string Subject => "";
    }

    private sealed class WithService<T> : ComponentBase, ILetter<WithService<T>>
    {
        public static IReadOnlyList<WithService<T>> Samples { get; } = [new()];

        public string Subject => "";

        [Inject] public TimeProvider Time { get; set; } = default!;
    }

    private sealed class WithStart<T> : ComponentBase, ILetter<WithStart<T>>
    {
        public static IReadOnlyList<WithStart<T>> Samples { get; } = [new()];

        public string Subject { get; private set; } = "";

        protected override void OnInitialized() => Subject = "Never set";
    }

    private sealed class Nameless<T> : ComponentBase, ILetter<Nameless<T>>
    {
        public static IReadOnlyList<Nameless<T>> Samples { get; } = [new()];

        public string Subject => "";
    }

    // An assembly with only the given types in it.
    private sealed class OnlyTypes(params Type[] types) : System.Reflection.Assembly
    {
        public override Type[] GetTypes() => types;
    }
}
