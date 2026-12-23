using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// Every loader of the app side by side, moving: for a page of the app's own admin. They are the pictures given to
/// <see cref="LynxfordBlazorExtensions.AddLynxLoaders"/>, or the ring when there are none.
/// </summary>
public sealed partial class LynxLoaderGallery : ComponentBase
{
    [Inject] private LynxLoaders Loaders { get; set; } = default!;

    /// <summary>What stands under a picture, given its address. The name of its file when not given.</summary>
    [Parameter] public RenderFragment<string>? ChildContent { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }
}
