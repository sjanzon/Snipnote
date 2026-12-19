using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Snipnote.Editor;

public enum EditorTool
{
    Select, Rectangle, Ellipse, Line, Arrow, Pen, Text, Bubble, Number, Marker, Pixelate, Crop, Ocr, Rotate
}

/// <summary>Displays the picture and turns mouse input into changes to the document.</summary>
public sealed partial class EditorCanvas : FrameworkElement
{
    private const double MinZoom = 0.03, MaxZoom = 16;
    private const double HandleRadius = 5, HandleHitRadius = 10, HitTolerance = 5;

    private static readonly Brush AccentBrush = new SolidColorBrush(Color.FromRgb(0x4F, 0x6B, 0xFF));
    private static readonly Pen HandlePen = new(AccentBrush, 2);
    private static readonly Pen SelectionPen = new(AccentBrush, 1) { DashStyle = new DashStyle([4, 3], 0) };
    private static readonly Pen ImageBorderPen = new(new SolidColorBrush(Color.FromArgb(0x40, 0x80, 0x80, 0x80)), 1);
    private static readonly Brush Checkerboard = CreateCheckerboard();

    private enum DragKind { None, Create, Move, Handle, Pan, EditText }

    private EditorDocument? _document;
    private EditorTool _tool = EditorTool.Arrow;
    private int _selectedIndex = -1;

    private DragKind _drag;
    private readonly Dictionary<Key, EditorTool> _toolKeys = ToolLabels.CreateKeyMap();

    private Point _dragStart;      // image pixels, DIP while panning the view
    private Point _lastPoint;
    private Vector _panStart;
    private int _dragHandle;
    private Annotation? _live;     // element while dragging, not in the history yet

    private double _zoom = 1;
    private Vector _offset;
    private bool _autoFit = true;
    private bool _optionsOnTop;

    public EditorCanvas()
    {
        Focusable = true;
        FocusVisualStyle = null;
        ClipToBounds = true;
    }

    /// <summary>Side on which the fitted picture leaves room for the options bar.</summary>
    public bool OptionsOnTop
    {
        get => _optionsOnTop;
        set
        {
            if (_optionsOnTop == value) return;
            _optionsOnTop = value;
            if (_autoFit) Fit();
        }
    }

    private Thickness FitMargin => _optionsOnTop ? new(68, 68, 16, 16) : new(68, 16, 16, 68);

    public event Action? SelectionChanged;
    public event Action? ToolChanged;
    public event Action? ZoomChanged;

    /// <summary>A region in image pixels was dragged with the text recognition tool.</summary>
    public event Action<Int32Rect>? OcrRequested;

    // Related tools share a style, keyed by the first tool of each group
    private readonly Dictionary<EditorTool, AnnotationStyle> _styles = new()
    {
        [EditorTool.Arrow] = new(Color.FromRgb(0xE5, 0x48, 0x4D), 4, FillMode.None),
        [EditorTool.Text] = new(Color.FromRgb(0xE5, 0x48, 0x4D), 20, FillMode.None),
        [EditorTool.Bubble] = new(Colors.Black, 20, FillMode.None, Colors.White, Color.FromRgb(0xE5, 0x48, 0x4D)),
        [EditorTool.Number] = new(Colors.White, 20, FillMode.None, Color.FromRgb(0xE5, 0x48, 0x4D), Colors.White),
        [EditorTool.Marker] = new(Color.FromRgb(0xF9, 0xC8, 0x2B), 1, FillMode.None),
        [EditorTool.Pixelate] = new(Colors.Gray, 12, FillMode.None)
    };

    /// <summary>Sets the default color of all tools. The highlighter stays yellow because it has to be translucent.</summary>
    public void UseDefaultColor(Color color)
    {
        _styles[EditorTool.Arrow] = _styles[EditorTool.Arrow] with { Color = color };
        _styles[EditorTool.Text] = _styles[EditorTool.Text] with { Color = color };
        _styles[EditorTool.Bubble] = _styles[EditorTool.Bubble] with { Border = color };
        _styles[EditorTool.Number] = _styles[EditorTool.Number].WithBackground(color);
    }

