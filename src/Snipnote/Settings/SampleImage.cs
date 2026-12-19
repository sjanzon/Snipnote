using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Snipnote.Shared;

namespace Snipnote.Settings;

/// <summary>
/// Sample desktop for the magnifier preview: a small window, drawn the way a screen with this scale factor shows it.
/// The target lies on a letter of the heading, so every zoom level shows how large text becomes.
/// </summary>
internal static class SampleImage
{
    /// <param name="width">Width in pixels.</param>
    /// <param name="height">Height in pixels.</param>
    /// <param name="scale">Scale factor of the screen.</param>
    /// <returns>The picture and the pixel the pointer is on, always part of a letter.</returns>
    public static (BitmapSource Image, Int32Point Target) Create(int width, int height, double scale)
    {
        var ink = Brush(0x1E, 0x1F, 0x26);
        var muted = Brush(0xC3, 0xC8, 0xD4);
        var green = Brush(0x1F, 0xA9, 0x71);
        var save = Area(134, 262, 80, 32);
        double headingWidth;

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(0x2B, 0x3A, 0x8C), Color.FromRgb(0x7A, 0xB8, 0xD9), 35),
                null, new Rect(0, 0, width, height));

            // Window with title bar
            Fill(Brush(0x8A, 0x92, 0xA6), Area(27, 27, 432, 302));
            Fill(Brushes.White, Area(28, 28, 430, 300));
            Fill(Brush(0xE9, 0xEC, 0xF3), Area(28, 28, 430, 34));
            Fill(Brush(0x4F, 0x6B, 0xFF), Area(40, 38, 14, 14));
            Text(Strings.SampleTitle, 13, 62, 36);
            var pen = new Pen(ink, Math.Round(scale));
            dc.DrawLine(pen, At(424, 40), At(434, 50));
            dc.DrawLine(pen, At(434, 40), At(424, 50));

            Text(Strings.SampleHeading, 20, 48, 78);
            headingWidth = Format(Strings.SampleHeading, 20, ink).Width;
            var items = Strings.SampleItems.Split('\n');
            for (var i = 0; i < items.Length; i++)
            {
                var y = 122 + i * 30;
                Fill(i == 0 ? green : muted, Area(48, y, 16, 16));
                if (i > 0) Fill(Brushes.White, Area(49, y + 1, 14, 14));
                else dc.DrawGeometry(null, new Pen(Brushes.White, 2 * scale), Lines((51, y + 8), (54.5, y + 11.5), (61, y + 4.5)));
                Text(items[i], 14, 74, y - 2);
            }

            // Picture with sun and hills
            dc.PushClip(new RectangleGeometry(Area(250, 84, 188, 104)));
            Fill(Brush(0xBF, 0xE3, 0xF5), Area(250, 84, 188, 104));
            dc.DrawEllipse(Brush(0xF9, 0xC8, 0x2B), null, At(396, 114), 15 * scale, 15 * scale);
            dc.DrawGeometry(Brush(0x5B, 0x8D, 0xB8), null, Lines((230, 188), (300, 112), (370, 188)));
            dc.DrawGeometry(Brush(0x3E, 0x6E, 0x9C), null, Lines((300, 188), (372, 132), (450, 188)));
            dc.Pop();

            Fill(muted, Area(48, 262, 78, 32));
            Fill(Brushes.White, Area(49, 263, 76, 30));
            ButtonText(Strings.Cancel, ink, Area(48, 262, 78, 32));
            Fill(green, save);
            ButtonText(Strings.Save, Brushes.White, save);

            void Fill(Brush brush, Rect area) => dc.DrawRectangle(brush, null, area);
            void Text(string value, double size, double x, double y) => dc.DrawText(Format(value, size, ink), At(x, y));
            void ButtonText(string value, Brush brush, Rect button)
            {
                var text = Format(value, 13, brush);
                dc.DrawText(text, new Point(Math.Round(button.X + (button.Width - text.Width) / 2),
                    Math.Round(button.Y + (button.Height - text.Height) / 2)));
            }
        }

        var image = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        image.Render(visual);
        image.Freeze();
        return (image, FindLetter(image, At(48, 95), headingWidth));

        // Everything is placed on whole pixels so that edges look as crisp as those of real windows
        Point At(double x, double y) => new(Math.Round(x * scale), Math.Round(y * scale));
        Rect Area(double x, double y, double w, double h) => new(At(x, y), At(x + w, y + h));
        FormattedText Format(string value, double size, Brush brush) => new(value, CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, new Typeface("Segoe UI"), size * scale, brush, 1);
        Geometry Lines(params (double X, double Y)[] points) => new PathGeometry(
            [new PathFigure(At(points[0].X, points[0].Y), [new PolyLineSegment(points[1..].Select(p => At(p.X, p.Y)), true)], false)]);
    }

    /// <summary>The darkest pixel within the letters in the right half of a line, so that the left one stays visible next to the magnifier.</summary>
    private static Int32Point FindLetter(BitmapSource image, Point start, double width)
    {
        var (left, count) = ((int)(start.X + width * 0.6), (int)(width * 0.2));
        var row = new byte[count * 4];
        image.CopyPixels(new Int32Rect(left, (int)start.Y, count, 1), row, row.Length, 0);
        var darkest = Enumerable.Range(0, count).MinBy(i => row[i * 4] + row[i * 4 + 1] + row[i * 4 + 2]);
        return new Int32Point(left + darkest, (int)start.Y);
    }

    private static SolidColorBrush Brush(byte r, byte g, byte b) => new(Color.FromRgb(r, g, b));
}
