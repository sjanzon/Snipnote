using System.Windows;

namespace Snipnote.Capture;

public static class RectExtensions
{
    public static Int32Rect Intersect(this Int32Rect a, Int32Rect b)
    {
        var left = Math.Max(a.X, b.X);
        var top = Math.Max(a.Y, b.Y);
        var right = Math.Min(a.X + a.Width, b.X + b.Width);
        var bottom = Math.Min(a.Y + a.Height, b.Y + b.Height);
        return right > left && bottom > top
            ? new Int32Rect(left, top, right - left, bottom - top)
            : Int32Rect.Empty;
    }

    public static bool Contains(this Int32Rect r, int x, int y) =>
        x >= r.X && y >= r.Y && x < r.X + r.Width && y < r.Y + r.Height;
}
