using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace Rekliq.App.Views;

public sealed class ListReorder
{
    private const double Threshold = 6;
    private static readonly Cursor DragCursor = new(StandardCursorType.SizeNorthSouth);

    private readonly ListBox list;
    private readonly Func<object, int, bool> move;
    private object? item;
    private Point start;
    private bool dragging;

    public ListReorder(ListBox list, Func<object, int, bool> move)
    {
        this.list = list;
        this.move = move;
        list.AddHandler(InputElement.PointerPressedEvent, OnPressed, RoutingStrategies.Tunnel);
        list.AddHandler(InputElement.PointerMovedEvent, OnMoved, RoutingStrategies.Tunnel);
        list.AddHandler(InputElement.PointerReleasedEvent, (_, e) => Finish(e.Pointer), RoutingStrategies.Tunnel);
        list.PointerCaptureLost += (_, e) =>
        {
            if (e.Source == list) Finish(null);
        };
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        item = null;
        if (!e.GetCurrentPoint(list).Properties.IsLeftButtonPressed) return;
        item = (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(true)?.DataContext;
        start = e.GetPosition(list);
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (item is null) return;
        var position = e.GetPosition(list);
        if (!dragging)
        {
            if (Math.Abs(position.Y - start.Y) < Threshold) return;
            dragging = true;
            list.Cursor = DragCursor;
            e.Pointer.Capture(list);
        }

        e.Handled = true;
        var index = list.Items.IndexOf(item);
        var target = TargetIndex(position.Y, index);
        if (index < 0 || target == index || !move(item, target)) return;
        list.UpdateLayout();
        list.ScrollIntoView(list.Items.IndexOf(item));
    }

    private int TargetIndex(double y, int index)
    {
        if (y < 0) return Math.Max(0, index - 1);
        if (y > list.Bounds.Height) return Math.Min(list.ItemCount - 1, index + 1);
        foreach (var container in list.GetRealizedContainers())
        {
            if (container.TranslatePoint(default, list) is not { } top) continue;
            if (y >= top.Y && y < top.Y + container.Bounds.Height) return list.IndexFromContainer(container);
        }

        return y > start.Y && index >= 0 && IsBelowLast(y) ? list.ItemCount - 1 : index;
    }

    private bool IsBelowLast(double y) =>
        list.ContainerFromIndex(list.ItemCount - 1) is { } last
        && last.TranslatePoint(new Point(0, last.Bounds.Height), list) is { } bottom
        && y >= bottom.Y;

    private void Finish(IPointer? pointer)
    {
        var wasDragging = dragging;
        item = null;
        dragging = false;
        if (!wasDragging) return;
        list.ClearValue(InputElement.CursorProperty);
        pointer?.Capture(null);
    }
}
