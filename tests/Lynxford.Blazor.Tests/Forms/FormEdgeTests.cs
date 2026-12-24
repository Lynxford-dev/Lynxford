#pragma warning disable VSTHRD003 // The test itself ends the tasks it waits for.
using Bunit;
using Microsoft.AspNetCore.Components.Forms;

namespace Lynxford.Blazor.Tests;

// What the audit of December 2026 found in the forms.
public sealed class FormEdgeTests : ComponentTest
{
    [Fact]
    public async Task An_operation_that_cannot_be_built_is_told_and_ends_nothing()
    {
        var page = Render<EdgeForm>(p => p.Add(x => x.Title, "Plan"));
        page.Render(p => p.Add(x => x.Broken, true));

        await page.Find("form").SubmitAsync();

        Assert.Empty(Notes.Received);
        Assert.Contains("Something went wrong", page.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_field_that_becomes_a_part_of_the_operation_joins_the_form()
    {
        var page = Render<EdgeForm>(p => p.Add(x => x.PageOnly, true));
        page.Render(p => p.Add(x => x.PageOnly, false));

        await page.Find("form").SubmitAsync();

        Assert.Equal("Title is missing", page.Find(".lynx-help").TextContent);
    }

    [Fact]
    public async Task A_field_in_a_dropdown_belongs_to_the_form_around_it()
    {
        var page = Render<EdgeForm>(p => p.Add(x => x.InDropdown, true));
        await page.Find(".lynx-dropdown").ClickAsync(new());

        await page.InvokeAsync(page.Instance.Form.SaveAsync);

        Assert.Equal("Title is missing", page.Find(".lynx-popup .lynx-help").TextContent);
    }

    [Fact]
    public async Task A_file_that_was_missing_is_no_longer_wrong_once_it_is_given()
    {
        var page = Render<EdgeForm>(p => p.Add(x => x.File, true));
        await page.InvokeAsync(page.Instance.Form.SaveAsync);
        Assert.Equal("Title is missing", page.Find(".lynx-help").TextContent);

        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("t", "a.pdf"));

        await page.WaitForAssertionAsync(() => Assert.DoesNotContain("Title is missing", page.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_page_may_save_as_soon_as_it_has_read_the_file()
    {
        var page = Render<EdgeForm>(p => p.Add(x => x.File, true).Add(x => x.SaveAtOnce, true));

        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("t", "a.pdf"));

        await page.WaitForAssertionAsync(() => Assert.Single(Notes.Received));
    }

    [Fact]
    public async Task A_page_that_is_gone_is_not_told_that_it_was_saved()
    {
        var gate = new TaskCompletionSource<Result>();
        Notes.Answer = _ => gate.Task;
        var page = Render<EdgeForm>(p => p.Add(x => x.Title, "Plan"));
        var form = page.Instance;

        var save = page.Find("form").SubmitAsync();
        await DisposeComponentsAsync();
        gate.SetResult(Result.Ok());
        await save;

        Assert.Equal(0, form.Saved);
    }

    [Theory]
    [InlineData("wrong", "Email is wrong")]
    [InlineData("taken", "Email is taken")]
    public async Task A_removed_row_takes_its_error_with_it(string email, string error)
    {
        var page = Render<ContactsForm>(p => p.Add(x => x.Emails, [email, "ann@example.com"]));
        await page.Find("form").SubmitAsync();
        Assert.Contains(error, page.Markup, StringComparison.Ordinal);

        await page.Find(".remove").ClickAsync(new());

        await page.WaitForAssertionAsync(() => Assert.DoesNotContain(error, page.Markup, StringComparison.Ordinal));
        Assert.Equal("ann@example.com", page.Find("input").GetAttribute("value"));
    }

    [Fact]
    public async Task A_row_that_is_still_wrong_keeps_its_error_when_another_is_removed()
    {
        var page = Render<ContactsForm>(p => p.Add(x => x.Emails, ["ann@example.com", "wrong"]));
        await page.Find("form").SubmitAsync();

        await page.Find(".remove").ClickAsync(new());

        await page.WaitForAssertionAsync(() => Assert.Equal("Email is wrong", page.Find(".lynx-help").TextContent));
        Assert.Single(page.FindAll("input"));
    }

    [Fact]
    public void The_form_takes_html_attributes() => Assert.Equal("FORM", Render<EdgeForm>().Find("#edge").TagName);
}
