using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SmartRent.Desktop.Features.Shell;

/// <summary>
/// Code-behind chỉ xử lý thuần giao diện: phím tắt focus ô tìm kiếm, điều khiển popup kết quả,
/// tự thu gọn sidebar khi cửa sổ hẹp.
/// </summary>
public partial class ShellView : UserControl
{
    private const double NarrowWidth = 1180;

    public ShellView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            var window = Window.GetWindow(this);
            if (window is not null) window.PreviewKeyDown += OnWindowPreviewKeyDown;
        };
        Unloaded += (_, _) =>
        {
            var window = Window.GetWindow(this);
            if (window is not null) window.PreviewKeyDown -= OnWindowPreviewKeyDown;
        };
    }

    private ShellViewModel? ViewModel => DataContext as ShellViewModel;

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
        {
            GlobalSearch.Focus();
            GlobalSearch.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && !e.Handled && ViewModel?.Drawer.IsOpen == true)
        {
            ViewModel.Drawer.Close();
            e.Handled = true;
        }
    }

    private void OnDrawerOverlayClick(object sender, MouseButtonEventArgs e) => ViewModel?.Drawer.Close();

    private void OnShellSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (ViewModel is { } vm) vm.IsNarrowWindow = e.NewSize.Width < NarrowWidth;
    }

    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        if (ViewModel is not { } vm) return;
        switch (e.Key)
        {
            case Key.Down when vm.SearchResults.Count > 0:
                vm.IsSearchOpen = true;
                SearchList.SelectedIndex = 0;
                (SearchList.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem)?.Focus();
                e.Handled = true;
                break;
            case Key.Enter when vm.SearchResults.Count > 0:
                vm.OpenSearchResultCommand.Execute(vm.SearchResults[0]);
                e.Handled = true;
                break;
            case Key.Escape:
                vm.IsSearchOpen = false;
                e.Handled = true;
                break;
        }
    }

    private void OnSearchListKeyDown(object sender, KeyEventArgs e)
    {
        if (ViewModel is not { } vm) return;
        if (e.Key == Key.Enter && vm.SelectedSearchResult is { } result)
        {
            vm.OpenSearchResultCommand.Execute(result);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            vm.IsSearchOpen = false;
            GlobalSearch.Focus();
            e.Handled = true;
        }
    }

    private void OnSearchResultClicked(object sender, MouseButtonEventArgs e)
    {
        if (ViewModel is { SelectedSearchResult: { } result } vm) vm.OpenSearchResultCommand.Execute(result);
    }

    private void OnSearchPopupClosed(object? sender, EventArgs e)
    {
        if (ViewModel is { } vm) vm.IsSearchOpen = false;
    }
}
