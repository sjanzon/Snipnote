using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Snipnote.Capture;

/// <summary>Frozen picture of all monitors. All coordinates are physical pixels.</summary>
public sealed class ScreenSnapshot
{
    /// <summary>Position of the whole desktop, the origin can be negative.</summary>
    public Int32Rect Bounds { get; }

    public BitmapSource Image { get; }

    private ScreenSnapshot(Int32Rect bounds, BitmapSource image)
    {
        Bounds = bounds;
        Image = image;
    }

    /// <param name="includeCursor">Draws the mouse pointer into the picture.</param>
    public static ScreenSnapshot Take(bool includeCursor = false)
    {
        var bounds = new Int32Rect(
            NativeMethods.GetSystemMetrics(NativeMethods.SmXVirtualScreen),
            NativeMethods.GetSystemMetrics(NativeMethods.SmYVirtualScreen),
            NativeMethods.GetSystemMetrics(NativeMethods.SmCxVirtualScreen),
            NativeMethods.GetSystemMetrics(NativeMethods.SmCyVirtualScreen));

        using var bitmap = new Bitmap(bounds.Width, bounds.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.CopyFromScreen(bounds.X, bounds.Y, 0, 0, bitmap.Size);
            if (includeCursor) DrawCursor(g, bounds);
        }

        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height),
            ImageLockMode.ReadOnly, bitmap.PixelFormat);
        try
        {
            var image = BitmapSource.Create(data.Width, data.Height, 96, 96, PixelFormats.Bgr32, null,
                data.Scan0, data.Stride * data.Height, data.Stride);
            image.Freeze();
            return new ScreenSnapshot(bounds, image);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
    }

    private static void DrawCursor(Graphics g, Int32Rect bounds)
    {
        var cursor = new NativeMethods.CursorInfo { Size = Marshal.SizeOf<NativeMethods.CursorInfo>() };
        if (!NativeMethods.GetCursorInfo(ref cursor) || cursor.Flags != NativeMethods.CursorShowing) return;
        if (!NativeMethods.GetIconInfo(cursor.Cursor, out var icon)) return;
        // GetIconInfo creates copies that we have to release ourselves
        if (icon.Mask != 0) NativeMethods.DeleteObject(icon.Mask);
        if (icon.Color != 0) NativeMethods.DeleteObject(icon.Color);

        var hdc = g.GetHdc();
        try
        {
            NativeMethods.DrawIconEx(hdc, cursor.Position.X - icon.HotspotX - bounds.X, cursor.Position.Y - icon.HotspotY - bounds.Y,
                cursor.Cursor, 0, 0, 0, 0, NativeMethods.DiNormal);
        }
        finally
        {
            g.ReleaseHdc(hdc);
        }
    }

    /// <summary>Cuts out a region in desktop coordinates; null if it lies outside.</summary>
    public BitmapSource? Crop(Int32Rect region)
    {
        var r = region.Intersect(Bounds);
        if (r.IsEmpty) return null;

        // Copy the pixels so that the picture of all monitors does not stay in memory
        var stride = r.Width * 4;
        var pixels = new byte[stride * r.Height];
        Image.CopyPixels(new Int32Rect(r.X - Bounds.X, r.Y - Bounds.Y, r.Width, r.Height), pixels, stride, 0);
        var result = BitmapSource.Create(r.Width, r.Height, 96, 96, PixelFormats.Bgr32, null, pixels, stride);
        result.Freeze();
        return result;
    }
}
