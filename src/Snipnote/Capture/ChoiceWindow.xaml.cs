using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Snipnote.Settings;
using Snipnote.Shared;

namespace Snipnote.Capture;

/// <summary>
/// Asks next to the mouse pointer what to do with a capture. It stays open until something is chosen, so a stray
/// click elsewhere does not lose the capture. It is invisible on screenshots.
/// </summary>
public partial class ChoiceWindow : Window
{
    private const double PointerGap = 4;

    private readonly Key _editKey = Strings.IsGerman ? Key.B : Key.E;
    private readonly Key _copyKey = Strings.IsGerman ? Key.K : Key.C;

    /// <summary>The window is already closed. Not raised when the capture is discarded.</summary>
    public event Action<AfterCapture>? Chosen;

    public ChoiceWindow(AppTheme theme)
    {
        InitializeComponent();
        Theme.Apply(this, theme);
        Title = AppInfo.Name;
        EditButton.ToolTip = $"{Strings.Edit} ({_editKey})";
        CopyButton.ToolTip = $"{Strings.Copy} ({_copyKey})";
        EditButton.Click += (_, _) => Choose(AfterCapture.Editor);
        CopyButton.Click += (_, _) => Choose(AfterCapture.Copy);
        DiscardButton.Click += (_, _) => Close();
        Loaded += (_, _) => EditButton.Focus();
    }

    private void Choose(AfterCapture action)
    {
        Close();
        Chosen?.Invoke(action);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        // A key still held down from the selection is not an answer
        if (e.IsRepeat && e.Key is Key.Enter or Key.Space) e.Handled = true;
        if (e.IsRepeat) return;

        if (e.Key == Key.Escape) Close();
        else if (Keyboard.Modifiers == ModifierKeys.None && e.Key == _editKey) Choose(AfterCapture.Editor);
        else if ((Keyboard.Modifiers == ModifierKeys.None && e.Key == _copyKey)
                 || (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.C)) Choose(AfterCapture.Copy);
        else return;
        e.Handled = true;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var handle = new WindowInteropHelper(this).Handle;
        NativeMethods.SetWindowDisplayAffinity(handle, NativeMethods.WdaExcludeFromCapture);
        // First move to the monitor with the mouse, from then on its scale factor applies
        var area = System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
        NativeMethods.SetWindowPos(handle, NativeMethods.HwndTopmost, area.X, area.Y, 0, 0,
            NativeMethods.SwpNoActivate | NativeMethods.SwpNoSize);
        PlaceAtPointer(handle);
    }

    /// <summary>Centered below the pointer, or above it at the bottom edge of the screen.</summary>
    private void PlaceAtPointer(nint handle)
    {
        var pointer = System.Windows.Forms.Cursor.Position;
        var area = System.Windows.Forms.Screen.FromPoint(pointer).WorkingArea;
        var scale = System.Windows.Media.VisualTreeHelper.GetDpi(this).DpiScaleX;
        // Measured here because moving the window later, during its first layout, has no effect
        var content = (UIElement)Content;
        content.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var (width, height) = ((int)Math.Ceiling(content.DesiredSize.Width * scale), (int)Math.Ceiling(content.DesiredSize.Height * scale));
        var gap = (int)(PointerGap * scale);

        var x = Math.Clamp(pointer.X - width / 2, area.Left, Math.Max(area.Left, area.Right - width));
        var y = pointer.Y + gap;
        if (y + height > area.Bottom) y = Math.Min(pointer.Y - gap, area.Bottom) - height;
        NativeMethods.SetWindowPos(handle, NativeMethods.HwndTopmost, x, Math.Max(area.Top, y), 0, 0,
            NativeMethods.SwpNoActivate | NativeMethods.SwpNoSize);
    }
}
