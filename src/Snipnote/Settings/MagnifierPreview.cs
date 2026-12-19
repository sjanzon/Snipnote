using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Snipnote.Capture;
using Snipnote.Shared;

namespace Snipnote.Settings;

/// <summary>Shows a sample desktop at its original size with the magnifier on top, just like during a capture.</summary>
/// <remarks>Needs UseLayoutRounding on the window. On half screen pixels, straight edges would become jagged.</remarks>
public sealed class MagnifierPreview : FrameworkElement
{
    public AppSettings? Settings { get; set; }

    /// <summary>The sample desktop, one image pixel equals one screen pixel.</summary>
    public BitmapSource? Image { get; private set; }

    /// <summary>Image pixel in the center of the magnifier.</summary>
    public Int32Point Target { get; private set; }

    /// <summary>Top left corner of the magnifier in image pixels.</summary>
    public Point MagnifierPosition { get; private set; }

    public MagnifierPreview() => RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);

    protected override void OnRender(DrawingContext dc)
    {
        if (Settings is null || ActualWidth == 0 || ActualHeight == 0) return;
        var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var (width, height) = ((int)Math.Round(ActualWidth * scale), (int)Math.Round(ActualHeight * scale));
        if (Image?.PixelWidth != width || Image.PixelHeight != height)
            (Image, Target) = SampleImage.Create(width, height, scale);

        // To the right of the pointer, moved up as far as necessary to fit into the picture
        var magnifier = new Magnifier(Settings, scale);
        var gap = Math.Round(20 * scale);
        MagnifierPosition = new Point(Target.X + gap,
            Math.Max(0, Math.Min(Target.Y + gap, height - magnifier.Size.Height - Math.Round(8 * scale))));

        dc.PushTransform(new ScaleTransform(1 / scale, 1 / scale));
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, width, height), 7 * scale, 7 * scale));
        dc.DrawImage(Image, new Rect(0, 0, width, height));

        var accent = Theme.Accent(Settings.Theme);
        if (Settings.ShowScreenCrosshair) ScreenCrosshair.Draw(dc, new Rect(0, 0, width, height), Target.X, Target.Y, accent);

        // The spot that the magnifier shows, at its original size
        var spot = magnifier.Spot;
        spot = new Rect(new Point(Math.Round(Target.X + spot.Left), Math.Round(Target.Y + spot.Top)),
            new Point(Math.Round(Target.X + spot.Right), Math.Round(Target.Y + spot.Bottom)));
        dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(0x30, accent.R, accent.G, accent.B)),
            new Pen(new SolidColorBrush(accent), Math.Round(2 * scale)), spot);

        // Soft shadow, otherwise the magnifier would blend into the white window
        var shadow = new Rect(MagnifierPosition, magnifier.Size);
        for (var i = 0; i < 6; i++)
        {
            shadow.Inflate(scale, scale);
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(0x14, 0, 0, 0)), null, shadow, (9 + i) * scale, (9 + i) * scale);
        }
        magnifier.Draw(dc, MagnifierPosition, Image, Target.X, Target.Y, Strings.Preview);
        dc.Pop();
        dc.Pop();
    }
}

public readonly record struct Int32Point(int X, int Y);