    private static EditorTool StyleGroup(EditorTool tool) => tool switch
    {
        EditorTool.Text or EditorTool.Bubble or EditorTool.Number or EditorTool.Marker or EditorTool.Pixelate => tool,
        _ => EditorTool.Arrow
    };

    /// <summary>Tool of the selected element, otherwise the active one.</summary>
    public EditorTool ActiveTool => Selected switch
    {
        BoxAnnotation { Kind: BoxKind.Rectangle } => EditorTool.Rectangle,
        BoxAnnotation { Kind: BoxKind.Ellipse } => EditorTool.Ellipse,
        BoxAnnotation { Kind: BoxKind.Highlight } => EditorTool.Marker,
        BoxAnnotation { Kind: BoxKind.Pixelate } => EditorTool.Pixelate,
        LineAnnotation line => line.HasArrow ? EditorTool.Arrow : EditorTool.Line,
        PenAnnotation => EditorTool.Pen,
        TextAnnotation => EditorTool.Text,
        BubbleAnnotation => EditorTool.Bubble,
        NumberAnnotation => EditorTool.Number,
        _ => _tool
    };

    /// <summary>Style for new elements of the active tool.</summary>
    public AnnotationStyle CurrentStyle
    {
        get => _styles[StyleGroup(ActiveTool)];
        private set => _styles[StyleGroup(ActiveTool)] = value;
    }

    public EditorDocument Document
    {
        get => _document ?? throw new InvalidOperationException("No document loaded.");
        set
        {
            _document = value;
            _document.Changed += OnDocumentChanged;
            _imageSize = ImageSize;
            _shownState = value.State;
            InvalidateVisual();
        }
    }

    private Size _imageSize;
    private EditorState? _shownState;
    private Size ImageSize => new(Document.State.Image.PixelWidth, Document.State.Image.PixelHeight);

    private void OnDocumentChanged()
    {
        var (before, after) = (_shownState, Document.State);
        _shownState = after;
        if (_imageSize != ImageSize)
        {
            var growth = ImageSize.Width / _imageSize.Width;
            _imageSize = ImageSize;
            if (before is not null && ReferenceEquals(before.Scaling?.Base ?? before, after.Scaling?.Base ?? after))
            {
                KeepZoom(growth);
            }
            else
            {
                // Fit again after cropping, rotating or undoing either
                _autoFit = true;
                Fit();
            }
        }
        InvalidateVisual();
    }

    public EditorTool Tool
    {
        get => _tool;
        set
        {
            if (_tool == value) return;
            CancelDrag();
            FinishText();
            SetCrop(null);
            _tool = value;
            Select(-1);
            Cursor = value is EditorTool.Select or EditorTool.Rotate ? Cursors.Arrow : Cursors.Cross;
            ToolChanged?.Invoke();
        }
    }

    public Annotation? Selected =>
        _selectedIndex >= 0 && _selectedIndex < Document.State.Items.Count ? Document.State.Items[_selectedIndex] : null;

    /// <summary>1 means that one image pixel equals one screen pixel.</summary>
    public double Zoom => _zoom;

    // ---- Editing ----

    /// <summary>Changes the style of the selected element and of all future elements.</summary>
    public void ChangeStyle(Func<AnnotationStyle, AnnotationStyle> change, string key)
    {
        CurrentStyle = change(CurrentStyle);
        if (Selected is not { } selected) return;
        var style = change(selected.Style);
        if (style != selected.Style) Replace(selected with { Style = style }, $"{key}:{_selectedIndex}");
    }

    /// <summary>Shape for new speech bubbles, or that of the selected one.</summary>
    public BubbleShape BubbleShape { get; private set; }

    public BubbleTail BubbleTail { get; private set; }

    public void ChangeBubbleShape(BubbleShape shape)
    {
        // Clouds usually come with bubbles, the other shapes with the wedge. A line stays.
        var tail = (BubbleShape, shape, BubbleTail) switch
        {
            (not BubbleShape.Cloud, BubbleShape.Cloud, BubbleTail.Wedge) => BubbleTail.Dots,
            (BubbleShape.Cloud, not BubbleShape.Cloud, BubbleTail.Dots) => BubbleTail.Wedge,
            _ => BubbleTail
        };
        ChangeBubble(shape, tail);
    }

