using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Lynxford.Email;

// Draws a letter's view and hands every block in it the colours, the part being drawn and the place for pictures.
// Written in C#: the Razor compiler would make it public.
internal sealed class LetterRoot : ComponentBase
{
    [Parameter] public ILetter Letter { get; set; } = default!;

    [Parameter] public Type View { get; set; } = default!;

    [Parameter] public LetterTheme Theme { get; set; } = default!;

    [Parameter] public LetterFormat Format { get; set; }

    [Parameter] public LetterPictures Pictures { get; set; } = default!;

    protected override void BuildRenderTree(RenderTreeBuilder builder) =>
        Cascade(Theme, Cascade(Format, Cascade(Pictures, view =>
        {
            // A letter in one file: its own markup with its own data. It is not made a component of the page, because a component
            // is drawn once in its life, and a letter is drawn for HTML, for text, and a sample again for everybody who looks.
            if (Letter is ComponentBase itself)
            {
                Draw(itself, view);
                return;
            }
            view.OpenComponent(0, View);
            view.AddComponentParameter(1, nameof(Letter), Letter);
            view.CloseComponent();
        })))(builder);

    // Not promised by Microsoft: see "reflection" in docs/backlog.md.
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = nameof(BuildRenderTree))]
    private static extern void Draw(ComponentBase letter, RenderTreeBuilder builder);

    private static RenderFragment Cascade<T>(T value, RenderFragment content) => builder =>
    {
        builder.OpenComponent<CascadingValue<T>>(0);
        builder.AddComponentParameter(1, nameof(CascadingValue<>.Value), value);
        builder.AddComponentParameter(2, nameof(CascadingValue<>.IsFixed), true);
        builder.AddComponentParameter(3, nameof(CascadingValue<>.ChildContent), content);
        builder.CloseComponent();
    };
}
