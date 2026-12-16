using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SmartRent.Desktop.Behaviors;

/// <summary>
/// Sắp xếp phía ViewModel (trên toàn tập dữ liệu, không chỉ trang đang xem) và mở hàng bằng double-click/Enter.
/// <c>Sort</c>: lệnh nhận "Cột" hoặc "-Cột"; <c>CurrentSort</c>: đồng bộ mũi tên sắp xếp khi quay lại trang.
/// </summary>
public static class DataGridBehaviors
{
    public static readonly DependencyProperty SortCommandProperty = DependencyProperty.RegisterAttached(
        "SortCommand", typeof(ICommand), typeof(DataGridBehaviors), new PropertyMetadata(null, OnSortCommandChanged));

    public static ICommand? GetSortCommand(DependencyObject o) => (ICommand?)o.GetValue(SortCommandProperty);
    public static void SetSortCommand(DependencyObject o, ICommand? value) => o.SetValue(SortCommandProperty, value);

    public static readonly DependencyProperty CurrentSortProperty = DependencyProperty.RegisterAttached(
        "CurrentSort", typeof(string), typeof(DataGridBehaviors), new PropertyMetadata(null, OnCurrentSortChanged));

    public static string? GetCurrentSort(DependencyObject o) => (string?)o.GetValue(CurrentSortProperty);
    public static void SetCurrentSort(DependencyObject o, string? value) => o.SetValue(CurrentSortProperty, value);

    public static readonly DependencyProperty OpenCommandProperty = DependencyProperty.RegisterAttached(
        "OpenCommand", typeof(ICommand), typeof(DataGridBehaviors), new PropertyMetadata(null, OnOpenCommandChanged));

    public static ICommand? GetOpenCommand(DependencyObject o) => (ICommand?)o.GetValue(OpenCommandProperty);
    public static void SetOpenCommand(DependencyObject o, ICommand? value) => o.SetValue(OpenCommandProperty, value);

    private static void OnSortCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not DataGrid grid) return;
        grid.Sorting -= OnSorting;
        if (e.NewValue is not null) grid.Sorting += OnSorting;
    }

    private static void OnSorting(object sender, DataGridSortingEventArgs e)
    {
        var grid = (DataGrid)sender;
        e.Handled = true;
        var member = e.Column.SortMemberPath;
        if (string.IsNullOrEmpty(member)) return;
        var descending = e.Column.SortDirection == ListSortDirection.Ascending;
        foreach (var column in grid.Columns) if (!ReferenceEquals(column, e.Column)) column.SortDirection = null;
        e.Column.SortDirection = descending ? ListSortDirection.Descending : ListSortDirection.Ascending;
        var command = GetSortCommand(grid);
        var parameter = (descending ? "-" : string.Empty) + member;
        if (command?.CanExecute(parameter) == true) command.Execute(parameter);
    }

    private static void OnCurrentSortChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not DataGrid grid) return;
        void Apply()
        {
            var value = e.NewValue as string;
            var descending = value?.StartsWith('-') == true;
            var member = descending ? value![1..] : value;
            foreach (var column in grid.Columns)
                column.SortDirection = member is not null && column.SortMemberPath == member
                    ? descending ? ListSortDirection.Descending : ListSortDirection.Ascending
                    : null;
        }
        if (grid.IsLoaded) Apply();
        else grid.Loaded += (_, _) => Apply();
    }

    private static void OnOpenCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not DataGrid grid) return;
        grid.MouseDoubleClick -= OnDoubleClick;
        grid.PreviewKeyDown -= OnKeyDown;
        if (e.NewValue is null) return;
        grid.MouseDoubleClick += OnDoubleClick;
        grid.PreviewKeyDown += OnKeyDown;
    }

    private static void OnDoubleClick(object sender, MouseButtonEventArgs e)
    {
        var grid = (DataGrid)sender;
        // Chỉ mở khi double-click trên một hàng (không phải header/thanh cuộn).
        var source = e.OriginalSource as DependencyObject;
        while (source is not null and not DataGridRow) source = source is Visual ? VisualTreeHelper.GetParent(source) : LogicalTreeHelper.GetParent(source);
        if (source is DataGridRow row) Execute(grid, row.Item);
    }

    private static void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        var grid = (DataGrid)sender;
        if (grid.SelectedItem is { } item)
        {
            Execute(grid, item);
            e.Handled = true;
        }
    }

    private static void Execute(DataGrid grid, object item)
    {
        var command = GetOpenCommand(grid);
        if (command?.CanExecute(item) == true) command.Execute(item);
    }
}
