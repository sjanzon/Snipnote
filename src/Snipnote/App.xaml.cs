using System.Windows;
using System.Windows.Threading;
using Snipnote.Capture;
using Snipnote.Editor;
using Snipnote.Settings;
using Snipnote.Shared;
using Snipnote.Shell;

namespace Snipnote;

public partial class App : Application
{
    private Mutex? _singleInstance;
    private HotkeyService? _hotkeys;
    private TrayIcon? _tray;
    private DispatcherTimer? _hotkeyRetry;
    private CountdownWindow? _countdown;
    private SettingsWindow? _settingsWindow;
    private readonly AppSettings _settings = AppSettings.Load();
    private readonly CaptureController _capture;

    public App()
    {
        _capture = new CaptureController(_settings);
        _capture.SettingsRequested += ShowSettings;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Setup passes on the language chosen there and waits until it is saved
        if (e.Args is ["--set-language", var name] && Enum.TryParse<AppLanguage>(name, out var language))
        {
            _settings.Language = language;
            Shutdown(_settings.TrySave() ? 0 : 1);
            return;
        }

        Strings.Use(_settings.Language);
        _singleInstance = new Mutex(true, $@"Local\{AppInfo.Name}.SingleInstance", out var isFirst);
        if (!isFirst)
        {
            Shutdown();
            return;
        }

        _tray = new TrayIcon(_settings);
        _tray.CaptureRequested += () => AfterMenuClosed(() => CaptureNow(_capture.StartSelection));
        _tray.RepeatRequested += () => AfterMenuClosed(() => CaptureNow(_capture.RepeatLastRegion));
        _tray.ScreenRequested += () => AfterMenuClosed(() => CaptureNow(_capture.CaptureScreen));
        _tray.AppendRequested += () => AfterMenuClosed(() => CaptureNow(_capture.Append));
        _tray.DelayedCaptureRequested += StartDelayedCapture;
        _tray.SettingsRequested += () => AfterMenuClosed(ShowSettings);
        _tray.ExitRequested += ExitApplication;

        _hotkeys = new HotkeyService(_settings);
        _hotkeys.Pressed += action =>
        {
            if (action == HotkeyAction.Capture) CaptureNow(_capture.StartSelection);
            else if (action == HotkeyAction.Repeat) CaptureNow(_capture.RepeatLastRegion);
            else if (action == HotkeyAction.Screen) CaptureNow(_capture.CaptureScreen);
            else if (action == HotkeyAction.Append) CaptureNow(_capture.Append);
            else StartDelayedCapture();
        };

        if (!_hotkeys.TryRegister())
        {
            _tray.ShowWarning(Strings.HotkeyBlockedAtStart(_hotkeys.Blocked));
            _hotkeyRetry = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
            _hotkeyRetry.Tick += (_, _) =>
            {
                if (_hotkeys.TryRegister()) _hotkeyRetry.Stop();
            };
            _hotkeyRetry.Start();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkeyRetry?.Stop();
        _hotkeys?.Dispose();
        _tray?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }

    /// <summary>Closes all editors first so that no changes are lost.</summary>
    private void ExitApplication()
    {
        foreach (var editor in Windows.OfType<EditorWindow>().ToList())
        {
            editor.Close();
            if (Windows.OfType<EditorWindow>().Contains(editor)) return;
        }
        Shutdown();
    }

    private void ShowSettings()
    {
        if (_hotkeys is null) return;
        if (_settingsWindow is not null)
        {
            _settingsWindow.Activate();
            return;
        }

        var window = _settingsWindow = new SettingsWindow(_settings, _hotkeys);
        window.Closed += (_, _) =>
        {
            if (_settingsWindow == window) _settingsWindow = null;
        };
        window.LanguageChanged += () => Dispatcher.BeginInvoke(() => ReopenSettings(window));
        window.Show();
        window.Activate();
    }

    /// <summary>Replaces the settings window with one in the new language at the same position.</summary>
    private void ReopenSettings(SettingsWindow old)
    {
        if (_settingsWindow != old) return;
        _settingsWindow = null;
        ShowSettings();
        if (_settingsWindow is { } window)
        {
            (window.Left, window.Top) = (old.Left, old.Top);
            window.LanguageBox.Focus();
        }
        old.Close();
    }

    /// <summary>Leaves time to open menus or tooltips. Calling it again restarts the countdown.</summary>
    private void StartDelayedCapture()
    {
        _countdown?.Close();
        _countdown = new CountdownWindow(_settings.CaptureDelay, Theme.Accent(_settings.Theme));
        _countdown.Finished += _capture.StartSelection;
        _countdown.Show();
    }

    /// <summary>Another capture replaces the one that is waiting.</summary>
    private void CaptureNow(Action capture)
    {
        _countdown?.Close();
        capture();
    }

    /// <summary>Waits briefly so that the tray menu does not end up in the picture.</summary>
    private static async void AfterMenuClosed(Action action)
    {
        await Task.Delay(300);
        action();
    }
}
