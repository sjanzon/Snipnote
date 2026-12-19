using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Snipnote.Capture;

namespace Snipnote.Editor;

/// <summary>Pixelation and highlighter. Both change everything that lies underneath them.</summary>
internal static class PixelEffects
{
    private sealed record Result(BitmapSource Image, Int32Rect Region, Annotation[] Below, BitmapSource Bitmap);

    // Nothing is recalculated as long as nothing changes underneath
    private static readonly ConditionalWeakTable<Annotation, Result> Cache = new();

    /// <param name="dc">Target in image pixels.</param>
    /// <param name="state">The editing state.</param>
    /// <param name="index">Position of the effect in the list of elements.</param>
    public static void Draw(DrawingContext dc, EditorState state, int index)
    {
        var effect = (BoxAnnotation)state.Items[index];
        var region = new Int32Rect((int)effect.Box.X, (int)effect.Box.Y, (int)effect.Box.Width, (int)effect.Box.Height)
            .Intersect(state.Area);
        if (region.IsEmpty) return;

        var below = state.Items.Take(index).ToArray();
        if (!Cache.TryGetValue(effect, out var result)
            || !ReferenceEquals(result.Image, state.Image)
            || result.Region != region
            || !result.Below.SequenceEqual(below, ReferenceEqualityComparer.Instance))
        {
            result = new Result(state.Image, region, below, Compute(state, index, effect, region));
            Cache.AddOrUpdate(effect, result);
        }
        dc.DrawImage(result.Bitmap, new Rect(region.X, region.Y, region.Width, region.Height));
    }

    private static BitmapSource Compute(EditorState state, int index, BoxAnnotation effect, Int32Rect region)
    {
        var source = EditorRenderer.RenderRegion(state, index, region);
        var stride = region.Width * 4;
        var pixels = new byte[stride * region.Height];
        source.CopyPixels(pixels, stride, 0);

        if (effect.Kind == BoxKind.Pixelate) Pixelate(pixels, region.Width, region.Height, (int)effect.Style.Size);
        else Highlight(pixels, effect.Style.Color);

        var bitmap = BitmapSource.Create(region.Width, region.Height, 96, 96, PixelFormats.Pbgra32, null, pixels, stride);
        bitmap.Freeze();
        return bitmap;
    }

    /// <summary>Replaces each block with its average color.</summary>
    private static void Pixelate(byte[] pixels, int width, int height, int block)
    {
        Span<long> sum = stackalloc long[4];
        for (var top = 0; top < height; top += block)
        for (var left = 0; left < width; left += block)
        {
            var right = Math.Min(left + block, width);
            var bottom = Math.Min(top + block, height);
            var count = (right - left) * (bottom - top);

            sum.Clear();
            for (var y = top; y < bottom; y++)
            for (var x = left; x < right; x++)
            for (var c = 0; c < 4; c++)
                sum[c] += pixels[(y * width + x) * 4 + c];

            for (var y = top; y < bottom; y++)
            for (var x = left; x < right; x++)
            for (var c = 0; c < 4; c++)
                pixels[(y * width + x) * 4 + c] = (byte)(sum[c] / count);
        }
    }

    /// <summary>Multiplies like a real highlighter: white takes on the color, black text stays black.</summary>
    private static void Highlight(byte[] pixels, Color color)
    {
        // Slightly lightened so that strong colors stay readable as well
        const double strength = 0.7;
        int Lighten(byte value) => (int)(255 - (255 - value) * strength);
        var (b, g, r) = (Lighten(color.B), Lighten(color.G), Lighten(color.R));
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = (byte)(pixels[i] * b / 255);
            pixels[i + 1] = (byte)(pixels[i + 1] * g / 255);
            pixels[i + 2] = (byte)(pixels[i + 2] * r / 255);
        }
    }
}
