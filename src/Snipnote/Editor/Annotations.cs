using System.Collections.Immutable;
using System.Windows;
using System.Windows.Media;

namespace Snipnote.Editor;

public enum FillMode
{
    None,
    Color,
    /// <summary>Removes the picture content: transparent in PNG, white in JPG.</summary>
    Erase
}

/// <summary>Look of the border. Only <see cref="Square"/> has sharp corners.</summary>
public enum BorderType { Rounded, Square, Dashed, Dotted }

/// <param name="Color">Color of the element; for text, speech bubbles and numbers that of the text.</param>
/// <param name="Size">Line width, font size, or block size when pixelating.</param>
/// <param name="Fill">Fill, only for elements with <see cref="Annotation.SupportsFill"/>.</param>
/// <param name="Background">Background of text, speech bubbles and numbers, null for transparent.</param>
/// <param name="Border">Border of text, speech bubbles and numbers, null for none.</param>
/// <param name="BorderType">Look of that border. The corners also apply to a background without a border.</param>
public sealed record AnnotationStyle(Color Color, double Size, FillMode Fill, Color? Background = null, Color? Border = null,
    BorderType BorderType = BorderType.Rounded)
{
    public Brush CreateBrush() => CreateBrush(Color);

    public Brush? CreateBackgroundBrush() => Background is { } color ? CreateBrush(color) : null;

    public Pen? CreateBorderPen(double thickness)
    {
        if (Border is not { } color) return null;
        var pen = new Pen(CreateBrush(color), thickness) { LineJoin = PenLineJoin.Round };
        switch (BorderType)
        {
            case BorderType.Square:
                // The limit keeps right angles sharp without turning the tip of a speech bubble into a spike
                pen.LineJoin = PenLineJoin.Miter;
                pen.MiterLimit = 2;
                break;
            case BorderType.Dashed:
                pen.DashCap = PenLineCap.Flat;
                pen.DashStyle = new DashStyle([3, 2], 0);
                break;
            case BorderType.Dotted:
                // Dashes without length, the round caps turn them into dots
                pen.DashCap = PenLineCap.Round;
                pen.DashStyle = new DashStyle([0, 2], 0);
                break;
        }
        return pen;
    }

    public AnnotationStyle Scale(double factor) => this with { Size = Size * factor };

    /// <summary>Changes the look of the border and adds one in the text color if there is none.</summary>
    public AnnotationStyle WithBorderType(BorderType type) => this with { BorderType = type, Border = Border ?? Color };

    /// <summary>Changes the background while keeping text and border visible.</summary>
    public AnnotationStyle WithBackground(Color? background)
    {
        if (background == Background) return this;
        return this with
        {
            Background = background,
            Color = background == Color ? TextTools.ContrastTo(Color) : Adapt(Color),
            Border = Border is { } border ? Adapt(border) : null
        };

        Color Adapt(Color color)
        {
            // Only adjust colors that resulted from the previous background
            if (Background is not { } old || color != TextTools.ContrastTo(old)) return color;
            if (background is { } next) return TextTools.ContrastTo(next);
            // Without a background, white would be invisible on most screenshots
            return color == Colors.White ? old : color;
        }
    }

    public static Brush CreateBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    public Pen CreatePen()
    {
        var pen = new Pen(CreateBrush(), Size)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
        pen.Freeze();
        return pen;
    }
}

/// <summary>Immutable element on the picture. All coordinates are image pixels.</summary>
public abstract record Annotation(AnnotationStyle Style)
{
    public virtual bool SupportsFill => false;
    public abstract Rect Bounds { get; }

    /// <summary>Handles for changing the shape, empty for elements that can only be moved.</summary>
    public virtual IReadOnlyList<Point> Handles => [];

    /// <summary>Area in which the content underneath disappears.</summary>
    public virtual Geometry? EraseArea => null;

    /// <summary>False for accidental clicks without any notable extent.</summary>
    public virtual bool IsLargeEnough => true;

    /// <summary>Whether the element enlarges the picture area when it extends beyond the edge.</summary>
    public virtual bool CanGrowImage => true;

    /// <summary>Cut off by cropping. Only a change of position or text lets the picture grow again.</summary>
    public bool IsClipped { get; init; }

    public bool Protrudes(Rect frame) => !frame.Contains(Bounds) || Handles.Any(h => !frame.Contains(h));

    public abstract void Draw(DrawingContext dc);
    public abstract bool HitTest(Point point, double tolerance);
    public abstract Annotation MoveBy(Vector offset);

