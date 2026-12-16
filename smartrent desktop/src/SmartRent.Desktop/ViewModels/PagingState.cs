using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SmartRent.Desktop.ViewModels;

/// <summary>
/// Trạng thái phân trang dùng chung (trang hiển thị cho người dùng bắt đầu từ 1).
/// Đổi trang/số dòng phát sự kiện <see cref="Changed"/> để ViewModel tải lại — lọc luôn trên toàn tập dữ liệu.
/// </summary>
public sealed partial class PagingState : ObservableObject
{
    public static readonly int[] PageSizes = [10, 20, 50, 100];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageNumber), nameof(RangeText), nameof(CanGoPrevious), nameof(CanGoNext), nameof(Pages))]
    [NotifyCanExecuteChangedFor(nameof(PreviousCommand), nameof(NextCommand), nameof(FirstCommand), nameof(LastCommand))]
    public partial int PageIndex { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageCount), nameof(RangeText), nameof(CanGoNext), nameof(Pages))]
    [NotifyCanExecuteChangedFor(nameof(NextCommand), nameof(LastCommand))]
    public partial int PageSize { get; set; } = 20;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageCount), nameof(RangeText), nameof(CanGoNext), nameof(Pages), nameof(HasItems))]
    [NotifyCanExecuteChangedFor(nameof(NextCommand), nameof(LastCommand))]
    public partial int TotalCount { get; set; }

    public event EventHandler? Changed;

    public int PageNumber => PageIndex + 1;
    public int PageCount => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)Math.Max(1, PageSize)));
    public bool CanGoPrevious => PageIndex > 0;
    public bool CanGoNext => PageIndex < PageCount - 1;
    public bool HasItems => TotalCount > 0;

    public string RangeText => TotalCount == 0
        ? "Không có bản ghi"
        : $"Hiển thị {PageIndex * PageSize + 1:N0}–{Math.Min(TotalCount, (PageIndex + 1) * PageSize):N0} trên {TotalCount:N0}";

    /// <summary>Danh sách số trang rút gọn: 1 … 4 5 6 … 12 (0 = dấu “…”).</summary>
    public IReadOnlyList<int> Pages
    {
        get
        {
            var count = PageCount;
            var current = PageNumber;
            var set = new SortedSet<int> { 1, count, current, current - 1, current + 1 };
            var result = new List<int>();
            var last = 0;
            foreach (var p in set.Where(p => p >= 1 && p <= count))
            {
                if (last > 0 && p - last > 1) result.Add(0);
                result.Add(p);
                last = p;
            }
            return result;
        }
    }

    partial void OnPageSizeChanged(int value)
    {
        PageIndex = 0;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Cập nhật tổng số; tự kéo về trang hợp lệ cuối cùng nếu cần.</summary>
    public void Update(int totalCount)
    {
        TotalCount = totalCount;
        if (PageIndex > PageCount - 1) PageIndex = PageCount - 1;
    }

    public void Reset() => PageIndex = 0;

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private void Previous() => GoTo(PageIndex - 1);

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void Next() => GoTo(PageIndex + 1);

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private void First() => GoTo(0);

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void Last() => GoTo(PageCount - 1);

    [RelayCommand]
    private void GoToPage(int pageNumber)
    {
        if (pageNumber > 0) GoTo(pageNumber - 1);
    }

    private void GoTo(int index)
    {
        index = Math.Clamp(index, 0, PageCount - 1);
        if (index == PageIndex) return;
        PageIndex = index;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
