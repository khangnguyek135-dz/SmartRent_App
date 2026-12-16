using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Wpf.Ui.Controls;

namespace SmartRent.Desktop.Components.Common;

/// <summary>Trạng thái chuẩn của một danh sách/trang.</summary>
public enum ViewState { Loading, Loaded, Empty, NoResults, Error }

public enum SkeletonKind { Table, Cards, Dashboard, Detail }

/// <summary>
/// Vùng nội dung có trạng thái: Loading (skeleton) → Loaded / Empty / NoResults / Error.
/// Phân biệt rõ “chưa có dữ liệu” với “lọc không có kết quả”.
/// </summary>
public sealed class StateView : ContentControl
{
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(
        nameof(State), typeof(ViewState), typeof(StateView), new PropertyMetadata(ViewState.Loaded));

    public static readonly DependencyProperty SkeletonProperty = DependencyProperty.Register(
        nameof(Skeleton), typeof(SkeletonKind), typeof(StateView), new PropertyMetadata(SkeletonKind.Table));

    public static readonly DependencyProperty EmptyIconProperty = DependencyProperty.Register(
        nameof(EmptyIcon), typeof(SymbolRegular), typeof(StateView), new PropertyMetadata(SymbolRegular.DocumentBulletList24));

    public static readonly DependencyProperty EmptyTitleProperty = DependencyProperty.Register(
        nameof(EmptyTitle), typeof(string), typeof(StateView), new PropertyMetadata("Chưa có dữ liệu"));

    public static readonly DependencyProperty EmptyDescriptionProperty = DependencyProperty.Register(
        nameof(EmptyDescription), typeof(string), typeof(StateView), new PropertyMetadata(null));

    public static readonly DependencyProperty EmptyActionTextProperty = DependencyProperty.Register(
        nameof(EmptyActionText), typeof(string), typeof(StateView), new PropertyMetadata(null));

    public static readonly DependencyProperty EmptyActionCommandProperty = DependencyProperty.Register(
        nameof(EmptyActionCommand), typeof(ICommand), typeof(StateView), new PropertyMetadata(null));

    public static readonly DependencyProperty NoResultsTitleProperty = DependencyProperty.Register(
        nameof(NoResultsTitle), typeof(string), typeof(StateView), new PropertyMetadata("Không tìm thấy kết quả phù hợp"));

    public static readonly DependencyProperty NoResultsDescriptionProperty = DependencyProperty.Register(
        nameof(NoResultsDescription), typeof(string), typeof(StateView), new PropertyMetadata("Thử đổi từ khóa hoặc bỏ bớt bộ lọc."));

    public static readonly DependencyProperty ClearFiltersCommandProperty = DependencyProperty.Register(
        nameof(ClearFiltersCommand), typeof(ICommand), typeof(StateView), new PropertyMetadata(null));

    public static readonly DependencyProperty ErrorMessageProperty = DependencyProperty.Register(
        nameof(ErrorMessage), typeof(string), typeof(StateView), new PropertyMetadata("Đã có lỗi khi tải dữ liệu."));

    public static readonly DependencyProperty RetryCommandProperty = DependencyProperty.Register(
        nameof(RetryCommand), typeof(ICommand), typeof(StateView), new PropertyMetadata(null));

    public ViewState State { get => (ViewState)GetValue(StateProperty); set => SetValue(StateProperty, value); }
    public SkeletonKind Skeleton { get => (SkeletonKind)GetValue(SkeletonProperty); set => SetValue(SkeletonProperty, value); }
    public SymbolRegular EmptyIcon { get => (SymbolRegular)GetValue(EmptyIconProperty); set => SetValue(EmptyIconProperty, value); }
    public string EmptyTitle { get => (string)GetValue(EmptyTitleProperty); set => SetValue(EmptyTitleProperty, value); }
    public string? EmptyDescription { get => (string?)GetValue(EmptyDescriptionProperty); set => SetValue(EmptyDescriptionProperty, value); }
    public string? EmptyActionText { get => (string?)GetValue(EmptyActionTextProperty); set => SetValue(EmptyActionTextProperty, value); }
    public ICommand? EmptyActionCommand { get => (ICommand?)GetValue(EmptyActionCommandProperty); set => SetValue(EmptyActionCommandProperty, value); }
    public string NoResultsTitle { get => (string)GetValue(NoResultsTitleProperty); set => SetValue(NoResultsTitleProperty, value); }
    public string NoResultsDescription { get => (string)GetValue(NoResultsDescriptionProperty); set => SetValue(NoResultsDescriptionProperty, value); }
    public ICommand? ClearFiltersCommand { get => (ICommand?)GetValue(ClearFiltersCommandProperty); set => SetValue(ClearFiltersCommandProperty, value); }
    public string? ErrorMessage { get => (string?)GetValue(ErrorMessageProperty); set => SetValue(ErrorMessageProperty, value); }
    public ICommand? RetryCommand { get => (ICommand?)GetValue(RetryCommandProperty); set => SetValue(RetryCommandProperty, value); }
}
