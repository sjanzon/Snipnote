using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Snipnote.Editor;

internal static class TextTools
{
    public static readonly FontFamily Font = new("Segoe UI");
    public static readonly FontWeight Weight = FontWeights.SemiBold;

    public static FormattedText Format(string text, double size, Brush brush) =>
        new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(Font, FontStyles.Normal, Weight, FontStretches.Normal), size, brush, 1);

    /// <summary>White on dark colors, black on light ones.</summary>
    public static Color ContrastTo(Color color) =>
        0.299 * color.R + 0.587 * color.G + 0.114 * color.B > 165 ? Colors.Black : Colors.White;
}

/// <summary>Element with editable text. Its size results from the text.</summary>
public abstract record TextualAnnotation(AnnotationStyle Style, Point Position, string Text) : Annotation(Style)
{
    protected abstract Vector Padding { get; }

    /// <summary>Text color, also for the input field.</summary>
    public Brush TextBrush => Style.CreateBrush();

    public Point TextOrigin => Position + Padding;

    protected Size TextSize
    {
        get
        {
            // The placeholder makes sure that empty lines have a height, too
            var text = TextTools.Format(Text.Length == 0 ? " " : Text, Style.Size, Brushes.Black);
            return new Size(Math.Max(text.WidthIncludingTrailingWhitespace, Style.Size), text.Height);
        }
    }

    protected Rect Body
    {
        get
        {
            var (text, padding) = (TextSize, Padding);
            return new Rect(Position, new Size(text.Width + 2 * padding.X, text.Height + 2 * padding.Y));
        }
    }

    public override Rect Bounds => Body;

    public override void Draw(DrawingContext dc)
    {
        DrawBody(dc);
        dc.DrawText(TextTools.Format(Text, Style.Size, TextBrush), TextOrigin);
    }

    /// <summary>Everything except the text, which is in the input field while editing.</summary>
    public abstract void DrawBody(DrawingContext dc);

    public override bool HitTest(Point point, double tolerance)
    {
        var body = Body;
        body.Inflate(tolerance, tolerance);
        return body.Contains(point);
    }

    public override Annotation MoveBy(Vector offset) => this with { Position = Position + offset };

    // Text stays readable when the picture is rotated, only its center moves along
    public override Annotation Map(Func<Point, Point> map)
    {
        var body = Body;
        var half = new Vector(body.Width / 2, body.Height / 2);
        return this with { Position = map(body.TopLeft + half) - half };
    }

    public override Annotation Scale(double factor) =>
        this with { Position = new Point(Position.X * factor, Position.Y * factor), Style = Style.Scale(factor) };
}

public sealed record TextAnnotation(AnnotationStyle Style, Point Position, string Text)
    : TextualAnnotation(Style, Position, Text)
{
    protected override Vector Padding => Style.Background is null && Style.Border is null
        ? new Vector(0, 0)
        : new Vector(Style.Size * 0.5, Style.Size * 0.25);

    public override void DrawBody(DrawingContext dc)
    {
        if (Style.Background is null && Style.Border is null) return;
        var radius = Style.BorderType == BorderType.Square ? 0 : Style.Size * 0.3;
        var border = Math.Max(2, Style.Size / 10);
        var box = Body;
        if (Style.Border is not null) box.Inflate(-border / 2, -border / 2);
        dc.DrawRoundedRectangle(Style.CreateBackgroundBrush(), Style.CreateBorderPen(border), box, radius, radius);
    }
}

public enum BubbleShape { Rounded, Oval, Cloud }

/// <summary>Connection from the bubble to the tip.</summary>
public enum BubbleTail { Wedge, Line, Dots }

