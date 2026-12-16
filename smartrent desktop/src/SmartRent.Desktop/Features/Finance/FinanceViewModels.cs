using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using Microsoft.Extensions.Logging;
using SkiaSharp;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Charts;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Components.Forms;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Finance;

public sealed record CategoryShare(string Name, string ColorHex, decimal Amount, decimal Share);

/// <summary>
/// Thu chi vận hành: tổng hợp khoảng ngày (thực thu tiền phòng · thu khác · chi · chênh lệch; cọc tách riêng), chi theo danh mục,
/// sổ thu chi (thêm/sửa/hủy có lý do — không xóa chứng từ), quản lý danh mục.
/// </summary>
public sealed partial class FinanceViewModel : ListPageViewModel<CashEntryRow>
{
    private readonly IFinanceService _finance;
    private readonly IOccupancyService _occupancy;
    private readonly ILookupService _lookup;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IUserContext _user;
    private readonly IThemeService _theme;
    private readonly IClock _clock;
    private bool _suppress;

    public FinanceViewModel(IFinanceService finance, IOccupancyService occupancy, ILookupService lookup, IDialogService dialogs, IToastService toast, IUserContext user,
        IThemeService theme, IClock clock, ILogger<FinanceViewModel> logger)
    {
        _finance = finance;
        _occupancy = occupancy;
        _lookup = lookup;
        _dialogs = dialogs;
        _toast = toast;
        _user = user;
        _theme = theme;
        _clock = clock;
        Logger = logger;
        Title = "Thu chi";
        var today = clock.Today;
        From = new DateTime(today.Year, today.Month, 1);
        To = today.ToDateTime(TimeOnly.MinValue);
        _theme.ThemeChanged += OnThemeChanged;
    }

    public ObservableCollection<LookupItem> Properties { get; } = [];
    public ObservableCollection<CategoryItem> FilterCategories { get; } = [];
    public ObservableCollection<CategoryItem> Categories { get; } = [];
    public ObservableCollection<CategoryShare> ExpenseShares { get; } = [];
    public bool CanManage => _user.Can(Permission.ManageFinance);

    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial DateTime? From { get; set; }
    [ObservableProperty] public partial DateTime? To { get; set; }
    /// <summary>all · Income · Expense</summary>
    [ObservableProperty] public partial string Direction { get; set; } = "all";
    [ObservableProperty] public partial CategoryItem? SelectedCategory { get; set; }
    [ObservableProperty] public partial bool IncludeVoided { get; set; }
    [ObservableProperty] public partial CashSummary? Summary { get; set; }
    [ObservableProperty] public partial int SelectedTab { get; set; }
    [ObservableProperty] public partial ISeries[] ExpenseSeries { get; set; } = [];
    [ObservableProperty] public partial SolidColorPaint? TooltipBackground { get; set; }
    [ObservableProperty] public partial SolidColorPaint? TooltipText { get; set; }

    public string NetTone => Summary?.NetCashflow < 0 ? "Danger" : "Success";
    public decimal TotalIn => (Summary?.RentCollected ?? 0) + (Summary?.OtherIncome ?? 0);

    protected override EntityKind[] WatchedKinds => [EntityKind.CashEntry, EntityKind.Payment, EntityKind.Deposit];
    protected override bool HasActiveFilters => base.HasActiveFilters || SelectedProperty?.Id > 0 || Direction != "all" || SelectedCategory?.Id > 0 || IncludeVoided;

    partial void OnSelectedPropertyChanged(LookupItem? value) { if (!_suppress) FilterChanged(); }
    partial void OnFromChanged(DateTime? value) { if (!_suppress) FilterChanged(); }
    partial void OnToChanged(DateTime? value) { if (!_suppress) FilterChanged(); }
    partial void OnSelectedCategoryChanged(CategoryItem? value) { if (!_suppress) FilterChanged(); }
    partial void OnIncludeVoidedChanged(bool value) { if (!_suppress) FilterChanged(); }

