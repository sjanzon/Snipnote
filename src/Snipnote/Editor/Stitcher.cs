using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Snipnote.Editor;

public enum StitchOutcome
{
    /// <summary>Overlap found, only the new part was appended.</summary>
    Joined,

    /// <summary>Like Joined, but several positions matched equally well.</summary>
    Uncertain,

    /// <summary>No overlap found, the whole capture sits below.</summary>
    Appended,

    /// <summary>Both captures show the same thing.</summary>
    Unchanged,

    /// <summary>The picture would become too tall.</summary>
    TooLarge,

    /// <summary>After cropping or rotating, the picture no longer matches the capture.</summary>
    NotPossible
}

/// <summary>
/// Joins captures of the same screen region between which the user scrolled down.
/// The comparison uses the previous capture, not the picture: only then can fixed headers and footers be detected.
/// </summary>
public static class Stitcher
{
    /// <summary>Every step in the history holds its own picture, so the height is limited.</summary>
    public const int MaxHeight = 20000;

    private const int Bins = 48;
    private const float ChangeThreshold = 3, MatchThreshold = 4;
    private const int MinEvidence = 30;
    private const double MinScore = 0.7;

    public static (EditorState State, StitchOutcome Outcome) Append(EditorState state, BitmapSource capture)
    {
        if (state.LastCapture is not { } last || last.PixelWidth != capture.PixelWidth || last.PixelHeight != capture.PixelHeight
            || state.Image.PixelWidth != capture.PixelWidth || state.Image.PixelHeight < capture.PixelHeight)
            return (state, StitchOutcome.NotPossible);

        var (width, height) = (capture.PixelWidth, capture.PixelHeight);
        var old = Pixels(last);
        var fresh = Pixels(capture);
        var (header, footer, differing) = FixedRows(old, fresh, width, height);
        if (differing < Math.Max(3, height / 50)) return (state, StitchOutcome.Unchanged);

        var (shift, unique) = FindShift(old, fresh, width, height, header, footer);
        var outcome = shift == 0 ? StitchOutcome.Appended : unique ? StitchOutcome.Joined : StitchOutcome.Uncertain;
        var added = shift == 0 ? height : shift;
        if (state.Image.PixelHeight + added > MaxHeight) return (state, StitchOutcome.TooLarge);

        // Seam in the middle of the overlap: floating buttons at the bottom and headers at the top are most likely to vanish this way
        var seam = shift == 0 ? height : (header + shift + height - footer) / 2;
        var keep = state.Image.PixelHeight - height + seam;
        var from = seam - added;
        if (shift == 0) from = 0;

        var joined = new int[width * (state.Image.PixelHeight + added)];
        state.Image.CopyPixels(new Int32Rect(0, 0, width, keep), joined, width * 4, 0);
        Array.Copy(fresh, from * width, joined, keep * width, (height - from) * width);
        var image = BitmapSource.Create(width, state.Image.PixelHeight + added, 96, 96, PixelFormats.Bgr32, null, joined, width * 4);
        image.Freeze();
        return (state with { Image = image, LastCapture = capture }, outcome);
    }

    private static int[] Pixels(BitmapSource image)
    {
        if (image.Format != PixelFormats.Bgr32) image = new FormatConvertedBitmap(image, PixelFormats.Bgr32, null, 0);
        var pixels = new int[image.PixelWidth * image.PixelHeight];
        image.CopyPixels(pixels, image.PixelWidth * 4, 0);
        for (var i = 0; i < pixels.Length; i++) pixels[i] &= 0xFFFFFF;
        return pixels;
    }

    /// <summary>Rows that stayed the same at the top and bottom. These can also be empty margins, which does no harm.</summary>
    private static (int Header, int Footer, int Differing) FixedRows(int[] old, int[] fresh, int width, int height)
    {
        // A scroll bar or a blinking cursor does not count as a change
        var tolerance = Math.Max(24, width / 50);
        var same = new bool[height];
        for (var y = 0; y < height; y++)
        {
            var count = 0;
            for (var i = y * width; i < (y + 1) * width; i++)
                if (old[i] != fresh[i]) count++;
            same[y] = count <= tolerance;
        }

        var differing = same.Count(s => !s);
        if (differing == 0) return (height, 0, 0);
        return (Array.IndexOf(same, false), height - 1 - Array.LastIndexOf(same, false), differing);
    }

