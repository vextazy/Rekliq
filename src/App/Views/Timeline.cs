using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;

namespace Rekliq.App.Views;

public sealed class Timeline : Control
{
    private const double MinRange = 1;
    private const double Inset = 12;
    private const double TrackHeight = 6;
    private const double HandleWidth = 8;
    private const double HandleHeight = 22;
    private const double HandleReach = 14;
    private const double HeadRadius = 7;
    private const double HeadGap = 3;
    private const double KeyStep = 1;

    public static readonly StyledProperty<double> MinimumProperty = AvaloniaProperty.Register<Timeline, double>(nameof(Minimum));
    public static readonly StyledProperty<double> MaximumProperty = AvaloniaProperty.Register<Timeline, double>(nameof(Maximum), 1);
    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<Timeline, double>(nameof(Value), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<double> StartProperty =
        AvaloniaProperty.Register<Timeline, double>(nameof(Start), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<double> EndProperty =
        AvaloniaProperty.Register<Timeline, double>(nameof(End), 1, defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<IBrush?> TrackProperty = AvaloniaProperty.Register<Timeline, IBrush?>(nameof(Track));
    public static readonly StyledProperty<IBrush?> RangeProperty = AvaloniaProperty.Register<Timeline, IBrush?>(nameof(Range));
    public static readonly StyledProperty<IBrush?> HandleProperty = AvaloniaProperty.Register<Timeline, IBrush?>(nameof(Handle));
    public static readonly StyledProperty<IBrush?> GapProperty = AvaloniaProperty.Register<Timeline, IBrush?>(nameof(Gap));

    private static readonly Cursor HandleCursor = new(StandardCursorType.SizeWestEast);
    private static readonly Cursor HeadCursor = new(StandardCursorType.Hand);
    private Part? dragged;
    private double grabOffset;

    static Timeline()
    {
        AffectsRender<Timeline>(
            MinimumProperty, MaximumProperty, ValueProperty, StartProperty, EndProperty,
            TrackProperty, RangeProperty, HandleProperty, GapProperty);
        FocusableProperty.OverrideDefaultValue<Timeline>(true);
    }

    private enum Part
    {
        Start,
        End,
        Head
    }

    public double Minimum
    {
        get => GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public double Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double Start
    {
        get => GetValue(StartProperty);
        set => SetValue(StartProperty, value);
    }

    public double End
    {
        get => GetValue(EndProperty);
        set => SetValue(EndProperty, value);
    }

    public IBrush? Track
    {
        get => GetValue(TrackProperty);
        set => SetValue(TrackProperty, value);
    }

    public IBrush? Range
    {
        get => GetValue(RangeProperty);
        set => SetValue(RangeProperty, value);
    }

    public IBrush? Handle
    {
        get => GetValue(HandleProperty);
        set => SetValue(HandleProperty, value);
    }

    public IBrush? Gap
    {
        get => GetValue(GapProperty);
        set => SetValue(GapProperty, value);
    }

    private double TrackWidth => Math.Max(1, Bounds.Width - 2 * Inset);

    public override void Render(DrawingContext context)
    {
        var middle = Bounds.Height / 2;
        var start = PositionOf(Start);
        var end = PositionOf(End);
        context.DrawRectangle(Brushes.Transparent, null, new Rect(Bounds.Size));
        Bar(context, Track, Inset, Bounds.Width - Inset, middle, TrackHeight);
        Bar(context, Range, start, end, middle, TrackHeight);
        Bar(context, Handle, start - HandleWidth, start, middle, HandleHeight);
        Bar(context, Handle, end, end + HandleWidth, middle, HandleHeight);
        var head = new Point(PositionOf(Value), middle);
        context.DrawEllipse(Gap, null, head, HeadRadius + HeadGap, HeadRadius + HeadGap);
        context.DrawEllipse(Handle, null, head, HeadRadius, HeadRadius);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        e.Handled = true;
        if (e.ClickCount == 2)
        {
            dragged = null;
            SetCurrentValue(StartProperty, Minimum);
            SetCurrentValue(EndProperty, Maximum);
            return;
        }

        var x = e.GetPosition(this).X;
        dragged = PartAt(x);
        grabOffset = dragged switch
        {
            Part.Start => x - PositionOf(Start),
            Part.End => x - PositionOf(End),
            _ => 0
        };
        e.Pointer.Capture(this);
        if (dragged == Part.Head) Drag(x);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var x = e.GetPosition(this).X;
        if (dragged is null) Cursor = PartAt(x) == Part.Head ? HeadCursor : HandleCursor;
        else Drag(x);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        dragged = null;
        e.Pointer.Capture(null);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        dragged = null;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key is not (Key.Left or Key.Right)) return;
        SetCurrentValue(ValueProperty, Math.Clamp(Value + (e.Key == Key.Left ? -KeyStep : KeyStep), Minimum, Maximum));
        e.Handled = true;
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new TimelinePeer(this);

    private static void Bar(DrawingContext context, IBrush? brush, double left, double right, double middle, double height)
    {
        var radius = Math.Min(TrackHeight, height) / 2;
        context.DrawRectangle(brush, null, new Rect(left, middle - height / 2, Math.Max(0, right - left), height), radius, radius);
    }

    private void Drag(double x)
    {
        var time = Minimum + Math.Clamp((x - grabOffset - Inset) / TrackWidth, 0, 1) * (Maximum - Minimum);
        if (dragged == Part.Start)
        {
            time = Math.Max(Minimum, Math.Min(time, End - MinRange));
            SetCurrentValue(StartProperty, time);
        }
        else if (dragged == Part.End)
        {
            time = Math.Min(Maximum, Math.Max(time, Start + MinRange));
            SetCurrentValue(EndProperty, time);
        }

        SetCurrentValue(ValueProperty, time);
    }

    private Part PartAt(double x)
    {
        var start = PositionOf(Start);
        var end = PositionOf(End);
        if (x < start && x > start - HandleReach) return Part.Start;
        if (x > end && x < end + HandleReach) return Part.End;
        return Part.Head;
    }

    private double PositionOf(double time)
    {
        var length = Maximum - Minimum;
        return Inset + (length > 0 ? Math.Clamp((time - Minimum) / length, 0, 1) : 0) * TrackWidth;
    }

    private sealed class TimelinePeer(Timeline owner) : ControlAutomationPeer(owner), IRangeValueProvider
    {
        public bool IsReadOnly => !owner.IsEffectivelyEnabled;
        public double Minimum => owner.Minimum;
        public double Maximum => owner.Maximum;
        public double Value => owner.Value;
        public double LargeChange => 10;
        public double SmallChange => KeyStep;

        public void SetValue(double value) => owner.SetCurrentValue(ValueProperty, Math.Clamp(value, owner.Minimum, owner.Maximum));

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Slider;
    }
}
