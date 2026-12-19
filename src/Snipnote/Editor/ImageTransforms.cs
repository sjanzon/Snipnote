using System.Collections.Immutable;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Snipnote.Editor;

/// <summary>Changes to the whole picture in which the elements move along.</summary>
public static class ImageTransforms
{
    private const double MinScale = 0.01;

    /// <summary>Keeps a mistyped size from exhausting the memory.</summary>
    private const double MaxScaledPixels = 100_000_000;

    public static EditorState Crop(EditorState state, Int32Rect region)
    {
        var offset = new Vector(-region.X, -region.Y);
        var visible = new Rect(region.X, region.Y, region.Width, region.Height);
        return new EditorState(
            CropImage(state.Image, region),
            [.. state.Items.Where(i => i.Bounds.IntersectsWith(visible))
                // Whatever the cut hits must not enlarge the picture again right away
                .Select(i => i.MoveBy(offset) with { IsClipped = i.IsClipped || i.Protrudes(visible) })]);
    }

    /// <summary>The region may extend beyond the screenshot, the picture becomes transparent there.</summary>
    private static BitmapSource CropImage(BitmapSource image, Int32Rect region)
    {
        if (region.X >= 0 && region.Y >= 0 && region.X + region.Width <= image.PixelWidth && region.Y + region.Height <= image.PixelHeight)
            return Copy(new CroppedBitmap(image, region));

        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.NearestNeighbor);
        using (var dc = visual.RenderOpen())
            dc.DrawImage(image, new Rect(-region.X, -region.Y, image.PixelWidth, image.PixelHeight));
        var target = new RenderTargetBitmap(region.Width, region.Height, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);
        return Copy(target);
    }

    /// <param name="state">The editing state.</param>
    /// <param name="quarters">Clockwise steps of 90 degrees, 1 to 3.</param>
    public static EditorState Rotate(EditorState state, int quarters)
    {
        // Adds to a free rotation, which stays adjustable. The result lies between -180 and 180.
        if (state.ActiveRotation is { } rotation)
            return RotateFreely(state, Math.IEEERemainder(rotation.Angle + quarters * 90, 360));

        double width = state.Image.PixelWidth, height = state.Image.PixelHeight;
        Func<Point, Point> map = quarters switch
        {
            1 => p => new Point(height - p.Y, p.X),
            2 => p => new Point(width - p.X, height - p.Y),
            _ => p => new Point(p.Y, width - p.X)
        };
        return new EditorState(
            Copy(new TransformedBitmap(state.Image, new RotateTransform(quarters * 90))),
            [.. state.Items.Select(i => i.Map(map))]);
    }

    /// <summary>Mirrors the picture left to right or top to bottom. Text and numbers stay readable.</summary>
    public static EditorState Flip(EditorState state, bool horizontal)
    {
        // Mirroring a tilted picture is the same as tilting the mirrored one the other way, so it stays adjustable
        if (state.ActiveRotation is { } rotation) return RotateFreely(Flip(rotation.Base, horizontal), -rotation.Angle);

        double width = state.Image.PixelWidth, height = state.Image.PixelHeight;
        Func<Point, Point> map = horizontal
            ? p => new Point(width - p.X, p.Y)
            : p => new Point(p.X, height - p.Y);
        return new EditorState(
            Copy(new TransformedBitmap(state.Image, horizontal ? new ScaleTransform(-1, 1) : new ScaleTransform(1, -1))),
            [.. state.Items.Select(i => i.Map(map))]);
    }

    /// <summary>Rotates by any angle, the corners become transparent. The elements become part of the picture because
    /// rectangles cannot be tilted and would no longer cover what they pixelate or remove.</summary>
    public static EditorState RotateFreely(EditorState state, double angle)
    {
        // Always starts from the upright picture so that repeated changes do not blur it
        var origin = state.ActiveRotation?.Base ?? state;
        if (angle == 0) return origin;
        var flat = state.ActiveRotation?.Flat ?? (origin.Items.IsEmpty ? origin.Image : EditorRenderer.Render(origin, false));

        double width = flat.PixelWidth, height = flat.PixelHeight;
        var radians = angle * Math.PI / 180;
        var (sin, cos) = (Math.Abs(Math.Sin(radians)), Math.Abs(Math.Cos(radians)));
        // The tolerance absorbs rounding errors at right angles
        var newWidth = (int)Math.Ceiling(width * cos + height * sin - 0.001);
        var newHeight = (int)Math.Ceiling(width * sin + height * cos - 0.001);

        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var dc = visual.RenderOpen())
        {
            dc.PushTransform(new TranslateTransform(newWidth / 2.0, newHeight / 2.0));
            dc.PushTransform(new RotateTransform(angle));
            dc.DrawImage(flat, new Rect(-width / 2, -height / 2, width, height));
        }
        var target = new RenderTargetBitmap(newWidth, newHeight, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);
        target.Freeze();
        return new EditorState(target, []) { Rotation = new FreeRotation(origin, flat, angle) };
    }

    /// <summary>Scales the picture and its elements, which stay editable.</summary>
    public static EditorState Scale(EditorState state, double factor)
    {
        // Always starts from the original size so that repeated changes do not blur the picture
        var origin = state.ActiveScaling?.Base ?? state;
        var image = origin.Image;
        factor = Math.Clamp(factor, MinScale, Math.Max(1, Math.Sqrt(MaxScaledPixels / ((double)image.PixelWidth * image.PixelHeight))));
        if (factor == 1) return origin;

        var width = Math.Max(1, (int)Math.Round(image.PixelWidth * factor));
        var height = Math.Max(1, (int)Math.Round(image.PixelHeight * factor));
        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var dc = visual.RenderOpen())
            dc.DrawImage(image, new Rect(0, 0, width, height));
        var target = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);

        var before = new Rect(0, 0, image.PixelWidth, image.PixelHeight);
        var after = new Rect(0, 0, width, height);
        ImmutableList<Annotation> items =
        [
            .. origin.Items.Select(i =>
            {
                var scaled = i.Scale(factor);
                // Rounding must not enlarge the picture by a pixel
                return scaled with { IsClipped = i.IsClipped || (!i.Protrudes(before) && scaled.Protrudes(after)) };
            })
        ];
        // The format tells whether the picture can be transparent
        return new EditorState(Copy(new FormatConvertedBitmap(target, image.Format, null, 0)), items)
        {
            Scaling = new Scaling(origin, factor, items)
        };
    }

    /// <summary>Separate copy of the pixels so that the result does not depend on the source picture.</summary>
    private static BitmapSource Copy(BitmapSource source)
    {
        var copy = new WriteableBitmap(source);
        copy.Freeze();
        return copy;
    }
}