    /// <summary>Finds by how many rows the content has moved up. 0 means: no overlap.</summary>
    private static (int Shift, bool Unique) FindShift(int[] old, int[] fresh, int width, int height, int header, int footer)
    {
        // Columns without any change, such as a fixed sidebar, say nothing about the offset
        var columns = Enumerable.Range(0, width).Where(x =>
        {
            for (var y = header; y < height - footer; y++)
                if (old[y * width + x] != fresh[y * width + x]) return true;
            return false;
        }).ToArray();
        var bins = Math.Min(Bins, columns.Length);
        var a = Brightness(old, width, height, columns, bins);
        var b = Brightness(fresh, width, height, columns, bins);
        var changesA = Changes(a, bins);
        var changesB = Changes(b, bins);

        var candidates = new List<(int Shift, double Score)>();
        for (var shift = 1; shift < height - footer - header; shift++)
        {
            int total = 0, matches = 0;
            for (var y = header + shift; y < height - footer; y++)
            {
                int i = y * bins, j = (y - shift) * bins;
                for (var bin = 0; bin < bins; bin++, i++, j++)
                {
                    // Uniform areas match everywhere and prove nothing
                    if (!changesA[i] && !changesB[j]) continue;
                    total++;
                    if (Math.Abs(a[i] - b[j]) <= MatchThreshold) matches++;
                }
            }
            if (total >= MinEvidence && matches >= total * MinScore) candidates.Add((shift, (double)matches / total));
        }
        if (candidates.Count == 0) return (0, false);

        // Compare the best positions pixel by pixel
        var verified = candidates.OrderByDescending(c => c.Score).ThenBy(c => c.Shift).Take(12)
            .Select(c => Compare(old, fresh, width, height, header, footer, columns, c.Shift))
            .OrderByDescending(c => c.Score).ToArray();
        // In a tie, the largest overlap wins
        var equal = verified.Where(c => c.Score >= verified[0].Score - 0.01).OrderBy(c => c.Shift).ToArray();
        // A narrow overlap easily matches by chance and does not cast doubt on a wide one
        return (equal[0].Shift, !equal.Skip(1).Any(c => c.Evidence >= equal[0].Evidence / 4));
    }

    /// <summary>Average brightness per row and group of columns.</summary>
    private static float[] Brightness(int[] pixels, int width, int height, int[] columns, int bins)
    {
        var result = new float[height * bins];
        for (var y = 0; y < height; y++)
            for (var bin = 0; bin < bins; bin++)
            {
                int start = bin * columns.Length / bins, end = (bin + 1) * columns.Length / bins;
                var sum = 0;
                for (var c = start; c < end; c++)
                {
                    var p = pixels[y * width + columns[c]];
                    sum += (p & 0xFF) + ((p >> 8) & 0xFF) + ((p >> 16) & 0xFF);
                }
                result[y * bins + bin] = sum / (3f * (end - start));
            }
        return result;
    }

    private static bool[] Changes(float[] values, int bins)
    {
        var result = new bool[values.Length];
        for (var i = bins; i < values.Length; i++) result[i] = Math.Abs(values[i] - values[i - bins]) >= ChangeThreshold;
        return result;
    }

    /// <summary>Share of equal pixels among all positions where the picture changes from one row to the next.</summary>
    private static (int Shift, double Score, int Evidence) Compare(int[] old, int[] fresh, int width, int height, int header, int footer, int[] columns, int shift)
    {
        int total = 0, matches = 0;
        for (var y = Math.Max(1, header + shift); y < height - footer; y++)
            foreach (var x in columns)
            {
                var i = y * width + x;
                if (old[i] == old[i - width]) continue;
                total++;
                if (old[i] == fresh[i - shift * width]) matches++;
            }
        return (shift, total == 0 ? 0 : (double)matches / total, total);
    }
}
