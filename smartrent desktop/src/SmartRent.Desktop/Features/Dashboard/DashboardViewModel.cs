using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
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
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Dashboard;

public sealed record RoomStatusLegend(string Label, int Count, string ColorHex, decimal Share, NavigationTarget Target);

/// <summary>
/// Dashboard điều hành. Mọi số liệu lấy từ IDashboardService (Mock Data Store dùng chung) với định nghĩa thống nhất:
/// doanh thu theo kỳ ≠ thực thu theo ngày giao dịch ≠ công nợ ≠ tiền cọc ≠ dòng tiền ≠ kết quả vận hành.
/// </summary>
public sealed partial class DashboardViewModel : PageViewModel, IRecipient<DataChangedMessage>
{
    private readonly IDashboardService _dashboard;
    private readonly ILookupService _lookup;
    private readonly INavigationService _navigation;
    private readonly IUserContext _user;
    private readonly IThemeService _theme;
    private readonly IClock _clock;
    private readonly Debouncer _reloadDebouncer = new(TimeSpan.FromMilliseconds(400));
    private bool _suppressReload;

    public DashboardViewModel(IDashboardService dashboard, ILookupService lookup, INavigationService navigation, IUserContext user,
        IThemeService theme, IClock clock, ILogger<DashboardViewModel> logger)
    {
        _dashboard = dashboard;
        _lookup = lookup;
        _navigation = navigation;
        _user = user;
        _theme = theme;
        _clock = clock;
        Logger = logger;
        Title = "Bảng điều khiển";

        _suppressReload = true;
        var today = clock.Today;
        SelectedMonth = BillingMonth.FromDate(today);
        SelectedYear = today.Year;
        RangeFrom = today.AddDays(-29).ToDateTime(TimeOnly.MinValue);
        RangeTo = today.ToDateTime(TimeOnly.MinValue);
        Years = [.. Enumerable.Range(today.Year - 3, 5)];
        _suppressReload = false;

        _theme.ThemeChanged += OnThemeChanged;
        WeakReferenceMessenger.Default.Register(this);
    }

    // ───────────── Bộ lọc ─────────────

    public ObservableCollection<LookupItem> Properties { get; } = [];
    public IReadOnlyList<int> Years { get; }

    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial PeriodMode Mode { get; set; } = PeriodMode.Month;
    [ObservableProperty] public partial BillingMonth SelectedMonth { get; set; }
    [ObservableProperty] public partial int SelectedYear { get; set; }
    [ObservableProperty] public partial DateTime? RangeFrom { get; set; }
    [ObservableProperty] public partial DateTime? RangeTo { get; set; }

    partial void OnSelectedPropertyChanged(LookupItem? value) => ScheduleReload();
    partial void OnModeChanged(PeriodMode value) => ScheduleReload();
    partial void OnSelectedMonthChanged(BillingMonth value) => ScheduleReload();
    partial void OnSelectedYearChanged(int value) => ScheduleReload();
    partial void OnRangeFromChanged(DateTime? value) => ScheduleReload();
    partial void OnRangeToChanged(DateTime? value) => ScheduleReload();

    // ───────────── Dữ liệu ─────────────

    [ObservableProperty] public partial DashboardData? Data { get; set; }
    [ObservableProperty] public partial string Greeting { get; set; } = string.Empty;

    public ObservableCollection<RoomStatusLegend> RoomLegend { get; } = [];

    [ObservableProperty] public partial ISeries[] RevenueSeries { get; set; } = [];
    [ObservableProperty] public partial Axis[] RevenueXAxes { get; set; } = [];
    [ObservableProperty] public partial Axis[] RevenueYAxes { get; set; } = [];
    [ObservableProperty] public partial ISeries[] CashFlowSeries { get; set; } = [];
    [ObservableProperty] public partial Axis[] CashFlowXAxes { get; set; } = [];
    [ObservableProperty] public partial Axis[] CashFlowYAxes { get; set; } = [];
    [ObservableProperty] public partial ISeries[] RoomStatusSeries { get; set; } = [];
    [ObservableProperty] public partial SolidColorPaint? TooltipBackground { get; set; }
    [ObservableProperty] public partial SolidColorPaint? TooltipText { get; set; }

    public bool CanViewFinance => _user.Can(Permission.ViewInvoices);