    public void ChangeBubbleTail(BubbleTail tail) => ChangeBubble(BubbleShape, tail);

    private void ChangeBubble(BubbleShape shape, BubbleTail tail)
    {
        (BubbleShape, BubbleTail) = (shape, tail);
        if (Selected is BubbleAnnotation bubble && (bubble.Shape != shape || bubble.Tail != tail))
            Replace(bubble.WithShape(shape, tail));
        else
            SelectionChanged?.Invoke();
    }

    public void DeleteSelected()
    {
        if (Selected is null || _drag != DragKind.None) return;
        var state = Document.State;
        var items = state.Items.RemoveAt(_selectedIndex);
        if (Selected is NumberAnnotation removed)
        {
            // Subsequent numbers move up
            items = [.. items.Select(i => i is NumberAnnotation n && n.Number > removed.Number ? n with { Number = n.Number - 1 } : i)];
        }
        Select(-1);
        Document.Commit(state with { Items = items });
    }

    public void Undo() => Step(Document.Undo);
    public void Redo() => Step(Document.Redo);

    private void Step(Action action)
    {
        CancelDrag();
        FinishText();
        SetCrop(null);
        Select(-1);
        action();
    }

    private void Replace(Annotation annotation, string? mergeKey = null)
    {
        var state = Document.State;
        Document.Commit(state with { Items = state.Items.SetItem(_selectedIndex, annotation) }, mergeKey);
    }

    private void Select(int index)
    {
        if (_selectedIndex == index) return;
        _selectedIndex = index;
        _document?.EndMerge();
        if (Selected is { } selected)
        {
            // Only take the fill from shapes that can have one
            CurrentStyle = selected.SupportsFill ? selected.Style : selected.Style with { Fill = CurrentStyle.Fill };
            if (selected is BubbleAnnotation bubble) (BubbleShape, BubbleTail) = (bubble.Shape, bubble.Tail);
        }
        InvalidateVisual();
        SelectionChanged?.Invoke();
    }

    // ---- Mouse actions, positions in DIP relative to the canvas ----

    public void BeginDrag(Point view)
    {
        CancelDrag();
        // Rotating is done with the options only
        if (_tool == EditorTool.Rotate) return;
        var point = ToImage(view);
        _dragStart = _lastPoint = point;

        if (HandleAt(view) is var handle and >= 0)
        {
            _dragHandle = handle;
            _drag = DragKind.Handle;
            return;
        }

        if (_tool == EditorTool.Crop)
        {
            if (_crop?.Box.Contains(point) == true)
            {
                _drag = DragKind.Move;
                return;
            }
            SetCrop(null);
        }

        if (_tool == EditorTool.Select)
        {
            var hit = ItemAt(view);
            Select(hit);
            if (hit >= 0) _drag = DragKind.Move;
            return;
        }

        // Clicking existing text with the text tool edits it
        if (_tool is EditorTool.Text or EditorTool.Bubble && ItemAt(view) is var index and >= 0
            && Document.State.Items[index] is TextualAnnotation)
        {
            Select(index);
            _drag = DragKind.EditText;
            return;
        }

        Select(-1);
        _drag = DragKind.Create;
        _live = CreateAnnotation(point);
        InvalidateVisual();
    }

    public void ContinueDrag(Point view, bool constrain)
    {
        var point = ToImage(view);
        switch (_drag)
        {
            case DragKind.Pan:
                _offset = _panStart + (view - _dragStart);
                ClampOffset();
                break;
            case DragKind.Move when Target is { } selected:
                _live = selected.MoveBy(point - _dragStart);
                break;
            case DragKind.Handle when Target is { } selected:
                _live = selected.MoveHandle(_dragHandle, point, constrain);
                break;
            case DragKind.Create:
                _live = _live switch
                {
                    BoxAnnotation box => box with { Box = BoxAnnotation.BoxBetween(_dragStart, point, constrain) },
                    LineAnnotation line => line with { End = constrain ? LineAnnotation.Snap(line.Start, point) : point },
                    PenAnnotation pen when (point - pen.Points[^1]).Length >= 2 / Scale => pen with { Points = pen.Points.Add(point) },
                    TextAnnotation text => text.MoveBy(point - _lastPoint),
                    BubbleAnnotation bubble => bubble.CenterAt(point),
                    NumberAnnotation number => number with { Center = point },
                    _ => _live
                };
                break;
            default:
                return;
        }
        // A moved element should be fully visible, even if it was cut off before
        if (_live is { IsClipped: true } && _live != Selected) _live = _live with { IsClipped = false };
        _lastPoint = point;
        InvalidateVisual();
    }