    partial void OnDirectionChanged(string value)
    {
        RefreshFilterCategories();
        if (!_suppress) FilterChanged();
    }

    private void RefreshFilterCategories()
    {
        var keep = SelectedCategory?.Id;
        _suppress = true;
        FilterCategories.Clear();
        FilterCategories.Add(new CategoryItem(0, "Tất cả danh mục", CashDirection.Income, "", "#94A3B8", true, false, 0));
        CashDirection? dir = Direction switch { "Income" => CashDirection.Income, "Expense" => CashDirection.Expense, _ => null };
        foreach (var c in _finance.GetCategories(dir)) FilterCategories.Add(c);
        SelectedCategory = FilterCategories.FirstOrDefault(c => c.Id == keep) ?? FilterCategories[0];
        _suppress = false;
    }

    private (DateOnly From, DateOnly To) Range()
    {
        var today = _clock.Today;
        var from = From is { } f ? DateOnly.FromDateTime(f) : new DateOnly(today.Year, today.Month, 1);
        var to = To is { } t ? DateOnly.FromDateTime(t) : today;
        return from <= to ? (from, to) : (to, from);
    }

    private int? PropertyId => SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null;

    protected override void ApplyParameter(object? parameter, bool isBack)
    {
        if (Properties.Count == 0)
        {
            Properties.Add(new LookupItem(0, "Tất cả cơ sở"));
            foreach (var p in _lookup.GetProperties()) Properties.Add(p);
            _suppress = true;
            SelectedProperty = Properties[0];
            _suppress = false;
            RefreshFilterCategories();
        }
        if (isBack || parameter is not string filter) return;
        _suppress = true;
        if (filter is "Income" or "Expense") Direction = filter;
        _suppress = false;
        RefreshFilterCategories();
        Paging.Reset();
    }

    protected override void ResetFilters()
    {
        _suppress = true;
        SelectedProperty = Properties.FirstOrDefault();
        Direction = "all";
        IncludeVoided = false;
        var today = _clock.Today;
        From = new DateTime(today.Year, today.Month, 1);
        To = today.ToDateTime(TimeOnly.MinValue);
        _suppress = false;
        RefreshFilterCategories();
    }

    protected override Task<PagedResult<CashEntryRow>> QueryAsync(CancellationToken ct)
    {
        var (from, to) = Range();
        CashDirection? dir = Direction switch { "Income" => CashDirection.Income, "Expense" => CashDirection.Expense, _ => null };
        return _finance.GetEntriesAsync(new CashQuery(SearchText, PropertyId, dir, SelectedCategory?.Id is > 0 ? SelectedCategory.Id : null, from, to, IncludeVoided,
            Paging.PageIndex, Paging.PageSize, SortBy, SortDescending), ct);
    }

    protected override async Task OnLoadedAsync(CancellationToken ct)
    {
        var (from, to) = Range();
        Summary = await _finance.GetSummaryAsync(from, to, PropertyId, ct);
        Subtitle = $"{DateFormats.Date(from)} – {DateFormats.Date(to)} · thực thu theo ngày nhận tiền, chi theo ngày chứng từ";
        OnPropertyChanged(nameof(NetTone));
        OnPropertyChanged(nameof(TotalIn));
        LoadCategories();
        BuildChart();
    }

    private void LoadCategories()
    {
        Categories.Clear();
        foreach (var c in _finance.GetCategories(null, includeArchived: true).OrderBy(c => c.IsArchived).ThenBy(c => c.Direction).ThenBy(c => c.Name)) Categories.Add(c);
    }

