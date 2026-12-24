using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// Stands where something is on its way. <see cref="LynxLoad{T}"/> shows it by itself; a page needs it only for a text of its own
/// or for what it loads without an operation. A ring, or one of the app's pictures
/// (<see cref="LynxfordBlazorExtensions.AddLynxLoaders"/>), another one each time.
/// </summary>
public sealed partial class LynxLoader : ComponentBase
{
    private string? image;
    private string? any;

    [Inject] private LynxTexts Texts { get; set; } = default!;

    [Inject] private LynxLoaders Loaders { get; set; } = default!;

    /// <summary>What the user waits for: "Opening the client…". Without it, <see cref="LynxTexts.Loading"/>; <c>Text=""</c> shows the picture alone.</summary>
    [Parameter] public string? Text { get; set; }

    /// <summary>One low line, in a list or a side panel.</summary>
    [Parameter] public bool Line { get; set; }

    /// <summary>This picture and no other.</summary>
    [Parameter] public string? Image { get; set; }

    /// <summary>CSS classes. The size of the picture is <c>--lynx-loader</c>.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    /// <inheritdoc />
    protected override void OnParametersSet() => image = Image ?? (any ??= Loaders.Any());
}
