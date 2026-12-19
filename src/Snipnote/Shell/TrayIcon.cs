using System.Drawing;
using System.Windows.Forms;
using Snipnote.Settings;
using Snipnote.Shared;

namespace Snipnote.Shell;

public sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly Icon _icon = LoadIcon();

    public event Action? CaptureRequested;
    public event Action? RepeatRequested;
    public event Action? ScreenRequested;
    public event Action? AppendRequested;
    public event Action? DelayedCaptureRequested;
    public event Action? SettingsRequested;
    public event Action? ExitRequested;

    public TrayIcon(AppSettings settings)
    {
        var autostart = new ToolStripMenuItem();
        autostart.Click += (_, _) => Autostart.IsEnabled = !Autostart.IsEnabled;

        var menu = new ContextMenuStrip();
        var capture = new ToolStripMenuItem("", null, (_, _) => CaptureRequested?.Invoke());
        var repeat = new ToolStripMenuItem("", null, (_, _) => RepeatRequested?.Invoke());
        var screen = new ToolStripMenuItem("", null, (_, _) => ScreenRequested?.Invoke());
        var append = new ToolStripMenuItem("", null, (_, _) => AppendRequested?.Invoke());
        var delayed = new ToolStripMenuItem("", null, (_, _) => DelayedCaptureRequested?.Invoke());
        var openSettings = new ToolStripMenuItem("", null, (_, _) => SettingsRequested?.Invoke());
        var exit = new ToolStripMenuItem("", null, (_, _) => ExitRequested?.Invoke());
        ShowSettings();
        menu.Items.Add(capture);
        menu.Items.Add(repeat);
        menu.Items.Add(screen);
        menu.Items.Add(delayed);
        menu.Items.Add(append);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(openSettings);
        menu.Items.Add(autostart);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exit);
        menu.Opening += (_, _) =>
        {
            autostart.Checked = Autostart.IsEnabled;
            ShowSettings();
        };

        void ShowSettings()
        {
            capture.Text = Strings.TrayCapture;
            repeat.Text = Strings.TrayRepeat;
            screen.Text = Strings.TrayScreen;
            append.Text = Strings.TrayAppend;
            delayed.Text = Strings.TrayDelayed(settings.CaptureDelay);
            openSettings.Text = Strings.TraySettings;
            autostart.Text = Strings.StartWithWindows;
            exit.Text = Strings.TrayExit;
            capture.ShortcutKeyDisplayString = settings.CaptureHotkey.ToString();
            repeat.ShortcutKeyDisplayString = settings.RepeatHotkey.ToString();
            screen.ShortcutKeyDisplayString = settings.ScreenHotkey.ToString();
            append.ShortcutKeyDisplayString = settings.AppendHotkey.ToString();
            delayed.ShortcutKeyDisplayString = settings.DelayedHotkey.ToString();
        }

        _notifyIcon = new NotifyIcon
        {
            Icon = _icon,
            Text = AppInfo.Name,
            ContextMenuStrip = menu,
            Visible = true
        };
        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) CaptureRequested?.Invoke();
        };
    }

    public void ShowWarning(string message) =>
        _notifyIcon.ShowBalloonTip(5000, AppInfo.Name, message, ToolTipIcon.Warning);

    private static Icon LoadIcon()
    {
        using var stream = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Snipnote;component/Assets/Snipnote.ico")).Stream;
        return new Icon(stream, SystemInformation.SmallIconSize);
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Dispose();
        _icon.Dispose();
    }
}