    // Văn bản tính sẵn cho KPI
    public string RevenueText => Money.Format(Data?.Revenue ?? 0);
    public string RevenueTrend => Data is null ? string.Empty : FormatChange(Data.RevenueChange);
    public StatusTone RevenueTrendTone => Data is null || Data.RevenueChange == 0 ? StatusTone.Neutral : Data.RevenueChange > 0 ? StatusTone.Success : StatusTone.Danger;
    public string RevenueCaption => Data is null ? string.Empty : $"{Data.InvoiceCount} hóa đơn · {Data.ComparisonLabel}";
    public string CollectedText => Money.Format(Data?.CollectedForPeriod ?? 0);
    public string CollectedCaption => Data is null ? string.Empty : $"{Money.Percent(Data.CollectionRate)} phải thu của kỳ đã thu";
    public double CollectedProgress => (double)((Data?.CollectionRate ?? 0) * 100);
    public string OutstandingText => Money.Format(Data?.Outstanding ?? 0);
    public string OutstandingCaption => Data is null ? string.Empty : Data.OverdueCount == 0 ? "Không có hóa đơn quá hạn" : $"{Data.OverdueCount} hóa đơn quá hạn · {Money.Compact(Data.OverdueAmount)}";
    public string OccupancyText => Money.Percent(Data?.OccupancyRate ?? 0);
    public string OccupancyCaption => Data is null ? string.Empty : $"{Data.OccupiedRooms}/{Data.RentableRooms} phòng khai thác · {Data.PropertyCount} cơ sở";
    public double OccupancyProgress => (double)((Data?.OccupancyRate ?? 0) * 100);
    public string CashInText => Money.Format(Data?.CashInflow ?? 0);
    public string ExpensesText => Money.Format(Data?.Expenses ?? 0);
    public string NetCashText => Money.FormatSigned(Data?.NetCashFlow ?? 0);
    public StatusTone NetCashTone => (Data?.NetCashFlow ?? 0) >= 0 ? StatusTone.Success : StatusTone.Danger;
    public string DepositsText => Money.Format(Data?.DepositsHeld ?? 0);
    public string OperatingResultText => Money.FormatSigned(Data?.OperatingResult ?? 0);
    public string ContractsText => $"{(Data?.ExpiringContracts ?? 0) + (Data?.ExpiredContracts ?? 0)}";
    public string ContractsCaption => Data is null ? string.Empty : $"{Data.ExpiringContracts} sắp hết hạn · {Data.ExpiredContracts} đã hết hạn";
    public string TicketsText => $"{Data?.OpenTickets ?? 0}";
    public string TicketsCaption => Data is null ? string.Empty : $"{Data.UrgentTickets} khẩn cấp · {Data.NewTickets} mới";
    public string RevenueTotalText => Data is null ? string.Empty : $"Tổng 12 tháng: {Money.Format(Data.RevenueTrend.Sum(p => p.Primary))}";
    public string CashFlowTotalText => Data is null ? string.Empty : $"6 tháng: vào {Money.Compact(Data.CashFlowTrend.Sum(p => p.Primary))} · ra {Money.Compact(Data.CashFlowTrend.Sum(p => p.Secondary))}";

