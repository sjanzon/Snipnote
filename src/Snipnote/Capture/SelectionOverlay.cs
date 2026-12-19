using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Snipnote.Settings;
using Snipnote.Shared;

namespace Snipnote.Capture;

/// <summary>
/// One window across all monitors. Drawing and calculating is done in physical pixels
/// throughout so that differing scale factors of the monitors do not matter.
/// </summary>
public sealed class SelectionOverlay : Window
{
    private const int DragThreshold = 4;

    private readonly ScreenSnapshot _snapshot;
    private readonly List<Int32Rect> _windows;
    private readonly AppSettings _settings;
    private readonly Layer _background;
    private readonly Layer _foreground;

    private NativeMethods.Point _cursor;
    private NativeMethods.Point? _dragStart;
    private bool _isDragging;

    /// <summary>Selected region in desktop coordinates, null if canceled.</summary>
    public Int32Rect? SelectedRegion { get; private set; }

    public SelectionOverlay(ScreenSnapshot snapshot, List<Int32Rect> windows, AppSettings settings)
    {
        _snapshot = snapshot;
        _windows = windows;
        _settings = settings;
        NativeMethods.GetCursorPos(out _cursor);

        Title = AppInfo.Name;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
        Background = Brushes.Black;
        Cursor = Cursors.Cross;

        _background = new Layer(dc => dc.DrawImage(_snapshot.Image, FullRect));
        _foreground = new Layer(DrawForeground);
        RenderOptions.SetBitmapScalingMode(_background, BitmapScalingMode.NearestNeighbor);
        RenderOptions.SetBitmapScalingMode(_foreground, BitmapScalingMode.NearestNeighbor);
        Content = new Grid { Children = { _background, _foreground } };
    }

    private Rect FullRect => new(0, 0, _snapshot.Bounds.Width, _snapshot.Bounds.Height);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        CoverAllScreens();
        Loaded += (_, _) =>
        {
            CoverAllScreens();
            Activate();
            Focus();
        };
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        // WPF adjusts the window size to the new DPI value, we undo that
        Dispatcher.BeginInvoke(() =>
        {
            CoverAllScreens();
            _background.InvalidateVisual();
            _foreground.InvalidateVisual();
        });
    }

    private void CoverAllScreens()
    {
        var b = _snapshot.Bounds;
        NativeMethods.SetWindowPos(new WindowInteropHelper(this).Handle, NativeMethods.HwndTopmost,
            b.X, b.Y, b.Width, b.Height, NativeMethods.SwpNoActivate);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape) Close();
    }

    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonUp(e);
        Close();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        NativeMethods.GetCursorPos(out _cursor);
        _dragStart = _cursor;
        CaptureMouse();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        NativeMethods.GetCursorPos(out _cursor);
        if (_dragStart is { } start &&
            (Math.Abs(_cursor.X - start.X) >= DragThreshold || Math.Abs(_cursor.Y - start.Y) >= DragThreshold))
            _isDragging = true;
        _foreground.InvalidateVisual();
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (_dragStart is null) return;
        NativeMethods.GetCursorPos(out _cursor);
        var region = CurrentRegion();
        ReleaseMouseCapture();
        if (!region.IsEmpty) SelectedRegion = region;
        Close();
    }

    /// <summary>The dragged region, otherwise the window under the mouse, otherwise the whole monitor.</summary>
    private Int32Rect CurrentRegion()
    {
        if (_isDragging && _dragStart is { } start)
        {
            return new Int32Rect(
                Math.Min(start.X, _cursor.X), Math.Min(start.Y, _cursor.Y),
                Math.Abs(_cursor.X - start.X) + 1, Math.Abs(_cursor.Y - start.Y) + 1).Intersect(_snapshot.Bounds);
        }

        foreach (var window in _windows)
            if (window.Contains(_cursor.X, _cursor.Y))
                return window.Intersect(_snapshot.Bounds);

        return MonitorAtCursor();
    }

    private Int32Rect MonitorAtCursor()
    {
        var b = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(_cursor.X, _cursor.Y)).Bounds;
        return new Int32Rect(b.X, b.Y, b.Width, b.Height);
    }

    private static readonly Brush DimBrush = Frozen(new SolidColorBrush(Color.FromArgb(0x78, 0, 0, 0)));

    private static Brush Frozen(Brush brush)
    {
        brush.Freeze();
        return brush;
    }

    private void DrawForeground(DrawingContext dc)
    {
        var region = CurrentRegion();
        var selection = new Rect(region.X - _snapshot.Bounds.X, region.Y - _snapshot.Bounds.Y, region.Width, region.Height);

        var dim = new GeometryGroup { FillRule = FillRule.EvenOdd };
        dim.Children.Add(new RectangleGeometry(FullRect));
        dim.Children.Add(new RectangleGeometry(selection));
        dc.DrawGeometry(DimBrush, null, dim);

        var accent = Theme.Accent(_settings.Theme);
        if (_settings.ShowScreenCrosshair)
        {
            var monitor = MonitorAtCursor();
            ScreenCrosshair.Draw(dc, new Rect(monitor.X - _snapshot.Bounds.X, monitor.Y - _snapshot.Bounds.Y, monitor.Width, monitor.Height),
                _cursor.X - _snapshot.Bounds.X, _cursor.Y - _snapshot.Bounds.Y, accent);
        }

        var border = selection;
        border.Inflate(1, 1);
        dc.DrawRectangle(null, new Pen(new SolidColorBrush(accent), 2), border);

        DrawMagnifier(dc, region);
    }

    private void DrawMagnifier(DrawingContext dc, Int32Rect region)
    {
        var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var magnifier = new Magnifier(_settings, scale);
        var size = magnifier.Size;
        var gap = Math.Round(20 * scale);

        // Next to the mouse pointer, on the other side at the edge of the monitor
        var monitor = MonitorAtCursor();
        double x = _cursor.X + gap, y = _cursor.Y + gap;
        if (x + size.Width > monitor.X + monitor.Width) x = _cursor.X - gap - size.Width;
        if (y + size.Height > monitor.Y + monitor.Height) y = _cursor.Y - gap - size.Height;

        magnifier.Draw(dc, new Point(x - _snapshot.Bounds.X, y - _snapshot.Bounds.Y), _snapshot.Image,
            _cursor.X - _snapshot.Bounds.X, _cursor.Y - _snapshot.Bounds.Y, $"{region.Width} × {region.Height}");
    }

    /// <summary>Drawing surface whose unit is one physical pixel.</summary>
    private sealed class Layer(Action<DrawingContext> draw) : FrameworkElement
    {
        protected override void OnRender(DrawingContext dc)
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            dc.PushTransform(new ScaleTransform(1 / dpi.DpiScaleX, 1 / dpi.DpiScaleY));
            draw(dc);
            dc.Pop();
        }
    }
}
