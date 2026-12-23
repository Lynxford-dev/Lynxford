namespace Lynxford.Blazor;

/// <summary>The app's own pictures for <see cref="LynxLoader"/>.</summary>
internal sealed class LynxLoaders(params string[] images)
{
    public IReadOnlyList<string> Images => images;

    public string? Any() => images.Length == 0 ? null : images[Random.Shared.Next(images.Length)];
}
