using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace HearthCrumb.Presentation.Menu;

/// <summary>
/// Product grid for the Menu (US-MENU-01, design DD-01): as many equal-width columns as fit at
/// <see cref="MinItemWidth"/> (2-up at 390 epx), each row as tall as its tallest card, so wrapped names and 200 % text
/// never clip (NFR-A11Y-03). A category holds at most ~12 items, so the layout does not virtualize.
/// </summary>
public sealed class ProductGridLayout : NonVirtualizingLayout
{
    public double MinItemWidth { get; set; } = 160;

    public double ColumnSpacing { get; set; } = 12;

    public double RowSpacing { get; set; } = 12;

    private int Columns(double width) =>
        double.IsInfinity(width) ? 2 : Math.Max(1, (int)((width + ColumnSpacing) / (MinItemWidth + ColumnSpacing)));

    private double ItemWidth(double width, int columns) =>
        double.IsInfinity(width) ? MinItemWidth : (width - ColumnSpacing * (columns - 1)) / columns;

    protected override Size MeasureOverride(NonVirtualizingLayoutContext context, Size availableSize)
    {
        var columns = Columns(availableSize.Width);
        var itemWidth = ItemWidth(availableSize.Width, columns);
        double height = 0, rowHeight = 0;
        var children = context.Children;
        for (var i = 0; i < children.Count; i++)
        {
            children[i].Measure(new Size(itemWidth, double.PositiveInfinity));
            rowHeight = Math.Max(rowHeight, children[i].DesiredSize.Height);
            if (i % columns == columns - 1 || i == children.Count - 1)
            {
                height += rowHeight + (i == children.Count - 1 ? 0 : RowSpacing);
                rowHeight = 0;
            }
        }
        var width = double.IsInfinity(availableSize.Width) ? columns * itemWidth + (columns - 1) * ColumnSpacing : availableSize.Width;
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(NonVirtualizingLayoutContext context, Size finalSize)
    {
        var columns = Columns(finalSize.Width);
        var itemWidth = ItemWidth(finalSize.Width, columns);
        var children = context.Children;
        double y = 0;
        for (var start = 0; start < children.Count; start += columns)
        {
            var end = Math.Min(start + columns, children.Count);
            double rowHeight = 0;
            for (var i = start; i < end; i++) rowHeight = Math.Max(rowHeight, children[i].DesiredSize.Height);
            for (var i = start; i < end; i++)
                children[i].Arrange(new Rect((i - start) * (itemWidth + ColumnSpacing), y, itemWidth, rowHeight));
            y += rowHeight + RowSpacing;
        }
        return finalSize;
    }
}
