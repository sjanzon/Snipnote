using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Snipnote.Editor;
using Snipnote.Shared;
using Snipnote.Shell;

namespace Snipnote.Settings;

/// <summary>Changes apply immediately and are saved when the window closes.</summary>
public partial class SettingsWindow : Window
{
    private sealed record Choice(object Value, string Name);

    /// <summary>Theme with the colors of its preview, left and right half.</summary>
    private sealed record ThemeChoice(AppTheme Value, string Name, ThemePalette Left, ThemePalette Right);

    private static ThemeChoice[] ThemeChoices =>
    [
        new(AppTheme.System, Strings.SameAsWindows, Theme.Light, Theme.Dark),
        new(AppTheme.Light, Strings.Light, Theme.Light, Theme.Light),
        new(AppTheme.Dark, Strings.Dark, Theme.Dark, Theme.Dark),
        .. Theme.Named.Select(t => new ThemeChoice(t.Theme, t.Name, t.Palette, t.Palette))
    ];

    // The languages keep their own names so that everyone can find theirs
    private static Choice[] LanguageChoices =>
        [new(AppLanguage.System, Strings.SameAsWindows), new(AppLanguage.German, "Deutsch"), new(AppLanguage.English, "English")];

    private static readonly Choice[] FormatChoices = [new(false, "PNG"), new(true, "JPG")];

    private static Choice[] AfterCaptureChoices =>
    [
        new(AfterCapture.Editor, Strings.OpenEditor), new(AfterCapture.EditorAndCopy, Strings.OpenEditorAndCopy),
        new(AfterCapture.Copy, Strings.CopyOnly), new(AfterCapture.Ask, Strings.AskEveryTime)
    ];

    private static Choice[] OptionsBarChoices => [new(false, Strings.AtBottom), new(true, Strings.AtTop)];

    /// <summary>The texts of this window are outdated, it has to be opened again.</summary>
    public event Action? LanguageChanged;

    private readonly AppSettings _settings;
    private readonly HotkeyService _hotkeys;

    private readonly Dictionary<HotkeyAction, Button> _hotkeyButtons;
    private HotkeyAction? _recording;   // capture type whose shortcut is currently being entered
    private Hotkey? _pending;           // pressed, only takes effect on release

