using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Snipnote.Editor;

public static class EditorRenderer
{
    /// <summary>Draws the picture and its elements in image pixels.</summary>
    /// <param name="dc">Output target.</param>
    /// <param name="state">The editing state.</param>
    /// <param name="editing">Element whose text is currently in the input field.</param>
    public static void Draw(DrawingContext dc, EditorState state, TextualAnnotation? editing = null) =>
        Draw(dc, state, state.Items.Count, editing);

    /// <summary>Section of the picture with the first elements, as the basis for effects.</summary>
    internal static BitmapSource RenderRegion(EditorState state, int count, Int32Rect region)
    {
        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.NearestNeighbor);
        using (var dc = visual.RenderOpen())
        {
            dc.PushTransform(new TranslateTransform(-region.X, -region.Y));
            Draw(dc, state, count, null);
        }
        var target = new RenderTargetBitmap(region.Width, region.Height, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);
        return target;
    }

    private static void Draw(DrawingContext dc, EditorState state, int count, TextualAnnotation? editing)
    {
        var area = state.Area;
        var full = new Rect(area.X, area.Y, area.Width, area.Height);
        var hasTransparency = state.HasTransparency;
        var items = state.Items;

        // clips[i] leaves out everything that was removed above layer i. Layer 0 is the picture.
        var clips = new Geometry[count + 1];
        Geometry clip = new RectangleGeometry(full);
        for (var i = count; i >= 0; i--)
        {
            clips[i] = clip;
            if (i > 0 && items[i - 1].EraseArea is { } erased)
                clip = new CombinedGeometry(GeometryCombineMode.Exclude, clip, erased);
            // Effects replace the content. Otherwise it would shine through half-transparent blocks at the edge.
            else if (hasTransparency && i > 0 && items[i - 1] is BoxAnnotation { IsEffect: true } effect)
                clip = new CombinedGeometry(GeometryCombineMode.Exclude, clip, new RectangleGeometry(effect.Box));
        }

        dc.PushClip(clips[0]);
        dc.DrawImage(state.Image, new Rect(0, 0, state.Image.PixelWidth, state.Image.PixelHeight));
        dc.Pop();
        for (var i = 0; i < count; i++)
        {
            dc.PushClip(clips[i + 1]);
            if (items[i] is BoxAnnotation { IsEffect: true }) PixelEffects.Draw(dc, state, i);
            else if (editing is not null && ReferenceEquals(items[i], editing)) editing.DrawBody(dc);
            else items[i].Draw(dc);
            dc.Pop();
        }
    }

    /// <summary>Finished picture for export and clipboard.</summary>
    /// <param name="state">The editing state.</param>
    /// <param name="opaque">Fills removed areas with white instead of transparency.</param>
    public static BitmapSource Render(EditorState state, bool opaque)
    {
        var area = state.Area;
        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.NearestNeighbor);
        using (var dc = visual.RenderOpen())
        {
            if (opaque) dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, area.Width, area.Height));
            dc.PushTransform(new TranslateTransform(-area.X, -area.Y));
            Draw(dc, state);
        }

        var target = new RenderTargetBitmap(area.Width, area.Height, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);
        BitmapSource result = opaque ? new FormatConvertedBitmap(target, PixelFormats.Bgr24, null, 0) : target;
        result.Freeze();
        return result;
    }
}
