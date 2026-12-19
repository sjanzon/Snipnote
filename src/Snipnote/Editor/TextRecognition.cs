using System.Runtime.InteropServices.WindowsRuntime;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace Snipnote.Editor;

/// <summary>Text recognition with the means built into Windows, without internet access.</summary>
public static class TextRecognition
{
    /// <summary>Small text (12 px) is only read without errors when enlarged.</summary>
    private const double Upscale = 2;

    /// <summary>Margin around the region. Without it, letters right at the edge are misread.</summary>
    private const int Padding = 32;

    /// <summary>Reads the text in a region of the finished picture, separated by lines.</summary>
    /// <returns>Empty if no text was found. Null if Windows has no language for recognition.</returns>
    public static async Task<string?> ReadAsync(EditorState state, Int32Rect region)
    {
        if (CreateEngine() is not { } engine) return null;

        // Drawn with all elements: what was removed or pixelated cannot be read here either
        var lines = new List<string>();
        foreach (var strip in Split(EditorRenderer.RenderRegion(state, state.Items.Count, region)))
            lines.AddRange(await ReadAsync(engine, Prepare(strip)));
        return string.Join(Environment.NewLine, lines);
    }

    private static async Task<IEnumerable<string>> ReadAsync(OcrEngine engine, BitmapSource image)
    {
        var pixels = new byte[image.PixelWidth * image.PixelHeight * 4];
        image.CopyPixels(pixels, image.PixelWidth * 4, 0);
        using var bitmap = SoftwareBitmap.CreateCopyFromBuffer(pixels.AsBuffer(), BitmapPixelFormat.Bgra8,
            image.PixelWidth, image.PixelHeight, BitmapAlphaMode.Premultiplied);

        var result = await engine.RecognizeAsync(bitmap);
        return result.Lines.Select(l => l.Text);
    }

    /// <summary>Splits tall pictures so that they need not be scaled down. Cuts are made in rows that are as empty as possible.</summary>
    private static IEnumerable<BitmapSource> Split(BitmapSource image)
    {
        const int searchRange = 300;
        var limit = (int)((OcrEngine.MaxImageDimension - 2 * Padding) / Upscale);
        var top = 0;
        while (image.PixelHeight - top > limit)
        {
            var search = new Int32Rect(0, top + limit - searchRange, image.PixelWidth, searchRange);
            var pixels = new int[search.Width * search.Height];
            image.CopyPixels(search, pixels, search.Width * 4, 0);
            var emptiest = Enumerable.Range(0, searchRange).MinBy(y =>
                Enumerable.Range(y * search.Width + 1, search.Width - 1).Count(i => pixels[i] != pixels[i - 1]));
            var bottom = search.Y + emptiest;
            yield return new CroppedBitmap(image, new Int32Rect(0, top, image.PixelWidth, bottom - top));
            top = bottom;
        }
        yield return top == 0 ? image : new CroppedBitmap(image, new Int32Rect(0, top, image.PixelWidth, image.PixelHeight - top));
    }

    private static OcrEngine? CreateEngine() =>
        OcrEngine.TryCreateFromUserProfileLanguages()
        ?? (OcrEngine.AvailableRecognizerLanguages.FirstOrDefault() is Language language
            ? OcrEngine.TryCreateFromLanguage(language)
            : null);

    /// <summary>Enlarges the region and adds a margin in the color of its corner.</summary>
    private static BitmapSource Prepare(BitmapSource source)
    {
        var longest = Math.Max(source.PixelWidth, source.PixelHeight);
        var scale = Math.Min(Upscale, (OcrEngine.MaxImageDimension - 2.0 * Padding) / longest);
        var width = Math.Max(1, (int)(source.PixelWidth * scale));
        var height = Math.Max(1, (int)(source.PixelHeight * scale));

        var corner = new byte[4];
        source.CopyPixels(new Int32Rect(0, 0, 1, 1), corner, 4, 0);
        // Transparent spots count as white, as in JPG
        var background = corner[3] == 255 ? Color.FromRgb(corner[2], corner[1], corner[0]) : Colors.White;

        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var dc = visual.RenderOpen())
        {
            var area = new Rect(Padding, Padding, width, height);
            dc.DrawRectangle(new SolidColorBrush(background), null, new Rect(0, 0, width + 2 * Padding, height + 2 * Padding));
            dc.DrawRectangle(Brushes.White, null, area);
            dc.DrawImage(source, area);
        }
        var target = new RenderTargetBitmap(width + 2 * Padding, height + 2 * Padding, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);
        return target;
    }
}
