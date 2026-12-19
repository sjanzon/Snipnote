using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Snipnote.Editor;

/// <summary>Cropping, scaling, rotating and mirroring.</summary>
public sealed partial class EditorCanvas
{
    private static readonly Brush CropDimBrush = new SolidColorBrush(Color.FromArgb(0x90, 0, 0, 0));

    // The crop uses the handles of a rectangle but is not part of the document
    private BoxAnnotation? _crop;

    public event Action? CropChanged;

    public bool HasCrop => _crop is not null;

    public void ApplyCrop()
    {
        if (_crop is not { } crop) return;
        var region = new Int32Rect((int)crop.Box.X, (int)crop.Box.Y, (int)crop.Box.Width, (int)crop.Box.Height);
        SetCrop(null);
        Document.Commit(ImageTransforms.Crop(Document.State, region));
        Tool = EditorTool.Select;
    }

    /// <summary>Factor of the current scaling, 1 without one.</summary>
    public double ScaleFactor => Document.State.ActiveScaling?.Factor ?? 1;

    /// <summary>Scales relative to the size before scaling. Successive changes result in a single step in the history.</summary>
    public void ScaleImage(double factor)
    {
        if (factor == ScaleFactor) return;
        CancelDrag();
        SetCrop(null);
        Select(-1);
        var state = ImageTransforms.Scale(Document.State, factor);
        if (!ReferenceEquals(state, Document.State)) Document.Commit(state, "scale");
    }

    /// <summary>Angle of the free rotation in degrees, 0 without one.</summary>
    public double RotationAngle => Document.State.ActiveRotation?.Angle ?? 0;

    public void Rotate(bool clockwise) => RotateQuarters(clockwise ? 1 : 3);

    /// <summary>Rotates the picture clockwise in steps of 90 degrees.</summary>
    public void RotateQuarters(int quarters)
    {
        CancelDrag();
        FinishText();
        SetCrop(null);
        Select(-1);
        Document.Commit(ImageTransforms.Rotate(Document.State, quarters));
    }

    /// <summary>Mirrors the picture left to right or top to bottom.</summary>
    public void Flip(bool horizontal)
    {
        CancelDrag();
        FinishText();
        SetCrop(null);
        Select(-1);
        Document.Commit(ImageTransforms.Flip(Document.State, horizontal));
    }

    /// <summary>Sets the free rotation. Slider movements result in a single step in the history.</summary>
    public void RotateFreely(double angle)
    {
        if (angle == RotationAngle) return;
        CancelDrag();
        Select(-1);
        Document.Commit(ImageTransforms.RotateFreely(Document.State, angle), "rotate");
    }

    /// <summary>Appends another capture of the same region at the bottom.</summary>
    public StitchOutcome Append(BitmapSource capture)
    {
        CancelDrag();
        FinishText();
        SetCrop(null);
        var (state, outcome) = Stitcher.Append(Document.State, capture);
        if (ReferenceEquals(state, Document.State)) return outcome;
        Select(-1);
        Document.Commit(state);
        return outcome;
    }

    private void SetCrop(BoxAnnotation? crop)
    {
        if (crop is not null)
        {
            var box = Rect.Intersect(crop.Box, ToRect(Document.State.Area));
            crop = box.IsEmpty || box.Width < 1 || box.Height < 1 ? null : crop with { Box = box };
        }
        _crop = crop;
        InvalidateVisual();
        CropChanged?.Invoke();
    }

    private void DrawCrop(DrawingContext dc, BoxAnnotation crop, Rect imageArea)
    {
        var box = new Rect(ToView(crop.Box.TopLeft), ToView(crop.Box.BottomRight));
        dc.DrawGeometry(CropDimBrush, null, new CombinedGeometry(GeometryCombineMode.Exclude,
            new RectangleGeometry(imageArea), new RectangleGeometry(box)));
        DrawSelection(dc, crop);
    }
}
