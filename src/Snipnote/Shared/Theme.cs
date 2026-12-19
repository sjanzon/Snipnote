using System.Windows;
using System.Windows.Media;
using Snipnote.Capture;
using Snipnote.Editor;
using Snipnote.Settings;

namespace Snipnote.Shared;

/// <summary>Colors of a theme.</summary>
/// <param name="IsDark">Which of the two Windows themes everything not listed here comes from.</param>
/// <param name="Background">Window background.</param>
/// <param name="Surface">Cards, floating bars and menus.</param>
/// <param name="Text">Regular text and icons.</param>
/// <param name="SubtleText">Hints and secondary icons.</param>
/// <param name="Accent">Active tool, switches, sliders and selection.</param>
/// <param name="OnAccent">Text and icons on the accent color.</param>
public sealed record ThemePalette(bool IsDark, Color Background, Color Surface, Color Text, Color SubtleText, Color Accent, Color OnAccent);

/// <summary>Theme of our own windows: the one from Windows, light, dark or one with its own palette.</summary>
public static class Theme
{
    /// <summary>The built-in themes as the preview shows them. Applying them leaves the colors to Windows.</summary>
    public static readonly ThemePalette Light = Palette(false, "#F3F3F3", "#FBFBFB", "#1A1A1A", "#5F5F5F", "#4F6BFF", "#FFFFFF");
    public static readonly ThemePalette Dark = Palette(true, "#202020", "#2B2B2B", "#FFFFFF", "#CCCCCC", "#4F6BFF", "#FFFFFF");

    /// <summary>Well-known color schemes. Their names are the same in every language.</summary>
    public static readonly (AppTheme Theme, string Name, ThemePalette Palette)[] Named =
    [
        (AppTheme.Nord, "Nord", Palette(true, "#2E3440", "#3B4252", "#ECEFF4", "#C3CAD8", "#88C0D0", "#2E3440")),
        (AppTheme.Dracula, "Dracula", Palette(true, "#282A36", "#343746", "#F8F8F2", "#B4B9D6", "#BD93F9", "#282A36")),
        (AppTheme.OneDark, "One Dark", Palette(true, "#282C34", "#333842", "#DCDFE4", "#ABB2BF", "#61AFEF", "#282C34")),
        (AppTheme.TokyoNight, "Tokyo Night", Palette(true, "#1A1B26", "#24283B", "#C0CAF5", "#A9B1D6", "#7AA2F7", "#1A1B26")),
        (AppTheme.Gruvbox, "Gruvbox", Palette(true, "#282828", "#3C3836", "#EBDBB2", "#BDAE93", "#FE8019", "#282828")),
        (AppTheme.CatppuccinMocha, "Catppuccin Mocha", Palette(true, "#1E1E2E", "#313244", "#CDD6F4", "#A6ADC8", "#CBA6F7", "#1E1E2E")),
        (AppTheme.SolarizedDark, "Solarized Dark", Palette(true, "#002B36", "#073642", "#EEE8D5", "#93A1A1", "#2AA198", "#002B36")),
        (AppTheme.CatppuccinLatte, "Catppuccin Latte", Palette(false, "#E6E9EF", "#EFF1F5", "#4C4F69", "#5C5F77", "#8839EF", "#FFFFFF")),
        (AppTheme.SolarizedLight, "Solarized Light", Palette(false, "#EEE8D5", "#FDF6E3", "#073642", "#4C626A", "#1E6FA8", "#FFFFFF"))
    ];

