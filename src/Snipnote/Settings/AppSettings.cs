using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Media;
using Snipnote.Editor;

namespace Snipnote.Settings;

public enum AppTheme
{
    System, Light, Dark,
    Nord, Dracula, OneDark, TokyoNight, Gruvbox, CatppuccinMocha, SolarizedDark, CatppuccinLatte, SolarizedLight
}

public enum AppLanguage { System, German, English }

/// <summary>What happens to a new capture.</summary>
public enum AfterCapture { Editor, EditorAndCopy, Copy, Ask }

/// <summary>User settings, stored in %AppData%\Snipnote\settings.json.</summary>
public sealed class AppSettings
{
    public const int MinMagnifierSize = 120, MaxMagnifierSize = 400;
    public const int MinMagnifierZoom = 2, MaxMagnifierZoom = 16;

    public const int MinJpegQuality = 50, MaxJpegQuality = 100, DefaultJpegQuality = 92;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(), new HexColorConverter() }
    };

    /// <summary>Selectable delays for the delayed capture, in seconds.</summary>
    public static readonly int[] CaptureDelays = [3, 5, 10];

    public AppTheme Theme { get; set; }

    public AppLanguage Language { get; set; }

    public Hotkey CaptureHotkey { get; set; } = Hotkey.DefaultCapture;

    public Hotkey RepeatHotkey { get; set; } = Hotkey.DefaultRepeat;

    public Hotkey DelayedHotkey { get; set; } = Hotkey.DefaultDelayed;

    public Hotkey ScreenHotkey { get; set; } = Hotkey.DefaultScreen;

    public Hotkey AppendHotkey { get; set; } = Hotkey.DefaultAppend;

    public bool CaptureCursor { get; set; }

    public AfterCapture AfterCapture { get; set; }

    /// <summary>Switch in files up to version 1.0.0. It is only read, so it disappears with the next save.</summary>
    public bool CopyOnCapture
    {
        set
        {
            if (value) AfterCapture = AfterCapture.EditorAndCopy;
        }
    }

    public int CaptureDelay { get; set; } = CaptureDelays[0];

    /// <summary>Tool the editor opens with.</summary>
    public EditorTool DefaultTool { get; set; } = EditorTool.Arrow;

    public Color DefaultColor { get; set; } = Color.FromRgb(0xE5, 0x48, 0x4D);

    /// <summary>Shows the bar with color, size and other options above the picture instead of below.</summary>
    public bool OptionsBarOnTop { get; set; }

    public bool CloseAfterCopy { get; set; }

    public bool CloseAfterSave { get; set; }

    /// <summary>Suggests JPG instead of PNG when saving.</summary>
    public bool SaveAsJpeg { get; set; }

    public int JpegQuality { get; set; } = DefaultJpegQuality;

    /// <summary>Approximate edge length in DIP, rounded to whole image pixels.</summary>
    public int MagnifierSize { get; set; } = 220;

    public int MagnifierZoom { get; set; } = 6;

    public bool ShowMagnifierCrosshair { get; set; } = true;

    /// <summary>Lines across the whole screen while selecting a region.</summary>
    public bool ShowScreenCrosshair { get; set; }

    /// <summary>Folder that was last saved to.</summary>
    public string? LastSaveFolder { get; set; }

    private static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppInfo.Name, "settings.json");

    /// <summary>Loads the settings; missing or broken files yield the defaults.</summary>
    public static AppSettings Load(string? path = null)
    {
        AppSettings settings;
        try
        {
            settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path ?? DefaultPath), JsonOptions) ?? new AppSettings();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            settings = new AppSettings();
        }

        settings.MagnifierSize = Math.Clamp(settings.MagnifierSize, MinMagnifierSize, MaxMagnifierSize);
        settings.MagnifierZoom = Math.Clamp(settings.MagnifierZoom, MinMagnifierZoom, MaxMagnifierZoom);
        settings.JpegQuality = Math.Clamp(settings.JpegQuality, MinJpegQuality, MaxJpegQuality);
        if (!Enum.IsDefined(settings.Theme)) settings.Theme = AppTheme.System;
        if (!Enum.IsDefined(settings.Language)) settings.Language = AppLanguage.System;
        if (!Enum.IsDefined(settings.AfterCapture)) settings.AfterCapture = AfterCapture.Editor;
        if (!CaptureDelays.Contains(settings.CaptureDelay)) settings.CaptureDelay = CaptureDelays[0];
        if (!Enum.IsDefined(settings.DefaultTool) || settings.DefaultTool is EditorTool.Crop or EditorTool.Rotate or EditorTool.Ocr)
            settings.DefaultTool = EditorTool.Arrow;
        if (settings.CaptureHotkey is not { IsAllowed: true } || settings.RepeatHotkey is not { IsAllowed: true }
            || settings.CaptureHotkey == settings.RepeatHotkey)
            (settings.CaptureHotkey, settings.RepeatHotkey) = (Hotkey.DefaultCapture, Hotkey.DefaultRepeat);
        // Older files lack these shortcuts, and the default may already be in use for something else
        foreach (var action in new[] { HotkeyAction.Delayed, HotkeyAction.Screen, HotkeyAction.Append })
            if (settings.GetHotkey(action) is not { IsAllowed: true } hotkey || IsTaken(action, hotkey))
                settings.SetHotkey(action, Enum.GetValues<HotkeyAction>().Reverse().Select(DefaultHotkey)
                    .Prepend(DefaultHotkey(action)).First(h => !IsTaken(action, h)));
        return settings;

        bool IsTaken(HotkeyAction action, Hotkey hotkey) =>
            Enum.GetValues<HotkeyAction>().Any(other => other != action && settings.GetHotkey(other) == hotkey);
    }

    private static Hotkey DefaultHotkey(HotkeyAction action) => new AppSettings().GetHotkey(action);

    public Hotkey GetHotkey(HotkeyAction action) => action switch
    {
        HotkeyAction.Capture => CaptureHotkey,
        HotkeyAction.Repeat => RepeatHotkey,
        HotkeyAction.Delayed => DelayedHotkey,
        HotkeyAction.Screen => ScreenHotkey,
        _ => AppendHotkey
    };

    public void SetHotkey(HotkeyAction action, Hotkey hotkey)
    {
        if (action == HotkeyAction.Capture) CaptureHotkey = hotkey;
        else if (action == HotkeyAction.Repeat) RepeatHotkey = hotkey;
        else if (action == HotkeyAction.Delayed) DelayedHotkey = hotkey;
        else if (action == HotkeyAction.Screen) ScreenHotkey = hotkey;
        else AppendHotkey = hotkey;
    }

    public bool TrySave(string? path = null)
    {
        path ??= DefaultPath;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(this, JsonOptions));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Stores colors in readable form as #AARRGGBB.</summary>
    private sealed class HexColorConverter : JsonConverter<Color>
    {
        public override Color Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        {
            try
            {
                return (Color)ColorConverter.ConvertFromString(reader.GetString() ?? "");
            }
            catch (Exception e) when (e is FormatException or InvalidOperationException)
            {
                throw new JsonException("Invalid color", e);
            }
        }

        public override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