    protected override async Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        Greeting = BuildGreeting();
        if (Properties.Count == 0) LoadProperties();
        await ReloadAsync();
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        var today = _clock.Today;
        var filter = new DashboardFilter(
            SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null,
            Mode,
            SelectedMonth,
            SelectedYear,
            DateOnly.FromDateTime(RangeFrom ?? today.AddDays(-29).ToDateTime(TimeOnly.MinValue)),
            DateOnly.FromDateTime(RangeTo ?? today.ToDateTime(TimeOnly.MinValue)));
        var data = await _dashboard.GetAsync(filter, ct);
        ct.ThrowIfCancellationRequested();
        Data = data;
        Subtitle = $"{data.PeriodLabel} · {(SelectedProperty?.Id is > 0 ? SelectedProperty.Name : "Tất cả cơ sở")}";
        BuildCharts();
        BuildRoomLegend();
        RaiseKpis();
        State = ViewState.Loaded;
    }

    private void LoadProperties()
    {
        _suppressReload = true;
        Properties.Clear();
        Properties.Add(new LookupItem(0, "Tất cả cơ sở", "Toàn bộ phạm vi được phân quyền"));
        foreach (var p in _lookup.GetProperties()) Properties.Add(p);
        SelectedProperty = Properties[0];
        _suppressReload = false;
    }

    private void ScheduleReload()
    {
        if (_suppressReload || !HasLoadedOnce) return;
        _ = _reloadDebouncer.RunAsync(_ => ReloadAsync());
    }

    private string BuildGreeting()
    {
        var hour = _clock.Now.Hour;
        var part = hour < 11 ? "Chào buổi sáng" : hour < 14 ? "Chào buổi trưa" : hour < 18 ? "Chào buổi chiều" : "Chào buổi tối";
        var name = _user.CurrentUser?.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? string.Empty;
        return $"{part}, {name}";
    }

    private static string FormatChange(decimal change) =>
        change == 0 ? "0%" : (change > 0 ? "▲ " : "▼ ") + Money.Percent(Math.Abs(change), Math.Abs(change) < 0.1m ? 1 : 0);

    private void RaiseKpis()
    {
        foreach (var name in new[]
                 {
                     nameof(RevenueText), nameof(RevenueTrend), nameof(RevenueTrendTone), nameof(RevenueCaption), nameof(CollectedText), nameof(CollectedCaption),
                     nameof(CollectedProgress), nameof(OutstandingText), nameof(OutstandingCaption), nameof(OccupancyText), nameof(OccupancyCaption),
                     nameof(OccupancyProgress), nameof(CashInText), nameof(ExpensesText), nameof(NetCashText), nameof(NetCashTone), nameof(DepositsText),
                     nameof(OperatingResultText), nameof(ContractsText), nameof(ContractsCaption), nameof(TicketsText), nameof(TicketsCaption),
                     nameof(RevenueTotalText), nameof(CashFlowTotalText)
                 })
            OnPropertyChanged(name);
    }

    private ChartPalette Palette => _theme.IsDark ? ChartPalette.Dark : ChartPalette.Light;

    private void BuildCharts()
    {
        if (Data is null) return;
        var p = Palette;
        TooltipBackground = new SolidColorPaint(p.TooltipBackground);
        TooltipText = new SolidColorPaint(p.TooltipText) { SKTypeface = ChartStyles.Typeface };

        RevenueSeries =
        [
            new ColumnSeries<double>
            {
                Name = "Doanh thu theo kỳ",
                Values = Data.RevenueTrend.Select(x => (double)x.Primary).ToArray(),
                Fill = new SolidColorPaint(p.Primary),
                Stroke = null,
                MaxBarWidth = 26,
                Rx = 6, Ry = 6,
                Padding = 4,
                YToolTipLabelFormatter = ChartStyles.MoneyTooltip
            },
            new LineSeries<double>
            {
                Name = "Đã thu của kỳ",
                Values = Data.RevenueTrend.Select(x => (double)x.Secondary).ToArray(),
                Stroke = new SolidColorPaint(p.Accent) { StrokeThickness = 3 },
                Fill = null,
                GeometrySize = 8,
                GeometryFill = new SolidColorPaint(p.Surface),
                GeometryStroke = new SolidColorPaint(p.Accent) { StrokeThickness = 2.5f },
                LineSmoothness = 0.35,
                YToolTipLabelFormatter = ChartStyles.MoneyTooltip
            }
        ];
        RevenueXAxes = ChartStyles.MonthAxis(p, Data.RevenueTrend.Select(x => x.Period.ShortLabel));
        RevenueYAxes = ChartStyles.MoneyAxis(p);

        CashFlowSeries =
        [
            new ColumnSeries<double>
            {
                Name = "Tiền vào (thực thu + thu khác)",
                Values = Data.CashFlowTrend.Select(x => (double)x.Primary).ToArray(),
                Fill = new SolidColorPaint(p.Success), Stroke = null, MaxBarWidth = 18, Rx = 5, Ry = 5, Padding = 2,
                YToolTipLabelFormatter = ChartStyles.MoneyTooltip
            },
            new ColumnSeries<double>
            {
                Name = "Tiền ra (chi phí)",
                Values = Data.CashFlowTrend.Select(x => (double)x.Secondary).ToArray(),
                Fill = new SolidColorPaint(p.Warning), Stroke = null, MaxBarWidth = 18, Rx = 5, Ry = 5, Padding = 2,
                YToolTipLabelFormatter = ChartStyles.MoneyTooltip
            },
            new LineSeries<double>
            {
                Name = "Chênh lệch",
                Values = Data.CashFlowTrend.Select(x => (double)x.Tertiary).ToArray(),
                Stroke = new SolidColorPaint(p.Secondary) { StrokeThickness = 2.5f }, Fill = null, GeometrySize = 7,
                GeometryFill = new SolidColorPaint(p.Surface), GeometryStroke = new SolidColorPaint(p.Secondary) { StrokeThickness = 2 },
                LineSmoothness = 0.3,
                YToolTipLabelFormatter = ChartStyles.MoneyTooltip
            }
        ];
        CashFlowXAxes = ChartStyles.MonthAxis(p, Data.CashFlowTrend.Select(x => x.Period.ShortLabel));
        // Trục tiền luôn bắt đầu từ 0 khi không có giá trị âm — tránh phóng đại chênh lệch giữa các cột.
        CashFlowYAxes = Data.CashFlowTrend.Any(x => x.Tertiary < 0) ? ChartStyles.SignedMoneyAxis(p) : ChartStyles.MoneyAxis(p);

        var slices = new (string Name, int Count, SKColor Color)[]
        {
            ("Đang thuê", Data.OccupiedRooms, p.Primary),
            ("Còn trống", Data.AvailableRooms, p.Success),
            ("Bảo trì", Data.MaintenanceRooms, p.Warning),
            ("Tạm ẩn", Data.HiddenRooms, p.Neutral)
        };
        RoomStatusSeries = slices.Where(s => s.Count > 0).Select(s => (ISeries)new PieSeries<int>
        {
            Name = s.Name,
            Values = [s.Count],
            Fill = new SolidColorPaint(s.Color),
            Stroke = new SolidColorPaint(p.Surface) { StrokeThickness = 3 },
            InnerRadius = 62,
            HoverPushout = 4,
            ToolTipLabelFormatter = point => $"{point.Coordinate.PrimaryValue:0} phòng"
        }).ToArray();
    }

    private void BuildRoomLegend()
    {
        RoomLegend.Clear();
        if (Data is null) return;
        var total = Math.Max(1, Data.RoomCount);
        RoomLegend.Add(new RoomStatusLegend("Đang thuê", Data.OccupiedRooms, _theme.IsDark ? "#3B82F6" : "#2563EB", (decimal)Data.OccupiedRooms / total, new NavigationTarget(EntityKind.Room, Filter: "occupied")));
        RoomLegend.Add(new RoomStatusLegend("Còn trống", Data.AvailableRooms, _theme.IsDark ? "#22C55E" : "#16A34A", (decimal)Data.AvailableRooms / total, new NavigationTarget(EntityKind.Room, Filter: "available")));
        RoomLegend.Add(new RoomStatusLegend("Bảo trì", Data.MaintenanceRooms, "#F59E0B", (decimal)Data.MaintenanceRooms / total, new NavigationTarget(EntityKind.Room, Filter: "maintenance")));
        RoomLegend.Add(new RoomStatusLegend("Tạm ẩn", Data.HiddenRooms, _theme.IsDark ? "#64748B" : "#94A3B8", (decimal)Data.HiddenRooms / total, new NavigationTarget(EntityKind.Room, Filter: "hidden")));
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        BuildCharts();
        BuildRoomLegend();
    }

    public void Receive(DataChangedMessage message)
    {
        if (!HasLoadedOnce || !ReferenceEquals(_navigation.Current, this)) return;
        if (message.Affects(EntityKind.Invoice, EntityKind.Payment, EntityKind.Room, EntityKind.Property, EntityKind.Ticket,
                EntityKind.Contract, EntityKind.CashEntry, EntityKind.Deposit, EntityKind.Occupancy))
            ScheduleReload();
    }

    // ───────────── Điều hướng ─────────────

    [RelayCommand] private Task OpenTargetAsync(NavigationTarget? target) => target is null ? Task.CompletedTask : _navigation.NavigateAsync(target);
    [RelayCommand] private Task OpenInvoiceAsync(OverdueInvoiceItem? item) => item is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.InvoiceDetail, item.InvoiceId);
    [RelayCommand] private Task OpenContractAsync(ExpiringContractItem? item) => item is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.ContractDetail, item.ContractId);
    [RelayCommand] private Task OpenTicketAsync(TicketItem? item) => item is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.TicketDetail, item.TicketId);
    [RelayCommand] private Task OpenPropertyAsync(PropertyPerformance? item) => item is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.PropertyDetail, item.PropertyId);
    [RelayCommand] private Task OpenActivityAsync(ActivityItem? item) => item?.Target is null ? Task.CompletedTask : _navigation.NavigateAsync(item.Target);
    /// <summary>Mở trang theo chuỗi "PageKey" hoặc "PageKey:bộ-lọc" (dùng từ XAML).</summary>
    [RelayCommand]
    private Task OpenPageAsync(string? spec)
    {
        if (string.IsNullOrWhiteSpace(spec)) return Task.CompletedTask;
        var parts = spec.Split(':', 2);
        return Enum.TryParse<PageKey>(parts[0], out var page)
            ? _navigation.NavigateAsync(page, parts.Length > 1 ? parts[1] : null)
            : Task.CompletedTask;
    }

    [RelayCommand]
    private void ResetFilters()
    {
        _suppressReload = true;
        var today = _clock.Today;
        SelectedProperty = Properties.FirstOrDefault();
        Mode = PeriodMode.Month;
        SelectedMonth = BillingMonth.FromDate(today);
        SelectedYear = today.Year;
        _suppressReload = false;
        _ = ReloadAsync();
    }

    public override void Dispose()
    {
        _theme.ThemeChanged -= OnThemeChanged;
        WeakReferenceMessenger.Default.UnregisterAll(this);
        _reloadDebouncer.Dispose();
        base.Dispose();
    }
}
