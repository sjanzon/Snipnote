using System.Windows;
using Snipnote.Editor;
using Snipnote.Settings;
using Snipnote.Shared;

namespace Snipnote.Capture;

public sealed class CaptureController(AppSettings settings)
{
    private Int32Rect? _lastRegion;
    private bool _isSelecting;
    private EditorWindow? _target;   // most recently used editor, captures are appended to it

    /// <summary>One of the editors asks for the settings window.</summary>
    public event Action? SettingsRequested;

    public void StartSelection()
    {
        if (_isSelecting) return;
        _isSelecting = true;
        try
        {
            var windows = WindowFinder.GetVisibleWindows();
            var snapshot = ScreenSnapshot.Take(settings.CaptureCursor);
            var overlay = new SelectionOverlay(snapshot, windows, settings);
            overlay.ShowDialog();
            if (overlay.SelectedRegion is { } region) Open(snapshot, region);
        }
        finally
        {
            _isSelecting = false;
        }
    }

    public void RepeatLastRegion()
    {
        if (_isSelecting) return;
        if (_lastRegion is not { } region || !Open(ScreenSnapshot.Take(settings.CaptureCursor), region))
            StartSelection();
    }

    /// <summary>Captures the monitor with the mouse. The last region is kept for repeating.</summary>
    public void CaptureScreen()
    {
        if (_isSelecting) return;
        var b = System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position).Bounds;
        Open(ScreenSnapshot.Take(settings.CaptureCursor), new Int32Rect(b.X, b.Y, b.Width, b.Height), remember: false);
    }

    /// <summary>Captures the spot of the last screenshot again and appends whatever scrolling has revealed.</summary>
    public void Append()
    {
        if (_isSelecting) return;
        if (_target is not { CaptureRegion: { } region } editor)
        {
            NoticeWindow.Show(Strings.AppendNothingCaptured);
            return;
        }
        // Otherwise the editor itself would be in the picture
        if (Application.Current.Windows.OfType<Window>().Any(w => w.IsActive))
        {
            NoticeWindow.Show(Strings.AppendOwnWindowActive);
            return;
        }

        // Without the mouse pointer, it would show up in every section. The editor stays in the background so that you can keep scrolling.
        if (ScreenSnapshot.Take().Crop(region) is not { } image) return;
        var outcome = editor.Append(image);
        NoticeWindow.Show(outcome switch
        {
            StitchOutcome.Joined => Strings.AppendJoined,
            StitchOutcome.Uncertain => Strings.AppendUncertain,
            StitchOutcome.Appended => Strings.AppendNoOverlap,
            StitchOutcome.Unchanged => Strings.AppendUnchanged,
            StitchOutcome.TooLarge => Strings.AppendTooLarge,
            _ => Strings.AppendNotPossible
        });
        if (settings.CopyOnCapture && outcome is (StitchOutcome.Joined or StitchOutcome.Uncertain or StitchOutcome.Appended))
            editor.CopyCapture();
    }

    private bool Open(ScreenSnapshot snapshot, Int32Rect region, bool remember = true)
    {
        if (snapshot.Crop(region) is not { } image) return false;
        if (remember) _lastRegion = region;
        var editor = new EditorWindow(image, settings) { CaptureRegion = region };
        _target = editor;
        editor.Activated += (_, _) => _target = editor;
        editor.SettingsRequested += () => SettingsRequested?.Invoke();
        editor.Closed += (_, _) =>
        {
            if (_target == editor) _target = null;
        };
        editor.Show();
        editor.Activate();
        if (settings.CopyOnCapture) editor.CopyCapture();
        return true;
    }
}