    /// <summary>Resources of the windows and standard controls that a palette replaces.</summary>
    private static readonly (string Key, Func<ThemePalette, Color> Color)[] Resources =
    [
        .. Keys(p => p.Background, "SolidBackgroundFillColorBaseBrush"),
        .. Keys(p => p.Surface, "SolidBackgroundFillColorTertiaryBrush", "CardBackgroundFillColorDefaultBrush",
            "ComboBoxDropDownBackground", "ContextMenuBackground", "FlyoutBackground", "ToolTipBackground", "ToolTipBackgroundBrush"),
        .. Keys(p => Fade(p.Text, 0x2A), "CardStrokeColorDefaultBrush", "ControlStrokeColorDefaultBrush",
            "ComboBoxDropDownBorderBrush", "ContextMenuBorderBrush", "FlyoutBorderBrush", "ToolTipBorderBrush"),
        .. Keys(p => Fade(p.Text, 0x12), "ControlFillColorDefaultBrush", "ButtonBackground", "ComboBoxBackground"),
        .. Keys(p => Fade(p.Text, 0x1E), "ButtonBackgroundPointerOver", "ComboBoxBackgroundPointerOver", "ComboBoxItemBackgroundSelected",
            "ComboBoxDropDownBackgroundPointerOver"),
        .. Keys(p => Fade(p.Text, 0x0C), "ButtonBackgroundPressed", "ComboBoxBackgroundPressed", "ComboBoxDropDownBackgroundPointerPressed"),
        .. Keys(p => p.Text, "TextFillColorPrimaryBrush", "ButtonForeground", "ButtonForegroundPointerOver", "ComboBoxForeground",
            "ComboBoxForegroundFocused", "ComboBoxForegroundFocusedPressed", "ComboBoxForegroundPointerOver", "ComboBoxForegroundPressed",
            "ComboBoxDropDownForeground", "ComboBoxItemForeground", "ComboBoxItemForegroundSelected", "ContextMenuForeground",
            "ToolTipForeground", "ToolTipForegroundBrush"),
        .. Keys(p => p.SubtleText, "TextFillColorSecondaryBrush", "ButtonForegroundPressed", "ComboBoxDropDownGlyphForeground",
            "ComboBoxDropDownGlyphForegroundFocused", "ComboBoxDropDownGlyphForegroundFocusedPressed"),
        .. Keys(p => Fade(p.Text, 0x60), "SliderTrackFill", "SliderTrackFillPointerOver"),
        .. Keys(p => p.Surface, "SliderOuterThumbBackground"),
        .. Keys(p => p.Accent, "AccentBrush", "AccentFillColorDefaultBrush", "AccentFillColorSecondaryBrush", "AccentFillColorTertiaryBrush",
            "SliderThumbBackground", "SliderThumbBackgroundPointerOver", "ComboBoxItemPillFillBrush", "ComboBoxBorderBrushFocused"),
        .. Keys(p => Fade(p.Accent, 0x30), "AccentTintBrush"),
        .. Keys(p => p.OnAccent, "OnAccentBrush")
    ];

    public static void Apply(Window window, AppTheme theme)
    {
        var palette = Find(theme);
        // Entries of the window itself take precedence over the merged dictionaries with the defaults
        foreach (var (key, color) in Resources)
        {
            if (palette is null)
            {
                window.Resources.Remove(key);
                continue;
            }
            var brush = new SolidColorBrush(color(palette));
            brush.Freeze();
            window.Resources[key] = brush;
        }

        // Only now: while a window is being created, WPF resets the mode whenever its resources change afterwards
#pragma warning disable WPF0001 // ThemeMode is still considered a preview in WPF
        window.ThemeMode = theme switch
        {
            AppTheme.System => ThemeMode.System,
            AppTheme.Light => ThemeMode.Light,
            AppTheme.Dark => ThemeMode.Dark,
            _ => palette is { IsDark: false } ? ThemeMode.Light : ThemeMode.Dark
        };
#pragma warning restore WPF0001
    }

    public static void ApplyToOpenWindows(AppTheme theme)
    {
        foreach (Window window in Application.Current.Windows)
            if (window is EditorWindow or SettingsWindow or ChoiceWindow)
                Apply(window, theme);
    }

    /// <summary>Accent color for everything that is drawn during a capture, outside of our own windows.</summary>
    public static Color Accent(AppTheme theme) => (Find(theme) ?? Light).Accent;

    /// <summary>Palette of a named theme, null for the built-in ones.</summary>
    private static ThemePalette? Find(AppTheme theme) => Named.FirstOrDefault(t => t.Theme == theme).Palette;

    private static IEnumerable<(string, Func<ThemePalette, Color>)> Keys(Func<ThemePalette, Color> color, params string[] keys) =>
        keys.Select(k => (k, color));

    private static Color Fade(Color color, byte alpha) => Color.FromArgb(alpha, color.R, color.G, color.B);

    private static ThemePalette Palette(bool isDark, params string[] colors)
    {
        var c = Array.ConvertAll(colors, s => (Color)ColorConverter.ConvertFromString(s));
        return new ThemePalette(isDark, c[0], c[1], c[2], c[3], c[4], c[5]);
    }
}