    private void BuildChart()
    {
        var p = _theme.IsDark ? ChartPalette.Dark : ChartPalette.Light;
        TooltipBackground = new SolidColorPaint(p.TooltipBackground);
        TooltipText = new SolidColorPaint(p.TooltipText) { SKTypeface = ChartStyles.Typeface };
        var expenses = (Summary?.ByCategory ?? []).Where(c => c.Direction == CashDirection.Expense && c.Amount > 0).OrderByDescending(c => c.Amount).ToList();
        var total = expenses.Sum(e => e.Amount);
        ExpenseShares.Clear();
        foreach (var e in expenses) ExpenseShares.Add(new CategoryShare(e.Name, e.ColorHex, e.Amount, total == 0 ? 0 : e.Amount / total));
        ExpenseSeries = expenses.Select(e => (ISeries)new PieSeries<double>
        {
            Name = e.Name,
            Values = [(double)e.Amount],
            Fill = new SolidColorPaint(SKColor.TryParse(e.ColorHex, out var color) ? color : p.Neutral),
            Stroke = new SolidColorPaint(p.Surface) { StrokeThickness = 3 },
            InnerRadius = 58,
            HoverPushout = 4,
            ToolTipLabelFormatter = point => Money.Format((decimal)point.Coordinate.PrimaryValue)
        }).ToArray();
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        if (HasLoadedOnce) BuildChart();
    }

    [RelayCommand] private void SetDirection(string? direction) { Direction = direction ?? "all"; SelectedTab = 0; }

    [RelayCommand] private Task NewIncomeAsync() => OpenEntryAsync(null, CashDirection.Income);
    [RelayCommand] private Task NewExpenseAsync() => OpenEntryAsync(null, CashDirection.Expense);
    [RelayCommand] private Task EditAsync(CashEntryRow? row) => row is null || row.IsVoided || !CanManage ? Task.CompletedTask : OpenEntryAsync(row, row.Direction);
    [RelayCommand] private Task OpenAsync(CashEntryRow? row) => EditAsync(row);

    private async Task OpenEntryAsync(CashEntryRow? row, CashDirection direction)
    {
        var dialog = new CashEntryDialogViewModel(_finance, _occupancy, _lookup, _clock, direction, row);
        if (!await _dialogs.ShowAsync<bool>(dialog)) return;
        _toast.Success(row is null ? "Đã ghi khoản thu chi" : "Đã cập nhật khoản thu chi");
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task VoidAsync(CashEntryRow? row)
    {
        if (row is null || row.IsVoided) return;
        var confirm = await _dialogs.ConfirmWithReasonAsync($"Hủy khoản {row.Code}", $"{row.Description} — {Money.Format(row.Amount)} sẽ không còn tính vào tổng thu chi.",
            "Hủy khoản", DialogTone.Danger, "Chứng từ được giữ lại (không xóa) để đối soát; ghi nhật ký kèm lý do.", "Ví dụ: ghi trùng, nhập sai số tiền");
        if (!confirm.Confirmed) return;
        var result = await _finance.VoidEntryAsync(row.Id, confirm.Reason!);
        if (result.Success) _toast.Success(result.Message ?? "Đã hủy khoản thu chi");
        else _toast.Error("Không hủy được", result.Message);
        await ReloadAsync();
    }

    [RelayCommand] private Task NewCategoryAsync() => OpenCategoryAsync(null);
    [RelayCommand] private Task EditCategoryAsync(CategoryItem? c) => c is null || c.IsSystem || c.IsArchived ? Task.CompletedTask : OpenCategoryAsync(c);

    private async Task OpenCategoryAsync(CategoryItem? category)
    {
        if (await _dialogs.ShowAsync<bool>(new CategoryDialogViewModel(_finance, category)))
        {
            _toast.Success(category is null ? "Đã thêm danh mục" : "Đã cập nhật danh mục");
            LoadCategories();
            RefreshFilterCategories();
        }
    }

    [RelayCommand]
    private async Task ArchiveCategoryAsync(CategoryItem? c)
    {
        if (c is null || c.IsSystem || c.IsArchived) return;
        if (!await _dialogs.ConfirmAsync($"Lưu trữ danh mục “{c.Name}”", "Danh mục không còn chọn được cho khoản mới; các khoản đã ghi giữ nguyên danh mục.", "Lưu trữ", DialogTone.Warning)) return;
        var result = await _finance.ArchiveCategoryAsync(c.Id);
        if (result.Success) _toast.Success(result.Message ?? "Đã lưu trữ danh mục");
        else _toast.Error("Không lưu trữ được", result.Message);
        LoadCategories();
        RefreshFilterCategories();
    }

    public override void Dispose()
    {
        _theme.ThemeChanged -= OnThemeChanged;
        base.Dispose();
    }
}

/// <summary>Thêm/sửa khoản thu chi. Khoản liên kết ticket chỉ sửa được số tiền/nội dung — liên kết giữ nguyên.</summary>
public sealed partial class CashEntryDialogViewModel : DialogViewModel
{
    private readonly IFinanceService _finance;
    private readonly IOccupancyService _occupancy;
    private readonly IClock _clock;
    private readonly CashEntryRow? _existing;

