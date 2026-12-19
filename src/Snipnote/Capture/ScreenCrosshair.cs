using System.Windows;
using System.Windows.Media;

namespace Snipnote.Capture;

/// <summary>Lines across the whole screen that show what the pointer is level with. All measurements are physical pixels.</summary>
internal static class ScreenCrosshair
{
    // A dark edge on both sides keeps pale accent colors visible on white windows
    private static readonly Brush EdgeBrush = new SolidColorBrush(Color.FromArgb(0x60, 0, 0, 0));

    static ScreenCrosshair() => EdgeBrush.Freeze();

    /// <param name="dc">Target whose unit is one physical pixel.</param>
    /// <param name="area">The screen.</param>
    /// <param name="x">Pixel column of the pointer.</param>
    /// <param name="y">Pixel row of the pointer.</param>
    /// <param name="accent">Color of the lines.</param>
    public static void Draw(DrawingContext dc, Rect area, int x, int y, Color accent)
    {
        dc.DrawRectangle(EdgeBrush, null, new Rect(area.X, y - 1, area.Width, 3));
        dc.DrawRectangle(EdgeBrush, null, new Rect(x - 1, area.Y, 3, area.Height));
        var line = new SolidColorBrush(accent);
        dc.DrawRectangle(line, null, new Rect(area.X, y, area.Width, 1));
        dc.DrawRectangle(line, null, new Rect(x, area.Y, 1, area.Height));
    }
}
