using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace Snipnote.Capture;

/// <summary>
/// Overlay at the bottom center of the monitor with the mouse. It accepts neither focus nor clicks so that open
/// menus stay open, and it is invisible on screenshots.
/// </summary>
public abstract class PassiveWindow : Window
{
    private const double BottomGap = 48;

    protected static readonly Brush PanelBrush = new SolidColorBrush(Color.FromArgb(0xE6, 0x1E, 0x1F, 0x26));

    protected PassiveWindow(double width, double height)
    {
        Title = AppInfo.Name;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        Topmost = true;
        (Width, Height) = (width, height);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var handle = new WindowInteropHelper(this).Handle;
        NativeMethods.SetWindowLong(handle, NativeMethods.GwlExStyle, NativeMethods.GetWindowLong(handle, NativeMethods.GwlExStyle)
            | NativeMethods.WsExTransparent | NativeMethods.WsExNoActivate | NativeMethods.WsExToolWindow);
        NativeMethods.SetWindowDisplayAffinity(handle, NativeMethods.WdaExcludeFromCapture);

        // First move to the monitor with the mouse, from then on its scale factor applies
        var area = System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
        NativeMethods.SetWindowPos(handle, NativeMethods.HwndTopmost, area.X, area.Y, 0, 0,
            NativeMethods.SwpNoActivate | NativeMethods.SwpNoSize);
        var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var (width, height) = ((int)Math.Round(Width * scale), (int)Math.Round(Height * scale));
        NativeMethods.SetWindowPos(handle, NativeMethods.HwndTopmost,
            area.X + (area.Width - width) / 2, area.Bottom - height - (int)(BottomGap * scale), width, height, NativeMethods.SwpNoActivate);
    }
}

/// <summary>Short message that disappears by itself. A new one replaces the previous one.</summary>
public sealed class NoticeWindow : PassiveWindow
{
    private static NoticeWindow? _current;

    private NoticeWindow(string text) : base(440, 64)
    {
        Content = new Border
        {
            CornerRadius = new CornerRadius(12),
            Background = PanelBrush,
            Padding = new Thickness(20, 8, 20, 8),
            Child = new TextBlock
            {
                Text = text,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 14,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.5) };
        timer.Tick += (_, _) => Close();
        Loaded += (_, _) => timer.Start();
        Closed += (_, _) => timer.Stop();
    }

    public static void Show(string text)
    {
        _current?.Close();
        _current = new NoticeWindow(text);
        _current.Show();
    }
}