    /// <summary>Transfers the element to a rotated picture.</summary>
    public abstract Annotation Map(Func<Point, Point> map);

    /// <summary>Transfers the element to a scaled picture, including line width and font size.</summary>
    public virtual Annotation Scale(double factor) =>
        Map(p => new Point(p.X * factor, p.Y * factor)) with { Style = Style.Scale(factor) };

    public virtual Annotation MoveHandle(int index, Point position, bool constrain) => this;
}

public enum BoxKind { Rectangle, Ellipse, Highlight, Pixelate }

public sealed record BoxAnnotation(AnnotationStyle Style, BoxKind Kind, Rect Box) : Annotation(Style)
{
    /// <summary>Effects are drawn by <see cref="PixelEffects"/> because they need the content underneath.</summary>
    public bool IsEffect => Kind is BoxKind.Highlight or BoxKind.Pixelate;

    public override bool SupportsFill => !IsEffect;

    // Where there is nothing, there is nothing to remove, pixelate or highlight
    public override bool CanGrowImage => !IsEffect && Style.Fill != FillMode.Erase;
    public override Rect Bounds => Box;
    public override bool IsLargeEnough => Box.Width >= 3 && Box.Height >= 3;

    // Clockwise from the top left
    public override IReadOnlyList<Point> Handles =>
    [
        Box.TopLeft, new(Box.X + Box.Width / 2, Box.Top), Box.TopRight, new(Box.Right, Box.Y + Box.Height / 2),
        Box.BottomRight, new(Box.X + Box.Width / 2, Box.Bottom), Box.BottomLeft, new(Box.Left, Box.Y + Box.Height / 2)
    ];

    public override Geometry? EraseArea => SupportsFill && Style.Fill == FillMode.Erase ? CreateGeometry(Box) : null;

    /// <summary>Rectangle between two points, rounded to whole pixels.</summary>
    public static Rect BoxBetween(Point anchor, Point corner, bool square)
    {
        var offset = corner - anchor;
        if (square)
        {
            var side = Math.Max(Math.Abs(offset.X), Math.Abs(offset.Y));
            corner = anchor + new Vector(offset.X < 0 ? -side : side, offset.Y < 0 ? -side : side);
        }
        return new Rect(Round(anchor), Round(corner));
    }

    public override void Draw(DrawingContext dc)
    {
        if (IsEffect) return;
        switch (Style.Fill)
        {
            case FillMode.Erase:
                return;
            case FillMode.Color:
                dc.DrawGeometry(Style.CreateBrush(), null, CreateGeometry(Box));
                return;
        }

        // The border lies inside the box so that straight edges stay sharp
        var thickness = Math.Min(Style.Size, Math.Min(Box.Width, Box.Height) / 2);
        var inner = Box;
        inner.Inflate(-thickness / 2, -thickness / 2);
        dc.DrawGeometry(null, new Pen(Style.CreateBrush(), thickness), CreateGeometry(inner));
    }

    public override bool HitTest(Point point, double tolerance)
    {
        var geometry = CreateGeometry(Box);
        return (IsEffect || Style.Fill != FillMode.None) && geometry.FillContains(point)
               || geometry.StrokeContains(new Pen(Brushes.Black, (Style.Size + tolerance) * 2), point);
    }

    public override Annotation MoveBy(Vector offset) => this with { Box = new Rect(Round(Box.TopLeft + offset), Box.Size) };

    public override Annotation Map(Func<Point, Point> map) => this with { Box = new Rect(map(Box.TopLeft), map(Box.BottomRight)) };

    public override Annotation Scale(double factor)
    {
        var covers = Kind == BoxKind.Pixelate || EraseArea is not null;
        // What hides something grows to whole pixels. Enlarging also blends half a pixel across the edge.
        var blur = covers && factor > 1 ? 0.5 : 0;
        double Low(double value) => covers ? Math.Floor((value - blur) * factor + 0.001) : Math.Round(value * factor);
        double High(double value) => covers ? Math.Ceiling((value + blur) * factor - 0.001) : Math.Round(value * factor);
        var (left, top) = (Low(Box.Left), Low(Box.Top));
        var style = Style.Scale(factor);
        return this with
        {
            Box = new Rect(left, top, Math.Max(1, High(Box.Right) - left), Math.Max(1, High(Box.Bottom) - top)),
            // Never finer than before
            Style = Kind == BoxKind.Pixelate ? style with { Size = Math.Ceiling(style.Size) } : style
        };
    }

