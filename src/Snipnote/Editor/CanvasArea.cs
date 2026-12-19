using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;

namespace Snipnote.Editor;

/// <summary>Picture area made up of the screenshot and everything that extends beyond its edge.</summary>
internal static class CanvasArea
{
    /// <summary>Limit per side so that far-away elements do not make the picture exhaust the memory.</summary>
    private const int MaxGrowth = 3000;

    private static readonly ConditionalWeakTable<Annotation, object> Extents = new();

    /// <summary>Integer area in image pixels. It can start at negative values on the left and at the top.</summary>
    public static Int32Rect Of(EditorState state)
    {
        var image = new Rect(0, 0, state.Image.PixelWidth, state.Image.PixelHeight);
        var area = image;
        foreach (var item in state.Items)
            if (item is { CanGrowImage: true, IsClipped: false } && item.Protrudes(image))
                area.Union(ExtentOf(item));

        var limit = image;
        limit.Inflate(MaxGrowth, MaxGrowth);
        area.Intersect(limit);
        var (left, top) = ((int)Math.Floor(area.Left), (int)Math.Floor(area.Top));
        return new Int32Rect(left, top, (int)Math.Ceiling(area.Right) - left, (int)Math.Ceiling(area.Bottom) - top);
    }

    /// <summary>Area actually drawn, including line width, arrowhead and tail.</summary>
    private static Rect ExtentOf(Annotation item) => (Rect)Extents.GetValue(item, static i =>
    {
        var drawing = new DrawingGroup();
        using (var dc = drawing.Open()) i.Draw(dc);
        return Rect.Union(i.Bounds, drawing.Bounds);
    });
}