    public SettingsWindow(AppSettings settings, HotkeyService hotkeys)
    {
        InitializeComponent();
        _settings = settings;
        _hotkeys = hotkeys;
        _hotkeyButtons = new()
        {
            [HotkeyAction.Capture] = CaptureHotkeyButton,
            [HotkeyAction.Repeat] = RepeatHotkeyButton,
            [HotkeyAction.Delayed] = DelayedHotkeyButton,
            [HotkeyAction.Screen] = ScreenHotkeyButton,
            [HotkeyAction.Append] = AppendHotkeyButton
        };
        Theme.Apply(this, settings.Theme);
        Title = $"{AppInfo.Name} – {Strings.SettingsTitle}";
        HeaderName.Text = AppInfo.Name;
        VersionText.Text = $"Version {typeof(AppInfo).Assembly.GetName().Version?.ToString(3)}";
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        HeaderIcon.Source = BitmapDecoder.Create(new Uri("pack://application:,,,/Snipnote;component/Assets/Snipnote.ico"),
            BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.MaxBy(f => f.PixelWidth);
        Preview.Settings = settings;

        SizeSlider.Minimum = AppSettings.MinMagnifierSize;
        SizeSlider.Maximum = AppSettings.MaxMagnifierSize;
        ZoomSlider.Minimum = AppSettings.MinMagnifierZoom;
        ZoomSlider.Maximum = AppSettings.MaxMagnifierZoom;
        QualitySlider.Minimum = AppSettings.MinJpegQuality;
        QualitySlider.Maximum = AppSettings.MaxJpegQuality;
        ToolBox.ItemsSource = ToolLabels.Tools.Where(t => t is not (EditorTool.Crop or EditorTool.Rotate or EditorTool.Ocr))
            .Select(t => new Choice(t, ToolLabels.Name(t))).ToArray();
        LanguageBox.ItemsSource = LanguageChoices;
        ThemeBox.ItemsSource = ThemeChoices;
        FormatBox.ItemsSource = FormatChoices;
        AfterCaptureBox.ItemsSource = AfterCaptureChoices;
        OptionsBarBox.ItemsSource = OptionsBarChoices;
        DelayBox.ItemsSource = AppSettings.CaptureDelays.Select(d => new Choice(d, Strings.Seconds(d))).ToArray();
        foreach (var (name, color) in ColorPalette.Colors) AddSwatch(name, color);

        ShowMagnifier(settings);
        ShowEditor(settings);
        ShowCapture(settings);
        ThemeBox.SelectedValue = settings.Theme;
        LanguageBox.SelectedValue = settings.Language;
        ShowHotkeys();

        // Connect only after filling in the values, otherwise the sliders overwrite them
        SizeSlider.ValueChanged += (_, _) => Apply();
        ZoomSlider.ValueChanged += (_, _) => Apply();
        QualitySlider.ValueChanged += (_, _) => Apply();
        foreach (var box in new[] { CrosshairBox, ScreenCrosshairBox, CursorBox, CloseAfterCopyBox, CloseAfterSaveBox })
            box.Click += (_, _) => Apply();
        foreach (var box in new[] { ToolBox, FormatBox, DelayBox, AfterCaptureBox, OptionsBarBox })
            box.SelectionChanged += (_, _) => Apply();
        ThemeBox.SelectionChanged += (_, _) =>
        {
            // Ctrl+click would clear the selection of the tiles
            if (ThemeBox.SelectedValue is not AppTheme theme)
            {
                ThemeBox.SelectedValue = settings.Theme;
                return;
            }
            settings.Theme = theme;
            Theme.ApplyToOpenWindows(settings.Theme);
            Preview.InvalidateVisual();
        };
        LanguageBox.SelectionChanged += (_, _) =>
        {
            settings.Language = (AppLanguage)LanguageBox.SelectedValue;
            var wasGerman = Strings.IsGerman;
            Strings.Use(settings.Language);
            if (Strings.IsGerman != wasGerman) LanguageChanged?.Invoke();
        };
        // Lives in the registry and can also be toggled in the tray menu
        Activated += (_, _) => AutostartBox.IsChecked = Autostart.IsEnabled;
        AutostartBox.Click += (_, _) => Autostart.IsEnabled = AutostartBox.IsChecked == true;
        ConnectPage(GeneralPageButton, GeneralPage);
        ConnectPage(CapturePageButton, CapturePage);
        ConnectPage(MagnifierPageButton, MagnifierPage);
        ConnectPage(EditorPageButton, EditorPage);
        foreach (var (action, button) in _hotkeyButtons) ConnectHotkey(action, button);
        Deactivated += (_, _) => StopRecording();
        Apply();
    }

    private void ConnectPage(RadioButton button, UIElement page) => button.Checked += (_, _) =>
    {
        foreach (var other in new UIElement[] { GeneralPage, CapturePage, MagnifierPage, EditorPage })
            other.Visibility = other == page ? Visibility.Visible : Visibility.Collapsed;
    };

    private void AddSwatch(string name, Color color)
    {
        var swatch = new RadioButton
        {
            Style = (Style)FindResource("Swatch"),
            GroupName = "DefaultColor",
            Background = new SolidColorBrush(color),
            ToolTip = name
        };
        AutomationProperties.SetName(swatch, name);
        // Checked instead of Click so that the arrow keys work as well
        swatch.Checked += (_, _) => _settings.DefaultColor = color;
        ColorSwatches.Children.Add(swatch);
    }

    private void ShowMagnifier(AppSettings source)
    {
        var (size, zoom) = (source.MagnifierSize, source.MagnifierZoom);
        var (crosshair, screenCrosshair) = (source.ShowMagnifierCrosshair, source.ShowScreenCrosshair);
        CrosshairBox.IsChecked = crosshair;
        ScreenCrosshairBox.IsChecked = screenCrosshair;
        SizeSlider.Value = size;
        ZoomSlider.Value = zoom;
    }

    // Read everything before filling in: the very first change already writes all values back through Apply
    private void ShowCapture(AppSettings source)
    {
        var (cursor, after, delay) = (source.CaptureCursor, source.AfterCapture, source.CaptureDelay);
        CursorBox.IsChecked = cursor;
        AfterCaptureBox.SelectedValue = after;
        DelayBox.SelectedValue = delay;
    }

    private void ShowEditor(AppSettings source)
    {
        var (tool, color, quality) = (source.DefaultTool, source.DefaultColor, source.JpegQuality);
        var (jpeg, closeAfterCopy, closeAfterSave) = (source.SaveAsJpeg, source.CloseAfterCopy, source.CloseAfterSave);
        var optionsOnTop = source.OptionsBarOnTop;
        CloseAfterCopyBox.IsChecked = closeAfterCopy;
        CloseAfterSaveBox.IsChecked = closeAfterSave;
        FormatBox.SelectedValue = jpeg;
        OptionsBarBox.SelectedValue = optionsOnTop;
        foreach (var swatch in ColorSwatches.Children.OfType<RadioButton>())
            swatch.IsChecked = ((SolidColorBrush)swatch.Background).Color == color;
        ToolBox.SelectedValue = tool;
        QualitySlider.Value = quality;
    }

    private void Apply()
    {
        _settings.MagnifierSize = (int)SizeSlider.Value;
        _settings.MagnifierZoom = (int)ZoomSlider.Value;
        _settings.ShowMagnifierCrosshair = CrosshairBox.IsChecked == true;
        _settings.ShowScreenCrosshair = ScreenCrosshairBox.IsChecked == true;
        _settings.CaptureCursor = CursorBox.IsChecked == true;
        _settings.JpegQuality = (int)QualitySlider.Value;
        _settings.CloseAfterCopy = CloseAfterCopyBox.IsChecked == true;
        _settings.CloseAfterSave = CloseAfterSaveBox.IsChecked == true;
        if (ToolBox.SelectedValue is EditorTool tool) _settings.DefaultTool = tool;
        if (FormatBox.SelectedValue is bool jpeg) _settings.SaveAsJpeg = jpeg;
        if (OptionsBarBox.SelectedValue is bool onTop && onTop != _settings.OptionsBarOnTop)
        {
            _settings.OptionsBarOnTop = onTop;
            foreach (var editor in Application.Current.Windows.OfType<EditorWindow>()) editor.PlaceOptionsBar();
        }
        if (AfterCaptureBox.SelectedValue is AfterCapture after) _settings.AfterCapture = after;
        if (DelayBox.SelectedValue is int delay) _settings.CaptureDelay = delay;
        SizeValue.Text = $"{_settings.MagnifierSize} px";
        ZoomValue.Text = Strings.MagnificationValue(_settings.MagnifierZoom);
        QualityValue.Text = $"{_settings.JpegQuality / 100.0:P0}";
        Preview.InvalidateVisual();
    }

    private void OnReset(object sender, RoutedEventArgs e)
    {
        var defaults = new AppSettings();
        if (MagnifierPage.IsVisible) ShowMagnifier(defaults);
        else if (EditorPage.IsVisible) ShowEditor(defaults);
        // Autostart stays as it is, it is a decision about the system and not a value of the app
        else if (GeneralPage.IsVisible)
        {
            ThemeBox.SelectedValue = defaults.Theme;
            LanguageBox.SelectedValue = defaults.Language;
        }
        else
        {
            ShowCapture(defaults);
            ChangeHotkeys([.. _hotkeyButtons.Keys.Select(a => (a, defaults.GetHotkey(a)))]);
        }
        Apply();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        StopRecording();
        if (!_settings.TrySave())
            MessageBox.Show(Strings.SettingsNotSaved,
                AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    // ---- Keyboard shortcuts ----

    private void ConnectHotkey(HotkeyAction action, Button button)
    {
        button.Click += (_, _) =>
        {
            StopRecording();
            _recording = action;
            // Our own shortcuts are claimed system-wide, so they would trigger a capture instead of arriving here
            _hotkeys.Interceptor = Accept;
            button.Content = Strings.HotkeyPress;
            button.Tag = true;
            ShowHint(Strings.HotkeyEscape);
        };
        button.LostKeyboardFocus += (_, _) =>
        {
            if (_recording == action) StopRecording();
        };
    }

    private void StopRecording()
    {
        if (_recording is null) return;
        _recording = null;
        _pending = null;
        _hotkeys.Interceptor = null;
        ShowHotkeys();
    }

    private void ShowHotkeys(string? message = null)
    {
        foreach (var (action, button) in _hotkeyButtons)
        {
            button.Content = _settings.GetHotkey(action).ToString();
            button.Tag = null;
        }
        message ??= _hotkeys.Blocked is { } blocked ? Strings.HotkeyBlocked(blocked) : null;
        ShowHint(message ?? Strings.HotkeyHint, isProblem: message is not null);
    }

    private void ShowHint(string text, bool isProblem = false)
    {
        HotkeyHint.Text = text;
        HotkeyHint.SetResourceReference(ForegroundProperty, isProblem ? "SystemFillColorCriticalBrush" : "TextFillColorSecondaryBrush");
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (_recording is not { } action) return;
        e.Handled = true;
        var key = KeyOf(e);
        if (key == Key.Escape)
        {
            StopRecording();
            return;
        }

        var modifiers = Keyboard.Modifiers;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
        {
            if (_pending is null) _hotkeyButtons[action].Content = Hotkey.Describe(modifiers) + " …";
            return;
        }
        _pending = new Hotkey(modifiers, key);
        _hotkeyButtons[action].Content = _pending.ToString();
    }

    protected override void OnPreviewKeyUp(KeyEventArgs e)
    {
        base.OnPreviewKeyUp(e);
        if (_recording is null) return;
        // Windows only reports Print Screen on release
        if (KeyOf(e) == Key.Snapshot) _pending = new Hotkey(Keyboard.Modifiers, Key.Snapshot);
        if (_pending is not { } hotkey) return;
        e.Handled = true;
        Accept(hotkey);
    }

    private static Key KeyOf(KeyEventArgs e) => e.Key switch
    {
        Key.System => e.SystemKey,
        Key.ImeProcessed => e.ImeProcessedKey,
        Key.DeadCharProcessed => e.DeadCharProcessedKey,
        _ => e.Key
    };

    /// <summary>Takes the input for the button that is currently waiting.</summary>
    private void Accept(Hotkey hotkey)
    {
        if (_recording is not { } action) return;
        StopRecording();
        if (!hotkey.IsAllowed)
            ShowHotkeys(Strings.HotkeyNotAllowed);
        else if (_hotkeyButtons.Keys.Any(other => other != action && _settings.GetHotkey(other) == hotkey))
            ShowHotkeys(Strings.HotkeyDuplicate(hotkey));
        else ChangeHotkeys((action, hotkey));
    }

    private void ChangeHotkeys(params (HotkeyAction, Hotkey)[] changes)
    {
        var changed = _hotkeys.TryChange(changes);
        ShowHotkeys(changed ? null : Strings.HotkeyTaken);
    }
}