    public void EndDrag()
    {
        var (kind, live) = (_drag, _live);
        _drag = DragKind.None;
        _live = null;

        if (kind == DragKind.EditText && Selected is TextualAnnotation text)
        {
            BeginTextEdit(text, _selectedIndex);
            return;
        }

        if (_tool == EditorTool.Crop)
        {
            if (kind is DragKind.Create or DragKind.Move or DragKind.Handle && live is BoxAnnotation { IsLargeEnough: true } crop)
                SetCrop(crop);
        }
        else if (_tool == EditorTool.Ocr)
        {
            if (kind == DragKind.Create && live is BoxAnnotation { IsLargeEnough: true } marked
                && Rect.Intersect(marked.Box, ToRect(Document.State.Area)) is { IsEmpty: false, Width: >= 1, Height: >= 1 } box)
                OcrRequested?.Invoke(new Int32Rect((int)box.X, (int)box.Y, (int)box.Width, (int)box.Height));
        }
        else if (kind == DragKind.Create && live is TextualAnnotation created)
        {
            BeginTextEdit(created, -1);
            return;
        }
        else if (live is { IsLargeEnough: true })
        {
            var state = Document.State;
            if (kind == DragKind.Create)
            {
                Document.Commit(state with { Items = state.Items.Add(live) });
                // A freehand stroke is usually followed by another one right away
                if (live is not PenAnnotation) Select(state.Items.Count);
            }
            else if (live != Selected)
            {
                Replace(live);
            }
        }
        InvalidateVisual();
    }

    public void CancelDrag()
    {
        _drag = DragKind.None;
        _live = null;
        InvalidateVisual();
    }

    private Annotation CreateAnnotation(Point point) => _tool switch
    {
        EditorTool.Rectangle => new BoxAnnotation(CurrentStyle, BoxKind.Rectangle, new Rect(point, point)),
        EditorTool.Ellipse => new BoxAnnotation(CurrentStyle, BoxKind.Ellipse, new Rect(point, point)),
        EditorTool.Line => new LineAnnotation(CurrentStyle, point, point, false),
        EditorTool.Arrow => new LineAnnotation(CurrentStyle, point, point, true),
        EditorTool.Marker => new BoxAnnotation(CurrentStyle, BoxKind.Highlight, new Rect(point, point)),
        EditorTool.Pixelate => new BoxAnnotation(CurrentStyle, BoxKind.Pixelate, new Rect(point, point)),
        EditorTool.Crop or EditorTool.Ocr => new BoxAnnotation(CurrentStyle, BoxKind.Rectangle, new Rect(point, point)),
        // The click hits the middle of the first line
        EditorTool.Text => new TextAnnotation(CurrentStyle, point - new Vector(0, CurrentStyle.Size * 0.66), ""),
        // Dragging away from the target: the tip stays at the start point. Without dragging, the bubble sits diagonally above it.
        EditorTool.Bubble => new BubbleAnnotation(CurrentStyle, BubbleShape, BubbleTail, point, point, "")
            .CenterAt(point + new Vector(CurrentStyle.Size * 3, -CurrentStyle.Size * 3)),
        EditorTool.Number => new NumberAnnotation(CurrentStyle, point,
            Document.State.Items.OfType<NumberAnnotation>().Select(n => n.Number).DefaultIfEmpty().Max() + 1),
        _ => new PenAnnotation(CurrentStyle, [point])
    };

