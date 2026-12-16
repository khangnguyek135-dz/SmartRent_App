using System.Windows;
using System.Windows.Controls;

namespace SmartRent.Desktop.Components.Common;

/// <summary>
/// Lưới tự chia số cột theo chiều rộng khả dụng (tối thiểu <see cref="MinColumnWidth"/>, tối đa <see cref="MaxColumns"/>).
/// Phần tử con có thể chiếm nhiều cột qua <c>ResponsiveGrid.Span</c>. Các ô cùng hàng được kéo bằng chiều cao.
/// Dùng cho hàng KPI, lưới biểu đồ, lưới card — tránh vỡ bố cục ở 1366×768 hoặc khi thu nhỏ cửa sổ.
/// </summary>
public sealed class ResponsiveGrid : Panel
{
    public static readonly DependencyProperty MinColumnWidthProperty = DependencyProperty.Register(
        nameof(MinColumnWidth), typeof(double), typeof(ResponsiveGrid), new FrameworkPropertyMetadata(280d, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty MaxColumnsProperty = DependencyProperty.Register(
        nameof(MaxColumns), typeof(int), typeof(ResponsiveGrid), new FrameworkPropertyMetadata(4, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty ColumnSpacingProperty = DependencyProperty.Register(
        nameof(ColumnSpacing), typeof(double), typeof(ResponsiveGrid), new FrameworkPropertyMetadata(16d, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty RowSpacingProperty = DependencyProperty.Register(
        nameof(RowSpacing), typeof(double), typeof(ResponsiveGrid), new FrameworkPropertyMetadata(16d, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty SpanProperty = DependencyProperty.RegisterAttached(
        "Span", typeof(int), typeof(ResponsiveGrid), new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsParentMeasure));

    public double MinColumnWidth { get => (double)GetValue(MinColumnWidthProperty); set => SetValue(MinColumnWidthProperty, value); }
    public int MaxColumns { get => (int)GetValue(MaxColumnsProperty); set => SetValue(MaxColumnsProperty, value); }
    public double ColumnSpacing { get => (double)GetValue(ColumnSpacingProperty); set => SetValue(ColumnSpacingProperty, value); }
    public double RowSpacing { get => (double)GetValue(RowSpacingProperty); set => SetValue(RowSpacingProperty, value); }

    public static int GetSpan(DependencyObject o) => (int)o.GetValue(SpanProperty);
    public static void SetSpan(DependencyObject o, int value) => o.SetValue(SpanProperty, value);

    /// <summary>Số cột đang dùng (để view có thể điều chỉnh nội dung).</summary>
    public int ActualColumns { get; private set; } = 1;

    /// <summary>
    /// Chọn số cột chia đều số phần tử (ví dụ 6 thẻ: 6 → 3 → 2 cột) để không còn một thẻ lẻ ở hàng cuối.
    /// Chỉ áp dụng khi các phần tử đều chiếm 1 cột.
    /// </summary>
    public bool BalanceColumns
    {
        get => (bool)GetValue(BalanceColumnsProperty);
        set => SetValue(BalanceColumnsProperty, value);
    }

    public static readonly DependencyProperty BalanceColumnsProperty = DependencyProperty.Register(
        nameof(BalanceColumns), typeof(bool), typeof(ResponsiveGrid), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

    private int ColumnsFor(double width)
    {
        if (double.IsInfinity(width) || width <= 0) return Math.Max(1, MaxColumns);
        var cols = (int)Math.Floor((width + ColumnSpacing) / (MinColumnWidth + ColumnSpacing));
        cols = Math.Clamp(cols, 1, Math.Max(1, MaxColumns));
        if (BalanceColumns)
        {
            var visible = InternalChildren.Cast<UIElement>().Count(c => c.Visibility != Visibility.Collapsed);
            if (visible > cols)
                while (cols > 1 && visible % cols != 0) cols--;
        }
        return cols;
    }

    private List<(UIElement Child, int Row, int Column, int Span)> Layout(int columns)
    {
        var result = new List<(UIElement, int, int, int)>();
        int row = 0, column = 0;
        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility == Visibility.Collapsed) continue;
            var span = Math.Clamp(GetSpan(child), 1, columns);
            if (column + span > columns)
            {
                row++;
                column = 0;
            }
            result.Add((child, row, column, span));
            column += span;
            if (column >= columns)
            {
                row++;
                column = 0;
            }
        }
        return result;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? MaxColumns * MinColumnWidth + (MaxColumns - 1) * ColumnSpacing : availableSize.Width;
        var columns = ColumnsFor(width);
        ActualColumns = columns;
        var columnWidth = Math.Max(0, (width - ColumnSpacing * (columns - 1)) / columns);
        var rowHeights = new Dictionary<int, double>();

        foreach (var (child, row, _, span) in Layout(columns))
        {
            child.Measure(new Size(columnWidth * span + ColumnSpacing * (span - 1), double.PositiveInfinity));
            rowHeights[row] = Math.Max(rowHeights.GetValueOrDefault(row), child.DesiredSize.Height);
        }
        foreach (UIElement child in InternalChildren)
            if (child.Visibility == Visibility.Collapsed) child.Measure(new Size(0, 0));

        var height = rowHeights.Values.Sum() + RowSpacing * Math.Max(0, rowHeights.Count - 1);
        return new Size(double.IsInfinity(availableSize.Width) ? width : availableSize.Width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var columns = ColumnsFor(finalSize.Width);
        var columnWidth = Math.Max(0, (finalSize.Width - ColumnSpacing * (columns - 1)) / columns);
        var items = Layout(columns);
        var rowHeights = items.GroupBy(i => i.Row).ToDictionary(g => g.Key, g => g.Max(i => i.Child.DesiredSize.Height));
        var rowTops = new Dictionary<int, double>();
        double y = 0;
        foreach (var row in rowHeights.Keys.OrderBy(r => r))
        {
            rowTops[row] = y;
            y += rowHeights[row] + RowSpacing;
        }

        foreach (var (child, row, column, span) in items)
        {
            var x = column * (columnWidth + ColumnSpacing);
            var w = columnWidth * span + ColumnSpacing * (span - 1);
            child.Arrange(new Rect(x, rowTops[row], w, rowHeights[row]));
        }
        return finalSize;
    }
}

/// <summary>Nguồn dữ liệu giả cho skeleton.</summary>
public static class SkeletonRows
{
    public static int[] Eight { get; } = [.. Enumerable.Range(0, 8)];
    public static int[] Four { get; } = [.. Enumerable.Range(0, 4)];
}
