using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Snipnote.Settings;
using Snipnote.Shared;

namespace Snipnote.Capture;

/// <summary>Draws the magnifier. All measurements are physical pixels.</summary>
public sealed class Magnifier
{
    private static readonly Brush PanelBrush = Frozen(Color.FromArgb(0xE6, 0x1E, 0x1F, 0x26));
    private static readonly Typeface LabelFont = new("Segoe UI");

    private readonly Brush _accentBrush;
    private readonly Brush _crosshairBrush;
    private readonly double _scale;
    private readonly double _zoom;
    private readonly double _imageSize;
    private readonly double _arm;      // from the edge to the center pixel
    private readonly int _radius;      // pixels on each side of the center, the outermost ones may be cut off
    private readonly double _labelHeight;
    private readonly bool _crosshair;

    public Magnifier(AppSettings settings, double scale)
    {
        _scale = scale;
        _zoom = Math.Round(settings.MagnifierZoom * scale);
        // The size does not depend on the zoom, so pixels at the edge may be cut off
        _imageSize = Math.Round(settings.MagnifierSize * scale);
        _arm = Math.Floor((_imageSize - _zoom) / 2);
        _radius = (int)Math.Ceiling((_imageSize - _zoom - _arm) / _zoom);
        _labelHeight = Math.Round(26 * scale);
        _crosshair = settings.ShowMagnifierCrosshair;
        var accent = Theme.Accent(settings.Theme);
        _accentBrush = Frozen(accent);
        _crosshairBrush = Frozen(Color.FromArgb(0x70, accent.R, accent.G, accent.B));
    }

    /// <summary>Magnified spot in image pixels, relative to the center pixel.</summary>
    public Rect Spot => new(-_arm / _zoom, -_arm / _zoom, _imageSize / _zoom, _imageSize / _zoom);

    public Size Size => new(_imageSize, _imageSize + _labelHeight);

    public void Draw(DrawingContext dc, Point position, BitmapSource image, int centerX, int centerY, string label)
    {
        var (x, y) = (position.X, position.Y);
        var outer = new Rect(position, Size);
        dc.PushClip(new RectangleGeometry(outer, 8 * _scale, 8 * _scale));
        dc.DrawRectangle(PanelBrush, null, outer);

        var cells = _radius * 2 + 1;
        var left = centerX - _radius;
        var top = centerY - _radius;
        var source = new Int32Rect(left, top, cells, cells)
            .Intersect(new Int32Rect(0, 0, image.PixelWidth, image.PixelHeight));
        if (!source.IsEmpty)
        {
            dc.PushClip(new RectangleGeometry(new Rect(x, y, _imageSize, _imageSize)));
            dc.DrawImage(new CroppedBitmap(image, source), new Rect(
                x + _arm + (source.X - centerX) * _zoom, y + _arm + (source.Y - centerY) * _zoom,
                source.Width * _zoom, source.Height * _zoom));
            dc.Pop();
        }

        var center = new Rect(x + _arm, y + _arm, _zoom, _zoom);
        var rest = _imageSize - _arm - _zoom;
        if (_crosshair)
        {
            // Four arms that leave the center pixel free
            dc.DrawRectangle(_crosshairBrush, null, new Rect(x, center.Y, _arm, _zoom));
            dc.DrawRectangle(_crosshairBrush, null, new Rect(center.Right, center.Y, rest, _zoom));
            dc.DrawRectangle(_crosshairBrush, null, new Rect(center.X, y, _zoom, _arm));
            dc.DrawRectangle(_crosshairBrush, null, new Rect(center.X, center.Bottom, _zoom, rest));
        }
        center.Inflate(_scale, _scale);
        dc.DrawRectangle(null, new Pen(_accentBrush, 2 * _scale), center);

        var text = new FormattedText(label, CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight, LabelFont, 13 * _scale, Brushes.White, 1);
        dc.DrawText(text, new Point(x + (_imageSize - text.Width) / 2, y + _imageSize + (_labelHeight - text.Height) / 2));
        dc.Pop();
    }

    private static Brush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