    /// <summary>Element that handles and moving refer to.</summary>
    private Annotation? Target => _tool == EditorTool.Crop ? _crop : Selected;

    private int HandleAt(Point view)
    {
        if (Target is not { } selected) return -1;
        var handles = selected.Handles;
        var best = -1;
        var bestDistance = HandleHitRadius;
        for (var i = 0; i < handles.Count; i++)
        {
            var distance = (ToView(handles[i]) - view).Length;
            if (distance > bestDistance) continue;
            best = i;
            bestDistance = distance;
        }
        return best;
    }

    private int ItemAt(Point view)
    {
        var point = ToImage(view);
        // A selected shape can also be grabbed by its empty interior
        if (Selected is BoxAnnotation box && box.Bounds.Contains(point)) return _selectedIndex;

        var items = Document.State.Items;
        for (var i = items.Count - 1; i >= 0; i--)
            if (items[i].HitTest(point, HitTolerance / Scale))
                return i;
        return -1;
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        if (_textBox is not null)
        {
            // The first click outside only ends the input
            FinishText();
            Focus();
            return;
        }
        Focus();
        if (_drag != DragKind.None) return;
        var view = e.GetPosition(this);
        if (e is { ChangedButton: MouseButton.Left, ClickCount: 2 } && HandleDoubleClick(view)) return;
        if (e.ChangedButton == MouseButton.Left)
        {
            BeginDrag(view);
        }
        else if (e.ChangedButton == MouseButton.Middle)
        {
            _drag = DragKind.Pan;
            _dragStart = view;
            _panStart = _offset;
            _autoFit = false;
        }
        if (_drag != DragKind.None) CaptureMouse();
    }

