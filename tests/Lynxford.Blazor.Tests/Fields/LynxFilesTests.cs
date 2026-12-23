using Bunit;
using Microsoft.AspNetCore.Components.Forms;

namespace Lynxford.Blazor.Tests;

public sealed class LynxFilesTests : BunitContext
{
    private readonly List<string> taken = [];

    public LynxFilesTests()
    {
        Services.AddLynxfordBlazor();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Theory]
    [InlineData("contract.PDF", "application/pdf", null)]
    [InlineData("photo.webp", "image/webp", null)]
    [InlineData("run.exe", "application/octet-stream", "run.exe: files of this kind are not taken.")]
    public void It_takes_only_the_kinds_named(string name, string type, string? error)
    {
        var field = Files();

        field.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("text", name, contentType: type));

        Assert.Equal(error is null ? [name] : [], taken);
        Assert.Equal(error, field.FindAll(".lynx-help").SingleOrDefault()?.TextContent);
    }

    [Fact]
    public void It_refuses_a_file_that_is_too_big()
    {
        var field = Files();

        field.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromBinary(new byte[1024 * 1024 + 1], "big.pdf"));

        Assert.Empty(taken);
        Assert.Equal("big.pdf is larger than 1 MB.", field.Find(".lynx-help").TextContent);
    }

    [Fact]
    public async Task A_file_that_was_not_taken_stops_the_form_once()
    {
        var field = Files();
        field.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("text", "run.exe"));

        await field.InvokeAsync(field.Instance.FinishAsync);
        Assert.NotNull(field.Instance.Unreadable);

        await field.InvokeAsync(field.Instance.FinishAsync);
        Assert.Null(field.Instance.Unreadable);
    }

    private IRenderedComponent<LynxFiles> Files() => Render<LynxFiles>(p => p
        .Add(x => x.Accept, ".pdf, image/*")
        .Add(x => x.MaxMegabytes, 1)
        .Add(x => x.OnFiles, files => taken.AddRange(files.Select(f => f.Name))));
}
