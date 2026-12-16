using System.Windows;
using System.Windows.Controls;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Components.Tables;

/// <summary>Thanh phân trang dùng chung: phạm vi bản ghi, số dòng/trang, điều hướng trang.</summary>
public partial class Pagination : UserControl
{
    public static readonly DependencyProperty PagingProperty = DependencyProperty.Register(nameof(Paging), typeof(PagingState), typeof(Pagination));

    public Pagination() => InitializeComponent();

    public PagingState? Paging { get => (PagingState?)GetValue(PagingProperty); set => SetValue(PagingProperty, value); }
}