    public CashEntryDialogViewModel(IFinanceService finance, IOccupancyService occupancy, ILookupService lookup, IClock clock, CashDirection direction, CashEntryRow? existing)
    {
        _finance = finance;
        _occupancy = occupancy;
        _clock = clock;
        _existing = existing;
        Direction = direction;
        Title = existing is not null ? $"Sửa khoản {existing.Code}" : direction == CashDirection.Income ? "Ghi khoản thu khác" : "Ghi khoản chi";
        Subtitle = direction == CashDirection.Income
            ? "Thu ngoài hóa đơn tiền phòng (ví dụ: thanh lý đồ, phí giữ xe vãng lai). Tiền phòng ghi qua Giao dịch thu."
            : "Chi phí vận hành: sửa chữa, điện nước tổng, lương, vệ sinh…";
        foreach (var c in finance.GetCategories(direction)) CategoryOptions.Add(c);
        PropertyOptions.Add(new LookupItem(0, "Không gắn cơ sở (chung)"));
        foreach (var p in lookup.GetProperties()) PropertyOptions.Add(p);
        Method = Methods.First(m => m.Value == PaymentMethod.Cash);
        if (existing is not null)
        {
            Category = CategoryOptions.FirstOrDefault(c => c.Id == existing.CategoryId);
            Amount = existing.Amount;
            Date = existing.Date.ToDateTime(TimeOnly.MinValue);
            SelectedProperty = PropertyOptions.FirstOrDefault(p => p.Id == (existing.PropertyId ?? 0));
            Description = existing.Description;
            Method = Methods.FirstOrDefault(m => m.Value == existing.Method) ?? Method;
            Counterparty = existing.Counterparty;
            Reference = existing.Reference;
            LoadRooms();
            Room = RoomOptions.FirstOrDefault(r => r.Code == existing.RoomCode);
        }
        else
        {
            Date = clock.Today.ToDateTime(TimeOnly.MinValue);
            SelectedProperty = PropertyOptions[0];
        }
    }

    public CashDirection Direction { get; }
    public bool IsLinkedToTicket => _existing?.TicketId is not null;
    public ObservableCollection<CategoryItem> CategoryOptions { get; } = [];
    public ObservableCollection<LookupItem> PropertyOptions { get; } = [];
    public ObservableCollection<RoomOption> RoomOptions { get; } = [];
    public IReadOnlyList<EnumOption<PaymentMethod>> Methods => EnumOptions.CashMethods;

    [ObservableProperty] public partial CategoryItem? Category { get; set; }
    [ObservableProperty] public partial decimal? Amount { get; set; }
    [ObservableProperty] public partial DateTime? Date { get; set; }
    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial RoomOption? Room { get; set; }
    [ObservableProperty] public partial string? Description { get; set; }
    [ObservableProperty] public partial EnumOption<PaymentMethod>? Method { get; set; }
    [ObservableProperty] public partial string? Counterparty { get; set; }
    [ObservableProperty] public partial string? Reference { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }

