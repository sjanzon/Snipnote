using System.Collections.Immutable;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Snipnote.Editor;

/// <param name="Base">State before the rotation, still with its elements.</param>
/// <param name="Flat">Picture of that state including the elements.</param>
/// <param name="Angle">Clockwise angle in degrees.</param>
public sealed record FreeRotation(EditorState Base, BitmapSource Flat, double Angle);

/// <param name="Base">State before scaling.</param>
/// <param name="Factor">Factor relative to that state.</param>
/// <param name="Items">Scaled elements, to notice whether they were changed afterwards.</param>
public sealed record Scaling(EditorState Base, double Factor, ImmutableList<Annotation> Items);

/// <summary>Complete, immutable editing state.</summary>
public sealed record EditorState(BitmapSource Image, ImmutableList<Annotation> Items)
{
    /// <summary>Most recently appended capture, otherwise the first one. Null once the picture has been cropped or rotated.</summary>
    public BitmapSource? LastCapture { get; init; }

    /// <summary>How the picture came about if it was rotated freely.</summary>
    public FreeRotation? Rotation { get; init; }

    /// <summary>The rotation that can still be adjusted. New elements end that, they would get lost otherwise.</summary>
    public FreeRotation? ActiveRotation => Items.IsEmpty ? Rotation : null;

    /// <summary>How the picture came about if it was scaled.</summary>
    public Scaling? Scaling { get; init; }

    /// <summary>The scaling that can still be adjusted. Any change to the elements ends that, it would get lost otherwise.</summary>
    public Scaling? ActiveScaling => ReferenceEquals(Items, Scaling?.Items) ? Scaling : null;

    /// <summary>Area of the finished picture. It grows with elements that extend beyond the screenshot.</summary>
    public Int32Rect Area => CanvasArea.Of(this);

    /// <summary>Whether the finished picture can contain transparent spots.</summary>
    public bool HasTransparency =>
        Image.Format == PixelFormats.Pbgra32 || Items.Any(i => i.EraseArea is not null)
        || Area != new Int32Rect(0, 0, Image.PixelWidth, Image.PixelHeight);
}

/// <summary>Current state with the history for undo and redo.</summary>
public sealed class EditorDocument(BitmapSource image)
{
    private readonly Stack<EditorState> _undo = new();
    private readonly Stack<EditorState> _redo = new();
    private string? _lastKey;

    public EditorState State { get; private set; } = new(image, []) { LastCapture = image };
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public event Action? Changed;

    /// <param name="state">The new state.</param>
    /// <param name="mergeKey">Consecutive changes with the same key, for example from a slider,
    /// result in a single step in the history.</param>
    public void Commit(EditorState state, string? mergeKey = null)
    {
        if (mergeKey is null || mergeKey != _lastKey) _undo.Push(State);
        _lastKey = mergeKey;
        _redo.Clear();
        State = state;
        Changed?.Invoke();
    }

    /// <summary>The next change gets its own step in the history.</summary>
    public void EndMerge() => _lastKey = null;

    public void Undo() => Step(_undo, _redo);
    public void Redo() => Step(_redo, _undo);

    private void Step(Stack<EditorState> from, Stack<EditorState> to)
    {
        if (from.Count == 0) return;
        to.Push(State);
        State = from.Pop();
        _lastKey = null;
        Changed?.Invoke();
    }
}
