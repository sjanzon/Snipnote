using System.Text.Json.Serialization;
using System.Windows.Input;
using Snipnote.Shared;

namespace Snipnote.Settings;

public enum HotkeyAction { Capture, Repeat, Delayed, Screen, Append }

/// <summary>System-wide keyboard shortcut.</summary>
public sealed record Hotkey(ModifierKeys Modifiers, Key Key)
{
    public static readonly Hotkey DefaultCapture = new(ModifierKeys.None, Key.Snapshot);
    public static readonly Hotkey DefaultRepeat = new(ModifierKeys.Shift, Key.Snapshot);

    public static readonly Hotkey DefaultDelayed = new(ModifierKeys.Control, Key.Snapshot);

    public static readonly Hotkey DefaultScreen = new(ModifierKeys.Control | ModifierKeys.Shift, Key.Snapshot);

    public static readonly Hotkey DefaultAppend = new(ModifierKeys.Control | ModifierKeys.Alt, Key.Snapshot);

    /// <summary>Whether the key can be claimed without side effects on typing and on other programs.</summary>
    /// <remarks>Ctrl alone would hit shortcuts like Ctrl+C. Ctrl+Alt is AltGr on German keyboards and so, for example, the @ sign.</remarks>
    [JsonIgnore]
    public bool IsAllowed
    {
        get
        {
            if (Name is null || (Modifiers & ~(ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift)) != 0) return false;
            if (this is { Key: Key.F4, Modifiers: ModifierKeys.Alt }) return false;
            return Key is Key.Snapshot or Key.Pause or Key.Scroll or (>= Key.F1 and <= Key.F24)
                   || (Modifiers.HasFlag(ModifierKeys.Shift) && Modifiers != ModifierKeys.Shift);
        }
    }

    /// <summary>Name of the key in the current language, null for unsupported keys.</summary>
    private string? Name => Key switch
    {
        Key.Snapshot => Strings.KeyPrintScreen,
        Key.Pause => "Pause",
        Key.Scroll => Strings.KeyScrollLock,
        Key.Insert => Strings.KeyInsert,
        Key.Home => Strings.KeyHome,
        Key.End => Strings.KeyEnd,
        Key.PageUp => Strings.KeyPageUp,
        Key.PageDown => Strings.KeyPageDown,
        >= Key.F1 and <= Key.F24 => Key.ToString(),
        >= Key.A and <= Key.Z => Key.ToString(),
        >= Key.D0 and <= Key.D9 => ((int)(Key - Key.D0)).ToString(),
        _ => null
    };

    public static string Describe(ModifierKeys modifiers) =>
        (modifiers.HasFlag(ModifierKeys.Control) ? Strings.KeyControl + "+" : "")
        + (modifiers.HasFlag(ModifierKeys.Alt) ? "Alt+" : "")
        + (modifiers.HasFlag(ModifierKeys.Shift) ? Strings.KeyShift + "+" : "");

    public override string ToString() => Describe(Modifiers) + (Name ?? Key.ToString());
}