    public bool HasRooms => RoomOptions.Count > 0;

    partial void OnSelectedPropertyChanged(LookupItem? value)
    {
        LoadRooms();
        Room = null;
    }

    private void LoadRooms()
    {
        RoomOptions.Clear();
        if (SelectedProperty?.Id is > 0) foreach (var r in _occupancy.GetRoomOptions(SelectedProperty.Id)) RoomOptions.Add(r);
        OnPropertyChanged(nameof(HasRooms));
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        SetError(nameof(Category), Category is null ? "Vui lòng chọn danh mục." : null);
        SetError(nameof(Amount), Validators.Positive(Amount, "số tiền"));
        SetError(nameof(Date), Date is null ? "Vui lòng chọn ngày." : DateOnly.FromDateTime(Date.Value) > _clock.Today ? "Ngày không được ở tương lai." : null);
        SetError(nameof(Description), Validators.Text(Description, "nội dung", 300));
        if (HasErrors) return;
        IsBusy = true;
        try
        {
            var input = new CashEntryInput(Direction, Category!.Id, Amount!.Value, DateOnly.FromDateTime(Date!.Value), SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null, Room?.Id,
                Description!.Trim(), Method?.Value ?? PaymentMethod.Cash, Counterparty, Reference, _existing?.TicketId);
            OperationResult result = _existing is null ? await _finance.CreateEntryAsync(input) : await _finance.UpdateEntryAsync(_existing.Id, input);
            if (!result.Success)
            {
                GeneralError = MapErrors(result);
                return;
            }
            Close(true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Lỗi service dùng tên trường của input (CategoryId, PropertyId…) — ánh xạ về thuộc tính của form.</summary>
    private string? MapErrors(OperationResult result)
    {
        string? general = null;
        foreach (var e in result.Errors)
        {
            var field = e.Field switch { "CategoryId" => nameof(Category), "PropertyId" => nameof(SelectedProperty), "RoomId" => nameof(Room), "Method" => nameof(Method), _ => e.Field };
            if (string.IsNullOrEmpty(field) || field == "TicketId") general ??= e.Message;
            else SetError(field, e.Message);
        }
        return general ?? (result.Errors.Count == 0 ? result.Message : null);
    }
}

public sealed partial class CategoryDialogViewModel : DialogViewModel
{
    private readonly IFinanceService _finance;
    private readonly CategoryItem? _existing;

    public static IReadOnlyList<string> Palette { get; } = ["#2563EB", "#7C3AED", "#0891B2", "#16A34A", "#F59E0B", "#DC2626", "#DB2777", "#64748B"];

    public CategoryDialogViewModel(IFinanceService finance, CategoryItem? existing)
    {
        _finance = finance;
        _existing = existing;
        Title = existing is null ? "Thêm danh mục thu chi" : $"Sửa danh mục “{existing.Name}”";
        Name = existing?.Name ?? string.Empty;
        IsExpense = existing?.Direction != CashDirection.Income;
        ColorHex = existing?.ColorHex ?? Palette[0];
        CanChangeDirection = existing is null || existing.Entries == 0;
    }

    public override DialogSize Size => DialogSize.Small;
    public bool CanChangeDirection { get; }
    [ObservableProperty] public partial string Name { get; set; }
    [ObservableProperty] public partial bool IsExpense { get; set; }
    [ObservableProperty] public partial string ColorHex { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }

    [RelayCommand] private void PickColor(string? hex) { if (hex is not null) ColorHex = hex; }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        SetError(nameof(Name), Validators.Text(Name, "tên danh mục", 60));
        if (HasErrors) return;
        IsBusy = true;
        try
        {
            var result = await _finance.SaveCategoryAsync(_existing?.Id, Name.Trim(), IsExpense ? CashDirection.Expense : CashDirection.Income, ColorHex);
            if (!result.Success)
            {
                GeneralError = ApplyErrors(result) ?? FirstError;
                return;
            }
            Close(true);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
