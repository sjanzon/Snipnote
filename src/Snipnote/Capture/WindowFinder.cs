using System.Runtime.InteropServices;
using System.Text;
using System.Windows;

namespace Snipnote.Capture;

public static class WindowFinder
{
    /// <summary>Visible windows from front to back, without the invisible frame Windows adds.</summary>
    public static List<Int32Rect> GetVisibleWindows()
    {
        var result = new List<Int32Rect>();
        NativeMethods.EnumWindows((hwnd, _) =>
        {
            if (TryGetBounds(hwnd, out var bounds)) result.Add(bounds);
            return true;
        }, 0);
        return result;
    }

    private static bool TryGetBounds(nint hwnd, out Int32Rect bounds)
    {
        bounds = Int32Rect.Empty;
        if (!NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsIconic(hwnd)) return false;

        // Click-through overlays are not windows to the user
        if ((NativeMethods.GetWindowLong(hwnd, NativeMethods.GwlExStyle) & NativeMethods.WsExTransparent) != 0) return false;

        // Windows on other virtual desktops and suspended Store apps
        if (NativeMethods.DwmGetWindowAttribute(hwnd, NativeMethods.DwmwaCloaked, out int cloaked, sizeof(int)) == 0
            && cloaked != 0) return false;

        // The desktop itself: selecting the whole monitor applies here instead
        var className = new StringBuilder(64);
        NativeMethods.GetClassName(hwnd, className, className.Capacity);
        if (className.ToString() is "Progman" or "WorkerW") return false;

        if (NativeMethods.DwmGetWindowAttribute(hwnd, NativeMethods.DwmwaExtendedFrameBounds,
                out NativeMethods.Rect r, Marshal.SizeOf<NativeMethods.Rect>()) != 0) return false;
        if (r.Right - r.Left < 8 || r.Bottom - r.Top < 8) return false;

        bounds = new Int32Rect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
        return true;
    }
}
