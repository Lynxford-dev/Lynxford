using Bunit;
using FluentValidation;
using Lynxford.Operations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Blazor.Tests;

public sealed class LynxFormTests : BunitContext
{
    private const string Module = "./_content/Lynxford.Blazor/Forms/LynxForm.razor.js";
    private readonly NoteServer server = new();
    private readonly RenameServer rename = new();
    private readonly BunitJSModuleInterop js;

    public LynxFormTests()
    {
        Services.AddMediator((Mediator.MediatorOptions o) =>
        {
            o.ServiceLifetime = ServiceLifetime.Scoped;
            o.PipelineBehaviors = [typeof(ValidationBehavior<,>)];
        });
        Services.AddOperationScopes();
        Services.AddOperationValidators(typeof(SaveNote).Assembly);
        Services.AddLynxfordBlazor(t => t.CheckFields = "Please check:");
        Services.AddSingleton(server);
        Services.AddSingleton(rename);
        js = JSInterop.SetupModule(Module);
        js.SetupVoid("show", _ => true).SetVoidResult();
        FirstFieldIs(null);
    }

    [Fact]
    public async Task A_valid_form_is_sent_and_says_it_saved()
    {
        var page = Render<NoteForm>();
        await FillAsync(page);

        await SubmitAsync(page);

        Assert.Equal("Plan", Assert.Single(server.Received).Input.Title);
        Assert.Equal(1, page.Instance.Saved);
    }

    [Fact]
    public async Task A_field_two_closed_parts_deep_is_brought_to_sight()
    {
        var page = Render<NestedSectionsForm>();
        FirstFieldIs(page.FindComponent<LynxTextField>().Instance.Id);

        await page.Find("form").SubmitAsync();

        await page.WaitForAssertionAsync(() => Assert.True(page.Instance is { Outer: true, Inner: true }));
        js.VerifyInvoke("show");
    }

    [Fact]
    public async Task An_error_appears_under_its_own_field_and_nothing_is_sent()
    {
        var page = Render<NoteForm>();

        await SubmitAsync(page);

        Assert.Equal("Title is missing", ErrorUnder(page, "Title"));
        Assert.Equal("", ErrorUnder(page, "Text"));
        Assert.Equal("true", Input(page, "Title").GetAttribute("aria-invalid"));
        Assert.Empty(server.Received);
        Assert.Equal(0, page.Instance.Saved);
    }

    [Fact]
    public async Task Leaving_a_field_checks_only_that_field_and_reads_no_data()
    {
        var page = Render<NoteForm>();

        await Input(page, "Text").ChangeAsync(new ChangeEventArgs { Value = "far too long" });

        Assert.Equal("Text is too long", ErrorUnder(page, "Text"));
        Assert.Equal("", ErrorUnder(page, "Title"));
        Assert.Equal("", page.Find(".lynx-form-errors").TextContent.Trim());
        Assert.Equal(0, server.DataRuleRuns);
    }

    [Fact]
    public async Task The_fields_to_correct_are_listed_by_name_until_corrected()
    {
        var page = Render<NoteForm>();
        page.Instance.Readers.Clear();
        await SubmitAsync(page);
        // The fields of a section come last: they join the form after those around it.
        Assert.Equal(["Title", "Readers", "Email"], Listed(page));
        Assert.Contains("Please check:", page.Find(".lynx-form-errors").TextContent, StringComparison.Ordinal);

        await Input(page, "Title").ChangeAsync(new ChangeEventArgs { Value = "Plan" });

        Assert.Equal(["Readers", "Email"], Listed(page));
    }

    [Fact]
    public async Task An_app_component_shows_its_error_through_LynxFieldError()
    {
        var page = Render<NoteForm>();
        page.Instance.Readers.Clear();

        await SubmitAsync(page);

        Assert.Equal("Pick a reader", page.Find(".lynx-field-error").TextContent);
    }

