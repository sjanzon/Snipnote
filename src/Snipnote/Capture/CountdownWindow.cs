using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Snipnote.Capture;

/// <summary>Shows the time left until the delayed capture.</summary>
public sealed class CountdownWindow : PassiveWindow
{
    private const double Diameter = 96, RingThickness = 5;

    private readonly TextBlock _number;
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Send) { Interval = TimeSpan.FromSeconds(1) };
    private int _remaining;

    /// <summary>The time is up, the window is already closed.</summary>
    public event Action? Finished;

    public CountdownWindow(int seconds, Color accent) : base(Diameter, Diameter)
    {
        _remaining = seconds;
        _number = new TextBlock
        {
            Text = seconds.ToString(),
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 38,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        // A single dash as long as the circumference that moves out over the waiting time
        var length = Math.PI * (Diameter - RingThickness) / RingThickness;
        var ring = new Ellipse
        {
            Stroke = new SolidColorBrush(accent),
            StrokeThickness = RingThickness,
            StrokeDashArray = [length, length],
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new RotateTransform(-90)
        };
        Content = new Grid
        {
            Children =
            {
                new Ellipse { Fill = PanelBrush },
                ring,
                _number
            }
        };

        _timer.Tick += (_, _) => Tick();
        Loaded += (_, _) =>
        {
            ring.BeginAnimation(Shape.StrokeDashOffsetProperty, new DoubleAnimation(0, length, TimeSpan.FromSeconds(seconds)));
            _timer.Start();
        };
        Closed += (_, _) => _timer.Stop();
    }

    private void Tick()
    {
        _remaining--;
        if (_remaining > 0)
        {
            _number.Text = _remaining.ToString();
            return;
        }
        Close();
        Finished?.Invoke();
    }
}
