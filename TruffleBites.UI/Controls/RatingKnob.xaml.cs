using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace TruffleBites.UI.Controls;

public partial class RatingKnob : UserControl
{
    private const double Center = 130;
    private const double TrackRadius = 120;
    private const double PointerRadius = 60;
    private const double StartAngle = -135; // value 0, measured clockwise from straight up
    private const double Sweep = 270;       // value 10 is at +135, leaving a gap at the bottom

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(RatingKnob),
        new FrameworkPropertyMetadata(
            0.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged, CoerceValue));

    // Always hand out a value that is already snapped to a tenth.
    private void SetValueSnapped(double raw) =>
        Value = Math.Clamp(Math.Round(raw * 10, MidpointRounding.AwayFromZero) / 10, 0, 10);

    public RatingKnob()
    {
        InitializeComponent();

        Track.Data = Arc(TrackRadius, StartAngle, StartAngle + Sweep);
        DrawTicks();
        UpdateVisuals();
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    private static object CoerceValue(DependencyObject d, object baseValue) =>
        Math.Clamp(Math.Round((double)baseValue * 10, MidpointRounding.AwayFromZero) / 10, 0, 10);

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((RatingKnob)d).UpdateVisuals();

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Focus();
        CaptureMouse();
        SetFromPoint(e.GetPosition(Surface), dragging: false);
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (IsMouseCaptured)
            SetFromPoint(e.GetPosition(Surface), dragging: true);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        ReleaseMouseCapture();
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        SetValueSnapped(Value + (e.Delta > 0 ? 0.1 : -0.1));
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        switch (e.Key)
        {
            case Key.Left or Key.Down: SetValueSnapped(Value - 0.1); break;
            case Key.Right or Key.Up: SetValueSnapped(Value + 0.1); break;
            case Key.PageDown: SetValueSnapped(Value - 0.5); break;
            case Key.PageUp: SetValueSnapped(Value + 0.5); break;
            case Key.Home: SetValueSnapped(0); break;
            case Key.End: SetValueSnapped(10); break;
            default: return;
        }
        e.Handled = true;
    }

    private void SetFromPoint(Point p, bool dragging)
    {
        var dx = p.X - Center;
        var dy = p.Y - Center;

        if (dx * dx + dy * dy < 15 * 15)
            return; // too close to the middle to have a direction

        var degrees = Math.Atan2(dx, -dy) * 180 / Math.PI; // 0 = straight up, clockwise
        var raw = Math.Clamp((degrees - StartAngle) / Sweep, 0, 1) * 10;

        // Crossing the gap at the bottom must not fling the knob from one end to the other.
        if (dragging && Math.Abs(raw - Value) > 5)
            return;

        // Holding Ctrl snaps to half points, the values TMDB stores exactly.
        SetValueSnapped(Keyboard.Modifiers.HasFlag(ModifierKeys.Control) ? Math.Round(raw * 2) / 2 : raw);
    }

    private void UpdateVisuals()
    {
        var angle = StartAngle + Value / 10.0 * Sweep;

        Progress.Data = Value <= 0 ? Geometry.Empty : Arc(TrackRadius, StartAngle, angle);

        var pointer = PointOnCircle(PointerRadius, angle);
        Canvas.SetLeft(Pointer, pointer.X - Pointer.Width / 2);
        Canvas.SetTop(Pointer, pointer.Y - Pointer.Height / 2);
    }

    private void DrawTicks()
    {
        for (var i = 0; i <= 20; i++) // one tick per half point; the whole numbers are longer
        {
            var angle = StartAngle + i * Sweep / 20;
            var whole = i % 2 == 0;

            var tick = new Line
            {
                StrokeThickness = whole ? 2 : 1,
                Opacity = whole ? 0.8 : 0.5
            };
            tick.SetResourceReference(Shape.StrokeProperty, "TextFillColorSecondaryBrush");

            var from = PointOnCircle(whole ? 94 : 98, angle);
            var to = PointOnCircle(106, angle);
            tick.X1 = from.X; tick.Y1 = from.Y;
            tick.X2 = to.X; tick.Y2 = to.Y;

            Ticks.Children.Add(tick);
        }
    }

    private static Point PointOnCircle(double radius, double degrees)
    {
        var rad = degrees * Math.PI / 180;
        return new Point(Center + radius * Math.Sin(rad), Center - radius * Math.Cos(rad));
    }

    private static Geometry Arc(double radius, double fromAngle, double toAngle)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(PointOnCircle(radius, fromAngle), false, false);
            context.ArcTo(PointOnCircle(radius, toAngle), new Size(radius, radius), 0,
                toAngle - fromAngle > 180, SweepDirection.Clockwise, true, false);
        }
        geometry.Freeze();
        return geometry;
    }
}