    [Fact]
    public async Task An_error_no_field_owns_is_shown_by_the_form()
    {
        var page = Render<NoteForm>();
        page.Instance.Version = 0;
        await FillAsync(page);

        await SubmitAsync(page);

        Assert.Contains("Version is wrong", page.Find(".lynx-form-errors").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_field_the_server_refused_shows_it_until_changed()
    {
        server.Answer = _ => Task.FromResult<Result>(Failure.Validation("Title is taken", "Input.Title"));
        var page = Render<NoteForm>();
        await FillAsync(page);
        await SubmitAsync(page);
        Assert.Equal("Title is taken", ErrorUnder(page, "Title"));

        await Input(page, "Text").ChangeAsync(new ChangeEventArgs { Value = "ok" });
        Assert.Equal("Title is taken", ErrorUnder(page, "Title"));

        await Input(page, "Title").ChangeAsync(new ChangeEventArgs { Value = "Other" });
        Assert.Equal("", ErrorUnder(page, "Title"));
    }

    [Fact]
    public async Task A_failure_without_fields_is_shown_by_the_form()
    {
        server.Answer = _ => Task.FromResult<Result>(Failure.Business("The month is closed"));
        var page = Render<NoteForm>();
        await FillAsync(page);

        await SubmitAsync(page);

        Assert.Contains("The month is closed", page.Find(".lynx-form-errors").TextContent, StringComparison.Ordinal);
        Assert.Equal(0, page.Instance.Saved);
    }

    [Fact]
    public async Task The_button_is_never_disabled_and_a_second_click_while_saving_sends_nothing()
    {
        using var answered = new SemaphoreSlim(0);
        server.Answer = async _ =>
        {
            await answered.WaitAsync();
            return Result.Ok();
        };
        var page = Render<NoteForm>();
        Assert.False(page.Find("button[type=submit]").HasAttribute("disabled"));
        await FillAsync(page);

        var first = SubmitAsync(page);
        await page.WaitForAssertionAsync(() => Assert.Equal("true", page.Find("button[type=submit]").GetAttribute("aria-busy")));
        await SubmitAsync(page);
        answered.Release();
        await first;

        Assert.Single(server.Received);
        Assert.Equal(1, page.Instance.Saved);
        Assert.False(page.Find("button[type=submit]").HasAttribute("aria-busy"));
    }

    [Fact]
    public async Task An_exception_is_told_in_plain_words_and_the_form_is_ready_for_another_try()
    {
        server.Answer = _ => throw new InvalidOperationException("The database is away");
        var page = Render<NoteForm>();
        await FillAsync(page);

        Assert.Null(await page.InvokeAsync(page.Instance.Form.SaveAsync));
        Assert.Equal("Something went wrong. Try again.", page.Find(".lynx-form-errors p").TextContent);
        server.Answer = _ => Task.FromResult(Result.Ok());

        Assert.NotNull(await page.InvokeAsync(page.Instance.Form.SaveAsync));
    }

    [Fact]
    public async Task A_click_while_the_page_is_still_working_in_OnSaved_sends_nothing()
    {
        var page = Render<SlowSavedForm>();

        var first = SubmitAsync(page);
        await page.WaitForAssertionAsync(() => Assert.Single(server.Received));
        Assert.Equal("true", page.Find("button[type=submit]").GetAttribute("aria-busy"));
        var second = SubmitAsync(page);
        page.Instance.Reloaded.SetResult();
        await Task.WhenAll(first, second);

        Assert.Single(server.Received);
        Assert.False(page.Find("button[type=submit]").HasAttribute("aria-busy"));
    }

    [Fact]
    public async Task When_the_page_breaks_after_a_save_the_user_reads_that_it_is_saved()
    {
        var page = Render<SlowSavedForm>();
        page.Instance.Reloaded.SetException(new InvalidOperationException("Server=secret"));

        await SubmitAsync(page);

        Assert.Equal(new LynxTexts().SavedButBroken, Assert.Single(Services.GetRequiredService<LynxToasts>().Shown).Text);
        Assert.False(page.Find("button[type=submit]").HasAttribute("aria-busy"));
    }

    [Fact]
    public async Task A_file_still_being_read_is_waited_for()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var page = Render<FileForm>();
        var reading = page.InvokeAsync(() => page.FindComponent<InputFile>().Instance.OnChange.InvokeAsync(new([new Scan()])));

        var save = page.Find("form").SubmitAsync();
        page.Instance.Arrived.SetResult();
        await Task.WhenAll(reading, save);

        Assert.Equal("scan.pdf", Assert.Single(server.Received).Input.Title);
    }

    [Fact]
    public async Task A_validator_that_breaks_is_told_in_plain_words_and_nothing_is_sent()
    {
        var broken = new InlineValidator<SaveNote>();
        broken.RuleFor(x => x.Input.Title).Must(_ => throw new InvalidOperationException("Server=secret"));
        Services.AddSingleton<IValidator<SaveNote>>(broken);
        var page = Render<SlowSavedForm>();

        await SubmitAsync(page);

        Assert.Equal("Something went wrong. Try again.", page.Find(".lynx-form-errors p").TextContent);
        Assert.Empty(server.Received);
    }

    [Fact]
    public async Task SaveAsync_saves_without_closing_the_page()
    {
        var page = Render<NoteForm>();
        await FillAsync(page);

        Assert.NotNull(await page.InvokeAsync(page.Instance.Form.SaveAsync));

        Assert.Single(server.Received);
        Assert.Equal(0, page.Instance.Saved);
    }

    [Fact]
    public async Task A_conflict_reloads_the_record_keeps_the_typed_text_and_asks_whose_version_stays()
    {
        var (page, host, save) = await ConflictedAsync();

        Assert.Equal("Plan", Input(page, "Title").GetAttribute("value"));
        Assert.Contains("Someone else has changed this record", host.Find("[role=dialog]").TextContent, StringComparison.Ordinal);
        Assert.False(save.IsCompleted);
        Assert.Single(server.Received);
    }

    [Fact]
    public async Task Saving_ones_own_version_saves_it_at_once_over_the_reloaded_one()
    {
        var (page, host, save) = await ConflictedAsync();

        await AnswerAsync(host, "Save mine");
        await save;

        Assert.Equal(("Plan", 2), (server.Received[^1].Input.Title, server.Received[^1].Version));
        Assert.Equal(1, page.Instance.Saved);
    }

    [Fact]
    public async Task Taking_the_other_version_fills_the_fields_from_it()
    {
        var (page, host, save) = await ConflictedAsync();

        await AnswerAsync(host, "Take their version");
        await save;

        Assert.Equal("Theirs", Input(page, "Title").GetAttribute("value"));
        Assert.Equal("", page.Find(".lynx-form-errors").TextContent.Trim());
        Assert.Single(server.Received);
    }

    [Fact]
    public async Task Going_back_from_a_conflict_saves_nothing_and_the_next_save_asks_again()
    {
        var (page, host, save) = await ConflictedAsync();
        await AnswerAsync(host, "Back to the form");
        await save;
        Assert.Contains("Not saved", page.Find(".lynx-form-errors").TextContent, StringComparison.Ordinal);

        save = SubmitAsync(page);
        Assert.Single(server.Received);
        await AnswerAsync(host, "Save mine");
        await save;

        Assert.Equal(2, server.Received.Count);
        Assert.Equal(1, page.Instance.Saved);
    }

    [Fact]
    public async Task Without_Reload_a_conflict_is_an_ordinary_failure()
    {
        server.Answer = _ => Task.FromResult<Result>(Failure.Conflict("Changed meanwhile", FailureCodes.Concurrency));
        var page = Render<NoteForm>();
        await FillAsync(page);

        await SubmitAsync(page);

        Assert.Contains("Changed meanwhile", page.Find(".lynx-form-errors").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_failed_save_goes_to_the_first_wrong_field()
    {
        var page = Render<NoteForm>();
        FirstFieldIs(Input(page, "Title").Id);

        await SubmitAsync(page);

        await page.WaitForAssertionAsync(() => Assert.Equal(Input(page, "Title").Id, ShownField()));
    }

    [Fact]
    public async Task Leaving_a_field_never_moves_the_page()
    {
        var page = Render<NoteForm>();

        await Input(page, "Text").ChangeAsync(new ChangeEventArgs { Value = "far too long" });

        Assert.Empty(js.Invocations);
    }

    [Fact]
    public async Task A_wrong_field_in_a_closed_section_opens_it_first()
    {
        var page = Render<NoteForm>();
        FirstFieldIs(Input(page, "Email").Id);
        Assert.True(Section(page).HasAttribute("hidden"));

        await SubmitAsync(page);

        await page.WaitForAssertionAsync(() => Assert.Equal(Input(page, "Email").Id, ShownField()));
        Assert.False(Section(page).HasAttribute("hidden"));
    }

    [Fact]
    public async Task A_section_that_does_not_open_is_asked_once()
    {
        var page = Render<NoteForm>(p => p.Add(x => x.CanReveal, false));
        FirstFieldIs(Input(page, "Email").Id);

        await SubmitAsync(page);

        await page.WaitForAssertionAsync(() => Assert.Single(js.Invocations["show"]));
    }

    [Fact]
    public async Task A_click_on_a_listed_name_goes_to_that_field()
    {
        var page = Render<NoteForm>();
        await SubmitAsync(page);

        await ChooseAsync(page, "Email");

        await page.WaitForAssertionAsync(() => Assert.Equal(Input(page, "Email").Id, ShownField()));
    }

    [Fact]
    public async Task A_field_bound_to_the_operation_itself_shows_its_error()
    {
        var page = Render<RenameNoteForm>();

        await page.Find("form").SubmitAsync();

        Assert.Equal("true", page.Find("input").GetAttribute("aria-invalid"));
        Assert.Contains("Title is missing", page.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Typing_while_a_copy_of_the_operation_is_saved_does_not_change_what_is_saved()
    {
        var page = Render<RenameNoteForm>();
        await page.Find("input").ChangeAsync(new ChangeEventArgs { Value = "Checked" });

        var save = page.Find("form").SubmitAsync();
        await page.Find("input").ChangeAsync(new ChangeEventArgs { Value = "Typed later" });
        rename.Release.Release();
        await save;

        Assert.Equal("Checked", rename.Saved);
    }

    [Fact]
    public async Task SaveAsync_gives_the_operations_own_result_or_null_when_nothing_was_saved()
    {
        rename.Release.Release();
        var page = Render<RenameNoteForm>();
        Assert.Null(await page.InvokeAsync(page.Instance.Form.SaveAsync));

        await page.Find("input").ChangeAsync(new ChangeEventArgs { Value = "Plan" });

        Assert.Equal(7, Assert.IsType<Result<int>>(await page.InvokeAsync(page.Instance.Form.SaveAsync)).Value);
    }

    [Fact]
    public async Task An_error_with_the_same_last_name_but_another_path_is_not_shown_under_the_field()
    {
        server.Answer = _ => Task.FromResult<Result>(Failure.Validation("Client has no title", "Client.Title"));
        var page = Render<NoteForm>();
        await FillAsync(page);

        await SubmitAsync(page);

        Assert.Equal("", ErrorUnder(page, "Title"));
        Assert.Contains("Client has no title", page.Find(".lynx-form-errors").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void A_field_that_cannot_tell_its_property_says_so_when_shown()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            Render<LynxForm>(p => p.Add(f => f.Operation, () => new RenameNote()).AddChildContent<LynxFieldError>(e => e.Add(x => x.Label, "Readers"))));

        Assert.Contains("LynxFieldError \"Readers\" does not know which property", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_label_belongs_to_its_input_and_attributes_reach_it()
    {
        var page = Render<NoteForm>();

        Assert.Equal("50", Input(page, "Title").GetAttribute("maxlength"));
        Assert.Equal("TEXTAREA", Input(page, "Text").TagName);
    }

    private async Task<(IRenderedComponent<NoteForm> Page, IRenderedComponent<LynxHost> Host, Task Save)> ConflictedAsync()
    {
        JSInterop.SetupModule("./_content/Lynxford.Blazor/lynx-overlays.js").Mode = JSRuntimeMode.Loose;
        var host = Render<LynxHost>();
        IRenderedComponent<NoteForm> page = default!;
        page = Render<NoteForm>(p => p.Add(x => x.Reload, () =>
        {
            page.Instance.Version = 2;
            page.Instance.RecordTitle = "Theirs";
            return Task.CompletedTask;
        }));
        server.Answer = note => Task.FromResult(note.Version == 2
            ? Result.Ok()
            : Result.Fail(Failure.Conflict("Changed meanwhile", FailureCodes.Concurrency)));
        await FillAsync(page);
        return (page, host, SubmitAsync(page));
    }

    private static Task AnswerAsync(IRenderedComponent<LynxHost> host, string text) =>
        host.FindAll("[role=dialog] button").Single(b => b.TextContent.StartsWith(text, StringComparison.Ordinal)).ClickAsync(new());

    private static async Task FillAsync(IRenderedComponent<NoteForm> page)
    {
        await Input(page, "Title").ChangeAsync(new ChangeEventArgs { Value = "Plan" });
        await Input(page, "Email").ChangeAsync(new ChangeEventArgs { Value = "ann@example.com" });
    }

    private static Task SubmitAsync<TPage>(IRenderedComponent<TPage> page) where TPage : IComponent => page.Find("form").SubmitAsync();

    private static Task ChooseAsync(IRenderedComponent<NoteForm> page, string text) =>
        page.FindAll(".lynx-form-errors button").Single(b => b.TextContent == text).ClickAsync(new());

    private static List<string> Listed(IRenderedComponent<NoteForm> page) =>
        page.FindAll(".lynx-form-errors button").Select(b => b.TextContent).ToList();

    private static AngleSharp.Dom.IElement Input(IRenderedComponent<NoteForm> page, string label) =>
        page.Find($"#{page.FindAll("label").Single(l => l.TextContent == label).GetAttribute("for")}");

    private static string ErrorUnder(IRenderedComponent<NoteForm> page, string label) =>
        page.Find($"#{Input(page, label).GetAttribute("aria-describedby")}").TextContent;

    private static AngleSharp.Dom.IElement Section(IRenderedComponent<NoteForm> page) =>
        Input(page, "Email").ParentElement!.ParentElement!;

    private void FirstFieldIs(string? id) => js.Setup<string?>("first", _ => true).SetResult(id);

    private string? ShownField() => (string?)Assert.Single(js.Invocations["show"]).Arguments[0];

    private sealed class Scan : IBrowserFile
    {
        public string Name => "scan.pdf";
        public DateTimeOffset LastModified => default;
        public long Size => 4;
        public string ContentType => "application/pdf";
        public Stream OpenReadStream(long maxAllowedSize, CancellationToken cancellationToken) => new MemoryStream([1, 2, 3, 4]);
    }
}