    public override Annotation MoveHandle(int index, Point position, bool constrain)
    {
        if (index % 2 == 0)
            return this with { Box = BoxBetween(Handles[(index + 4) % 8], position, constrain) };

        var (a, b) = index switch
        {
            1 => (Box.BottomLeft, new Point(Box.Right, position.Y)),
            3 => (Box.TopLeft, new Point(position.X, Box.Bottom)),
            5 => (Box.TopLeft, new Point(Box.Right, position.Y)),
            _ => (Box.TopRight, new Point(position.X, Box.Bottom))
        };
        return this with { Box = BoxBetween(a, b, false) };
    }

    private Geometry CreateGeometry(Rect rect) =>
        Kind == BoxKind.Ellipse ? new EllipseGeometry(rect) : new RectangleGeometry(rect);

    private static Point Round(Point p) => new(Math.Round(p.X), Math.Round(p.Y));
}

public sealed record LineAnnotation(AnnotationStyle Style, Point Start, Point End, bool HasArrow) : Annotation(Style)
{
    public override Rect Bounds => new(Start, End);
    public override IReadOnlyList<Point> Handles => [Start, End];
    public override bool IsLargeEnough => (End - Start).Length >= 3;

    /// <summary>Snaps the direction to 45-degree steps.</summary>
    public static Point Snap(Point anchor, Point position)
    {
        var offset = position - anchor;
        var angle = Math.Round(Math.Atan2(offset.Y, offset.X) / (Math.PI / 4)) * (Math.PI / 4);
        return anchor + new Vector(Math.Cos(angle), Math.Sin(angle)) * offset.Length;
    }

    public override void Draw(DrawingContext dc)
    {
        var length = (End - Start).Length;
        if (!HasArrow || length < 1)
        {
            dc.DrawLine(Style.CreatePen(), Start, End);
            return;
        }

        var direction = (End - Start) / length;
        var normal = new Vector(-direction.Y, direction.X);
        var headLength = Math.Min(length, 8 + Style.Size * 3);
        var headBase = End - direction * headLength;
        var halfWidth = headLength * 0.45;

        // The line ends inside the head so that the tip stays pointed
        if (length > headLength) dc.DrawLine(Style.CreatePen(), Start, headBase);

        var head = new StreamGeometry();
        using (var g = head.Open())
        {
            g.BeginFigure(End, true, true);
            g.LineTo(headBase + normal * halfWidth, true, false);
            g.LineTo(headBase - normal * halfWidth, true, false);
        }
        dc.DrawGeometry(Style.CreateBrush(), null, head);
    }

    public override bool HitTest(Point point, double tolerance) =>
        new LineGeometry(Start, End).StrokeContains(
            new Pen(Brushes.Black, Style.Size * (HasArrow ? 2 : 1) + tolerance * 2), point);

    public override Annotation MoveBy(Vector offset) => this with { Start = Start + offset, End = End + offset };
    public override Annotation Map(Func<Point, Point> map) => this with { Start = map(Start), End = map(End) };

    public override Annotation MoveHandle(int index, Point position, bool constrain) => index == 0
        ? this with { Start = constrain ? Snap(End, position) : position }
        : this with { End = constrain ? Snap(Start, position) : position };
}

public sealed record PenAnnotation(AnnotationStyle Style, ImmutableList<Point> Points) : Annotation(Style)
{
    public override Rect Bounds => CreateGeometry().Bounds;

    public override void Draw(DrawingContext dc) => dc.DrawGeometry(null, Style.CreatePen(), CreateGeometry());

    public override bool HitTest(Point point, double tolerance) =>
        CreateGeometry().StrokeContains(new Pen(Brushes.Black, Style.Size + tolerance * 2), point);

    public override Annotation MoveBy(Vector offset) => this with { Points = [.. Points.Select(p => p + offset)] };
    public override Annotation Map(Func<Point, Point> map) => this with { Points = [.. Points.Select(map)] };

    /// <summary>Smooths the stroke through the midpoints of its segments.</summary>
    private StreamGeometry CreateGeometry()
    {
        var geometry = new StreamGeometry();
        using (var g = geometry.Open())
        {
            g.BeginFigure(Points[0], false, false);
            for (var i = 1; i < Points.Count - 1; i++)
                g.QuadraticBezierTo(Points[i], Points[i] + (Points[i + 1] - Points[i]) / 2, true, true);

            // A single click yields a dot
            g.LineTo(Points.Count > 1 ? Points[^1] : Points[0] + new Vector(0.1, 0), true, true);
        }
        return geometry;
    }
}