public sealed record BubbleAnnotation(AnnotationStyle Style, BubbleShape Shape, BubbleTail Tail, Point Position, Point Tip, string Text)
    : TextualAnnotation(Style, Position, Text)
{
    public override IReadOnlyList<Point> Handles => [Tip];

    protected override Vector Padding
    {
        get
        {
            if (Shape == BubbleShape.Rounded) return new Vector(Style.Size * 0.7, Style.Size * 0.45);

            // Smallest ellipse around the text rectangle, plus some padding and, for the cloud, room for the arcs
            var text = TextSize;
            var factor = (Math.Sqrt(2) - 1) / 2;
            var extra = Style.Size * (Shape == BubbleShape.Cloud ? 0.5 : 0.15);
            return new Vector(text.Width * factor + extra, text.Height * factor + extra);
        }
    }

    private Point Center
    {
        get
        {
            var body = Body;
            return new Point(body.X + body.Width / 2, body.Y + body.Height / 2);
        }
    }

    /// <summary>Changes the shape, the center stays in place.</summary>
    public BubbleAnnotation WithShape(BubbleShape shape, BubbleTail tail) =>
        (this with { Shape = shape, Tail = tail }).CenterAt(Center);

    /// <summary>Moves the center of the bubble to a point, the tip stays in place.</summary>
    public BubbleAnnotation CenterAt(Point center)
    {
        var body = Body;
        return this with { Position = center - new Vector(body.Width / 2, body.Height / 2) };
    }

    public override void DrawBody(DrawingContext dc)
    {
        var border = Math.Max(2, Style.Size / 9);
        var bubble = CreateGeometry();
        if (Tail == BubbleTail.Line) DrawTailLine(dc, bubble, border);
        dc.DrawGeometry(Style.CreateBackgroundBrush(), Style.CreateBorderPen(border), bubble);
    }

    /// <summary>Line from the center to the tip. The bubble covers the inner part.</summary>
    private void DrawTailLine(DrawingContext dc, Geometry bubble, double thickness)
    {
        // The line should be visible even without a border
        var pen = (Style with { Border = Style.Border ?? Style.Background ?? Style.Color }).CreateBorderPen(thickness)!;
        pen.StartLineCap = pen.EndLineCap = PenLineCap.Round;
        var transparent = Style.Background is null;
        if (transparent)
        {
            // A transparent bubble covers nothing, so the inner part has to be left out there
            var area = Rect.Union(Body, Tip);
            area.Inflate(thickness, thickness);
            dc.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(area), bubble));
        }
        dc.DrawLine(pen, Center, Tip);
        if (transparent) dc.Pop();
    }

    public override bool HitTest(Point point, double tolerance) =>
        base.HitTest(point, tolerance) || CreateGeometry().FillContains(point)
        || (Tail == BubbleTail.Line && new LineGeometry(Center, Tip).StrokeContains(new Pen(Brushes.Black, tolerance * 2), point));

    public override Annotation MoveBy(Vector offset) => this with { Position = Position + offset, Tip = Tip + offset };
    public override Annotation MoveHandle(int index, Point position, bool constrain) => this with { Tip = position };
    public override Annotation Map(Func<Point, Point> map) => (BubbleAnnotation)base.Map(map) with { Tip = map(Tip) };

    public override Annotation Scale(double factor) =>
        (BubbleAnnotation)base.Scale(factor) with { Tip = new Point(Tip.X * factor, Tip.Y * factor) };

    private Geometry CreateGeometry()
    {
        var body = Body;
        var radius = Style.BorderType == BorderType.Square ? 0 : Style.Size * 0.6;
        Geometry box = Shape switch
        {
            BubbleShape.Oval => new EllipseGeometry(body),
            BubbleShape.Cloud => CreateCloud(body),
            _ => new RectangleGeometry(body, radius, radius)
        };
        if (Tail == BubbleTail.Line || box.FillContains(Tip)) return box;

        var center = Center;
        var direction = Tip - center;
        direction.Normalize();
        if (Tail == BubbleTail.Dots) return AddThoughtDots(box, body, center, direction);

        // Wedge from the center of the bubble to the tip
        var side = new Vector(-direction.Y, direction.X) * Math.Min(body.Width, body.Height) * 0.28;
        var tail = new StreamGeometry();
        using (var g = tail.Open())
        {
            g.BeginFigure(center + side, true, true);
            g.LineTo(Tip, true, true);
            g.LineTo(center - side, true, true);
        }
        return new CombinedGeometry(GeometryCombineMode.Union, box, tail);
    }

    /// <summary>Arcs along an ellipse. The outer edge stays inside the rectangle.</summary>
    private StreamGeometry CreateCloud(Rect body)
    {
        var inset = Style.Size * 0.4;
        var a = Math.Max(1, body.Width / 2 - inset);
        var b = Math.Max(1, body.Height / 2 - inset);
        var center = new Point(body.X + body.Width / 2, body.Y + body.Height / 2);
        Point At(double angle) => center + new Vector(a * Math.Cos(angle), b * Math.Sin(angle));

        // Equidistant points, otherwise the arcs at the ends of wide clouds would be tiny
        const int samples = 360;
        var lengths = new double[samples + 1];
        for (var i = 1; i <= samples; i++)
            lengths[i] = lengths[i - 1] + (At(i * Math.Tau / samples) - At((i - 1) * Math.Tau / samples)).Length;
        var count = Math.Max(7, (int)Math.Round(lengths[samples] / (Style.Size * 1.45)));

        var geometry = new StreamGeometry();
        using (var g = geometry.Open())
        {
            var previous = At(0);
            g.BeginFigure(previous, true, true);
            var sample = 0;
            for (var i = 1; i <= count; i++)
            {
                while (sample < samples && lengths[sample] < lengths[samples] * i / count) sample++;
                var next = i == count ? At(0) : At(sample * Math.Tau / samples);
                var radius = (next - previous).Length * 0.6;
                g.ArcTo(next, new Size(radius, radius), 0, false, SweepDirection.Clockwise, true, true);
                previous = next;
            }
        }
        return geometry;
    }

    /// <summary>Shrinking circles from the bubble to the tip.</summary>
    private GeometryGroup AddThoughtDots(Geometry bubble, Rect body, Point center, Vector direction)
    {
        var group = new GeometryGroup { FillRule = FillRule.Nonzero, Children = { bubble } };
        // Exit point from the rectangle or ellipse
        var (x, y) = (Math.Abs(direction.X) / (body.Width / 2), Math.Abs(direction.Y) / (body.Height / 2));
        var edge = center + direction / (Shape == BubbleShape.Rounded ? Math.Max(x, y) : Math.Sqrt(x * x + y * y));
        var distance = (Tip - center).Length - (edge - center).Length;
        var scale = Math.Min(1, distance / (Style.Size * 2.2));
        if (scale < 0.2) return group;

        foreach (var (position, size) in new[] { (0.28, 0.42), (0.64, 0.28), (0.92, 0.17) })
        {
            var radius = Style.Size * size * scale;
            group.Children.Add(new EllipseGeometry(edge + direction * distance * position, radius, radius));
        }
        return group;
    }
}

public sealed record NumberAnnotation(AnnotationStyle Style, Point Center, int Number) : Annotation(Style)
{
    private double Radius => Style.Size * 0.8;

    public override Rect Bounds => new(Center.X - Radius, Center.Y - Radius, Radius * 2, Radius * 2);

    public override void Draw(DrawingContext dc)
    {
        dc.DrawEllipse(Style.CreateBackgroundBrush(), Style.CreateBorderPen(Math.Max(1.5, Style.Size / 12)), Center, Radius, Radius);
        var text = TextTools.Format(Number.ToString(CultureInfo.CurrentCulture), Style.Size * (Number < 100 ? 0.9 : 0.7), Style.CreateBrush());
        dc.DrawText(text, Center - new Vector(text.Width / 2, text.Height / 2));
    }

    public override bool HitTest(Point point, double tolerance) => (point - Center).Length <= Radius + tolerance;
    public override Annotation MoveBy(Vector offset) => this with { Center = Center + offset };
    public override Annotation Map(Func<Point, Point> map) => this with { Center = map(Center) };
}