    private bool HandleDoubleClick(Point view)
    {
        if (_tool == EditorTool.Crop && _crop?.Box.Contains(ToImage(view)) == true)
        {
            ApplyCrop();
            return true;
        }
        if (_tool == EditorTool.Select && ItemAt(view) is var index and >= 0
            && Document.State.Items[index] is TextualAnnotation text)
        {
            BeginTextEdit(text, index);
            return true;
        }
        return false;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var view = e.GetPosition(this);
        if (_drag == DragKind.None) UpdateCursor(view);
        else ContinueDrag(view, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
    }

    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.ChangedButton != (_drag == DragKind.Pan ? MouseButton.Middle : MouseButton.Left)) return;
        EndDrag();
        ReleaseMouseCapture();
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (_drag != DragKind.None) CancelDrag();
    }

    private void UpdateCursor(Point view)
    {
        var handle = HandleAt(view);
        if (handle >= 0)
        {
            Cursor = Target is not BoxAnnotation ? Cursors.SizeAll : (handle % 4) switch
            {
                0 => Cursors.SizeNWSE,
                1 => Cursors.SizeNS,
                2 => Cursors.SizeNESW,
                _ => Cursors.SizeWE
            };
        }
        else if (_tool == EditorTool.Rotate) Cursor = Cursors.Arrow;
        else if (_tool == EditorTool.Text) Cursor = Cursors.IBeam;
        else if (_crop?.Box.Contains(ToImage(view)) == true) Cursor = Cursors.SizeAll;
        else if (_tool != EditorTool.Select) Cursor = Cursors.Cross;
        else Cursor = ItemAt(view) >= 0 ? Cursors.SizeAll : Cursors.Arrow;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (ConstrainDrag(e, true)) return;
        // Keys from the input field are text, not shortcuts
        if (_textBox is not null) return;
        var shift = Keyboard.Modifiers == ModifierKeys.Shift;
        if (Keyboard.Modifiers != ModifierKeys.None && !shift) return;

        var step = shift ? 10 : 1;
        e.Handled = true;
        switch (e.Key)
        {
            case Key.Delete: DeleteSelected(); break;
            case Key.Escape: Escape(); break;
            case Key.Left: Nudge(-step, 0); break;
            case Key.Right: Nudge(step, 0); break;
            case Key.Up: Nudge(0, -step); break;
            case Key.Down: Nudge(0, step); break;
            case var key when !shift && _toolKeys.TryGetValue(key, out var tool): Tool = tool; break;
            case Key.Enter when _drag == DragKind.None && HasCrop: ApplyCrop(); break;
            case Key.Enter or Key.F2 when _drag == DragKind.None && Selected is TextualAnnotation text:
                BeginTextEdit(text, _selectedIndex);
                break;
            default: e.Handled = false; break;
        }
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        ConstrainDrag(e, false);
    }

    /// <summary>Pressing or releasing Shift changes the shape right away, not only with the next mouse movement.</summary>
    private bool ConstrainDrag(KeyEventArgs e, bool constrain)
    {
        if (e.Key is not (Key.LeftShift or Key.RightShift) || _drag is not (DragKind.Create or DragKind.Handle)) return false;
        ContinueDrag(ToView(_lastPoint), constrain);
        return e.Handled = true;
    }

    private void Escape()
    {
        if (_drag != DragKind.None)
        {
            CancelDrag();
            ReleaseMouseCapture();
        }
        else if (HasCrop) SetCrop(null);
        else if (Selected is not null) Select(-1);
        else Tool = EditorTool.Select;
    }

    private void Nudge(double x, double y)
    {
        if (Selected is { } selected && _drag == DragKind.None)
            Replace(selected.MoveBy(new Vector(x, y)) with { IsClipped = false }, $"move:{_selectedIndex}");
    }

    // ---- View ----

    private double Dpi => VisualTreeHelper.GetDpi(this).DpiScaleX;
    private double Scale => _zoom / Dpi;

    public Point ToView(Point image) => new(image.X * Scale + _offset.X, image.Y * Scale + _offset.Y);
    public Point ToImage(Point view) => new((view.X - _offset.X) / Scale, (view.Y - _offset.Y) / Scale);

    public void ZoomBy(double factor) => ZoomAt(new Point(ActualWidth / 2, ActualHeight / 2), _zoom * factor);

    /// <summary>Switches between original size and fitted view.</summary>
    public void ToggleFit()
    {
        if (_autoFit && Math.Abs(_zoom - 1) > 0.001)
        {
            ZoomAt(new Point(ActualWidth / 2, ActualHeight / 2), 1);
            return;
        }
        _autoFit = true;
        Fit();
    }

    private void ZoomAt(Point view, double zoom)
    {
        var anchor = ToImage(view);
        _autoFit = false;
        _zoom = Math.Clamp(zoom, MinZoom, MaxZoom);
        // Snap to 100% when passing it
        if (Math.Abs(_zoom - 1) < 0.04) _zoom = 1;
        _offset = new Vector(view.X - anchor.X * Scale, view.Y - anchor.Y * Scale);
        ClampOffset();
        InvalidateVisual();
        ZoomChanged?.Invoke();
    }

    private void Fit()
    {
        if (_document is null || ActualWidth <= 0) return;
        var area = Document.State.Area;
        var width = Math.Max(50, ActualWidth - FitMargin.Left - FitMargin.Right);
        var height = Math.Max(50, ActualHeight - FitMargin.Top - FitMargin.Bottom);
        _zoom = Math.Clamp(Math.Min(width / area.Width, height / area.Height) * Dpi, MinZoom, 1);
        _offset = new Vector(
            FitMargin.Left + (width - area.Width * Scale) / 2 - area.X * Scale,
            FitMargin.Top + (height - area.Height * Scale) / 2 - area.Y * Scale);
        ClampOffset();
        InvalidateVisual();
        ZoomChanged?.Invoke();
    }

    /// <summary>Shows a scaled picture at the same zoom. Fitting it again would hide that its size changed.</summary>
    private void KeepZoom(double growth)
    {
        _autoFit = false;
        var center = new Vector((FitMargin.Left + ActualWidth - FitMargin.Right) / 2, (FitMargin.Top + ActualHeight - FitMargin.Bottom) / 2);
        _offset = center + (_offset - center) * growth;
        ClampOffset();
        InvalidateVisual();
    }

    /// <summary>Keeps part of the picture visible and rounds to whole screen pixels.</summary>
    private void ClampOffset()
    {
        const double visible = 80;
        var area = Document.State.Area;
        var dpi = Dpi;
        double Clamp(double offset, double start, double size, double view) =>
            Math.Round((Math.Clamp(offset + start, Math.Min(0, visible - size), Math.Max(0, view - visible)) - start) * dpi) / dpi;
        _offset = new Vector(
            Clamp(_offset.X, area.X * Scale, area.Width * Scale, ActualWidth),
            Clamp(_offset.Y, area.Y * Scale, area.Height * Scale, ActualHeight));
        LayoutTextBox();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo info)
    {
        base.OnRenderSizeChanged(info);
        if (_autoFit) Fit();
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        if (_autoFit) Fit();
        InvalidateVisual();
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (_drag != DragKind.None) return;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            ZoomAt(e.GetPosition(this), _zoom * Math.Pow(1.2, e.Delta / 120.0));
            return;
        }
        _autoFit = false;
        _offset += Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? new Vector(e.Delta / 2.0, 0) : new Vector(0, e.Delta / 2.0);
        ClampOffset();
        InvalidateVisual();
    }

    // ---- Drawing ----

    protected override void OnRender(DrawingContext dc)
    {
        // Transparent area so that mouse events arrive everywhere
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        if (_document is null) return;

        var state = LiveState();
        RenderOptions.SetBitmapScalingMode(this, _zoom >= 1 ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);

        var pixels = ToRect(state.Area);
        var area = new Rect(ToView(pixels.TopLeft), ToView(pixels.BottomRight));
        if (state.HasTransparency) dc.DrawRectangle(Checkerboard, null, area);

        dc.PushTransform(new MatrixTransform(Scale, 0, 0, Scale, _offset.X, _offset.Y));
        EditorRenderer.Draw(dc, state, _editing);
        dc.Pop();

        area.Inflate(0.5, 0.5);
        dc.DrawRectangle(null, ImageBorderPen, area);

        if (_tool == EditorTool.Crop)
        {
            if ((_live as BoxAnnotation ?? _crop) is { } crop) DrawCrop(dc, crop, area);
            return;
        }
        if (_tool == EditorTool.Ocr)
        {
            if (_live is BoxAnnotation marked) DrawCrop(dc, marked, area);
            return;
        }
        if (_editing is null && _drag != DragKind.Create && (_live ?? Selected) is { } selected) DrawSelection(dc, selected);
    }

    private static Rect ToRect(Int32Rect rect) => new(rect.X, rect.Y, rect.Width, rect.Height);

    private EditorState LiveState()
    {
        var state = Document.State;
        if (_editing is not null)
        {
            return state with
            {
                Items = _editIndex < 0 ? state.Items.Add(_editing) : state.Items.SetItem(_editIndex, _editing)
            };
        }
        if (_live is null || _tool is EditorTool.Crop or EditorTool.Ocr) return state;
        return state with
        {
            Items = _drag == DragKind.Create ? state.Items.Add(_live) : state.Items.SetItem(_selectedIndex, _live)
        };
    }

    private void DrawSelection(DrawingContext dc, Annotation annotation)
    {
        if (annotation is not LineAnnotation)
        {
            var bounds = annotation.Bounds;
            dc.DrawRectangle(null, SelectionPen, new Rect(ToView(bounds.TopLeft), ToView(bounds.BottomRight)));
        }
        foreach (var handle in annotation.Handles)
            dc.DrawEllipse(Brushes.White, HandlePen, ToView(handle), HandleRadius, HandleRadius);
    }

    private static Brush CreateCheckerboard()
    {
        var drawing = new DrawingGroup();
        drawing.Children.Add(new GeometryDrawing(Brushes.White, null, new RectangleGeometry(new Rect(0, 0, 16, 16))));
        drawing.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromRgb(0xD8, 0xD8, 0xDC)), null,
            new GeometryGroup { Children = { new RectangleGeometry(new Rect(0, 0, 8, 8)), new RectangleGeometry(new Rect(8, 8, 8, 8)) } }));
        var brush = new DrawingBrush(drawing)
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, 16, 16),
            ViewportUnits = BrushMappingMode.Absolute
        };
        brush.Freeze();
        return brush;
    }
}
