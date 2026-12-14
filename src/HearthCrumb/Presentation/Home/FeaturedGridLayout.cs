using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace HearthCrumb.Presentation.Home;

/// <summary>
/// "Fresh today" grid (US-HOME-01, ui-contract responsive table): equal-width columns, at most <see cref="MaxColumns"/>
/// (2 Compact / 3 Medium / 4 Expanded via <c>{utu:Responsive}</c>) and never narrower than <see cref="MinItemWidth"/>; each row
/// is as tall as its tallest tile, so wrapped names and 200 % text never clip (NFR-A11Y-03). At most 8 tiles: not virtualized.
/// </summary>
public sealed partial class FeaturedGridLayout : NonVirtualizingLayout
{
    public static readonly DependencyProperty MaxColumnsProperty =
        DependencyProperty.Register(nameof(MaxColumns), typeof(int), typeof(FeaturedGridLayout),
            new PropertyMetadata(4, (d, _) => ((FeaturedGridLayout)d).InvalidateMeasure()));

    /// <summary>Upper bound on columns for the current breakpoint (default 4: without it the width fit alone still gives 2 at Compact).</summary>
    public int MaxColumns { get => (int)GetValue(MaxColumnsProperty); set => SetValue(MaxColumnsProperty, value); }

    public double MinItemWidth { get; set; } = 140;

    public double ColumnSpacing { get; set; } = 12;

    public double RowSpacing { get; set; } = 12;

    private int Columns(double width)
    {
        var max = Math.Max(1, MaxColumns);
        if (double.IsInfinity(width)) return max;
        var fit = Math.Max(1, (int)((width + ColumnSpacing) / (MinItemWidth + ColumnSpacing)));
        return Math.Min(max, fit);
    }

    private double ItemWidth(double width, int columns) =>
        double.IsInfinity(width) ? MinItemWidth : Math.Max(0, (width - ColumnSpacing * (columns - 1)) / columns);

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
