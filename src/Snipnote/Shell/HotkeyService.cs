using System.Windows.Input;
using System.Windows.Interop;
using Snipnote.Settings;

namespace Snipnote.Shell;

/// <summary>Registers the configured keyboard shortcuts system-wide.</summary>
public sealed class HotkeyService : IDisposable
{
    private static readonly HotkeyAction[] Actions = Enum.GetValues<HotkeyAction>();

    private readonly AppSettings _settings;
    private readonly HwndSource _source;
    private readonly HashSet<HotkeyAction> _active = [];

    public event Action<HotkeyAction>? Pressed;

    /// <summary>Receives pressed shortcuts instead of the capture while one is being entered in the settings.</summary>
    public Action<Hotkey>? Interceptor { get; set; }

    /// <summary>First configured shortcut that another program has claimed, otherwise null.</summary>
    public Hotkey? Blocked => Actions.Where(a => !_active.Contains(a)).Select(_settings.GetHotkey).FirstOrDefault();

    public HotkeyService(AppSettings settings)
    {
        _settings = settings;
        _source = new HwndSource(new HwndSourceParameters($"{AppInfo.Name}.Hotkeys")
        {
            ParentWindow = NativeMethods.HwndMessage,
            WindowStyle = 0
        });
        _source.AddHook(OnMessage);
    }

    public bool IsActive(HotkeyAction action) => _active.Contains(action);

    /// <summary>Registers all shortcuts that are still missing. Returns true when all are active.</summary>
    public bool TryRegister()
    {
        foreach (var action in Actions)
            if (!_active.Contains(action) && Register(action))
                _active.Add(action);
        return _active.Count == Actions.Length;
    }

    /// <summary>Takes over new shortcuts into the settings. If a changed one is already claimed, everything stays as it was.</summary>
    public bool TryChange(params (HotkeyAction Action, Hotkey Hotkey)[] changes)
    {
        var changed = changes.Where(c => _settings.GetHotkey(c.Action) != c.Hotkey).ToArray();
        if (changed.Length == 0) return true;

        var old = changed.Select(c => (c.Action, _settings.GetHotkey(c.Action))).ToArray();
        Switch(changed);
        if (changed.All(c => _active.Contains(c.Action))) return true;
        Switch(old);
        return false;
    }

    // Release all of them first so that shortcuts can also be swapped with each other
    private void Switch((HotkeyAction Action, Hotkey Hotkey)[] changes)
    {
        Unregister();
        foreach (var (action, hotkey) in changes) _settings.SetHotkey(action, hotkey);
        TryRegister();
    }

    private bool Register(HotkeyAction action)
    {
        var hotkey = _settings.GetHotkey(action);
        // The values of ModifierKeys match those of Windows
        return NativeMethods.RegisterHotKey(_source.Handle, (int)action + 1,
            (uint)hotkey.Modifiers | NativeMethods.ModNoRepeat, (uint)KeyInterop.VirtualKeyFromKey(hotkey.Key));
    }

    private void Unregister()
    {
        foreach (var action in _active) NativeMethods.UnregisterHotKey(_source.Handle, (int)action + 1);
        _active.Clear();
    }

    private nint OnMessage(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg != NativeMethods.WmHotkey) return 0;
        handled = true;
        var action = (HotkeyAction)((int)wParam - 1);
        if (Interceptor is { } interceptor) interceptor(_settings.GetHotkey(action));
        else Pressed?.Invoke(action);
        return 0;
    }

    public void Dispose()
    {
        Unregister();
        _source.Dispose();
    }
}
