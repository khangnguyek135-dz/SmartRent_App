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

namespace SmartRent.Desktop.Features.Reports;

public sealed record RangePreset(string Key, string Label);

/// <summary>
/// Báo cáo theo khoảng kỳ: doanh thu (theo kỳ hóa đơn) · đã thu · chi phí · kết quả vận hành · công nợ · lấp đầy · tỷ lệ đúng hạn,
/// theo tháng / cơ sở / phòng, chi theo danh mục. Định nghĩa chỉ số hiển thị ngay trên trang; xuất CSV (UTF-8) qua hộp thoại lưu tệp.
/// </summary>
public sealed partial class ReportsViewModel : PageViewModel, IRecipient<DataChangedMessage>
{
    private readonly IReportService _reports;
    private readonly ILookupService _lookup;
    private readonly INavigationService _navigation;
    private readonly IFileSaveService _files;
    private readonly IToastService _toast;
    private readonly IUserContext _user;
    private readonly IThemeService _theme;
    private readonly IClock _clock;
    private bool _suppress;
    private bool _active;

    public ReportsViewModel(IReportService reports, ILookupService lookup, INavigationService navigation, IFileSaveService files, IToastService toast, IUserContext user,
        IThemeService theme, IClock clock, ILogger<ReportsViewModel> logger)
    {
        _reports = reports;
        _lookup = lookup;
        _navigation = navigation;
        _files = files;
        _toast = toast;
        _user = user;
        _theme = theme;
        _clock = clock;
        Logger = logger;
        Title = "Báo cáo";
        var current = BillingMonth.FromDate(clock.Today);
        To = current;
        From = current.AddMonths(-5);
        _theme.ThemeChanged += OnThemeChanged;
        WeakReferenceMessenger.Default.Register(this);
    }

    public ObservableCollection<LookupItem> Properties { get; } = [];
    public IReadOnlyList<RangePreset> Presets { get; } = [new("3m", "3 tháng gần nhất"), new("6m", "6 tháng gần nhất"), new("12m", "12 tháng gần nhất"), new("year", "Năm nay")];
    public int MaxYear => _clock.Today.Year;
    public bool CanExport => _user.Can(Permission.ExportData);

    [ObservableProperty] public partial BillingMonth From { get; set; }
    [ObservableProperty] public partial BillingMonth To { get; set; }
    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial ReportData? Data { get; set; }
    [ObservableProperty] public partial int SelectedTab { get; set; }
    [ObservableProperty] public partial bool IsExporting { get; set; }
    [ObservableProperty] public partial ISeries[] FinanceSeries { get; set; } = [];
    [ObservableProperty] public partial Axis[] FinanceXAxes { get; set; } = [];
    [ObservableProperty] public partial Axis[] FinanceYAxes { get; set; } = [];
    [ObservableProperty] public partial ISeries[] RateSeries { get; set; } = [];
    [ObservableProperty] public partial Axis[] RateXAxes { get; set; } = [];
    [ObservableProperty] public partial Axis[] RateYAxes { get; set; } = [];
    [ObservableProperty] public partial SolidColorPaint? TooltipBackground { get; set; }
    [ObservableProperty] public partial SolidColorPaint? TooltipText { get; set; }

    public string RangeText => From == To ? From.Label : $"{From.Label} – {To.Label}";
    public decimal CollectionRate => Data is { Revenue: > 0 } d ? d.Collected / d.Revenue : 0;

    partial void OnFromChanged(BillingMonth value) { if (!_suppress && HasLoadedOnce) _ = ReloadAsync(); }
    partial void OnToChanged(BillingMonth value) { if (!_suppress && HasLoadedOnce) _ = ReloadAsync(); }
    partial void OnSelectedPropertyChanged(LookupItem? value) { if (!_suppress && HasLoadedOnce) _ = ReloadAsync(); }

    private int? PropertyId => SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null;

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        _active = true;
        if (Properties.Count == 0)
        {
            Properties.Add(new LookupItem(0, "Tất cả cơ sở"));
            foreach (var p in _lookup.GetProperties()) Properties.Add(p);
            _suppress = true;
            SelectedProperty = Properties[0];
            _suppress = false;
        }
        return ReloadAsync();
    }

    public override void OnNavigatedFrom()
    {
        _active = false;
        base.OnNavigatedFrom();
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        var (from, to) = From > To ? (To, From) : (From, To);
        var data = await _reports.GetAsync(from, to, PropertyId, ct);
        ct.ThrowIfCancellationRequested();
        Data = data;
        Subtitle = $"{RangeText} · {SelectedProperty?.Name ?? "Tất cả cơ sở"}";
        OnPropertyChanged(nameof(RangeText));
        OnPropertyChanged(nameof(CollectionRate));
        BuildCharts();
        State = data.Months.Count == 0 ? ViewState.Empty : ViewState.Loaded;
    }

    public void Receive(DataChangedMessage message)
    {
        if (_active && HasLoadedOnce && message.Affects(EntityKind.Invoice, EntityKind.Payment, EntityKind.CashEntry, EntityKind.Occupancy)) _ = ReloadAsync();
    }

    private void BuildCharts()
    {
        if (Data is null) return;
        var p = _theme.IsDark ? ChartPalette.Dark : ChartPalette.Light;
        TooltipBackground = new SolidColorPaint(p.TooltipBackground);
        TooltipText = new SolidColorPaint(p.TooltipText) { SKTypeface = ChartStyles.Typeface };
        var months = Data.Months;
        FinanceSeries =
        [
            new ColumnSeries<double>
            {
                Name = "Doanh thu (theo kỳ)", Values = months.Select(m => (double)m.Revenue).ToArray(), Fill = new SolidColorPaint(p.Primary), Stroke = null,
                MaxBarWidth = 22, Rx = 5, Ry = 5, Padding = 3, YToolTipLabelFormatter = ChartStyles.MoneyTooltip
            },
            new ColumnSeries<double>
            {
                Name = "Chi phí", Values = months.Select(m => (double)m.Expenses).ToArray(), Fill = new SolidColorPaint(p.Warning), Stroke = null,
                MaxBarWidth = 22, Rx = 5, Ry = 5, Padding = 3, YToolTipLabelFormatter = ChartStyles.MoneyTooltip
            },
            new LineSeries<double>
            {
                Name = "Đã thu của kỳ", Values = months.Select(m => (double)m.Collected).ToArray(), Stroke = new SolidColorPaint(p.Success) { StrokeThickness = 3 }, Fill = null,
                GeometrySize = 8, GeometryFill = new SolidColorPaint(p.Surface), GeometryStroke = new SolidColorPaint(p.Success) { StrokeThickness = 2.5f }, LineSmoothness = 0.3,
                YToolTipLabelFormatter = ChartStyles.MoneyTooltip
            }
        ];
        FinanceXAxes = ChartStyles.MonthAxis(p, months.Select(m => m.Period.ShortLabel));
        FinanceYAxes = ChartStyles.MoneyAxis(p);

        RateSeries =
        [
            new LineSeries<double>
            {
                Name = "Lấp đầy", Values = months.Select(m => (double)(m.OccupancyRate * 100)).ToArray(), Stroke = new SolidColorPaint(p.Primary) { StrokeThickness = 3 },
                Fill = new SolidColorPaint(p.Primary.WithAlpha(28)), GeometrySize = 7, GeometryFill = new SolidColorPaint(p.Surface),
                GeometryStroke = new SolidColorPaint(p.Primary) { StrokeThickness = 2 }, LineSmoothness = 0.3,
                YToolTipLabelFormatter = point => $"{point.Coordinate.PrimaryValue:0.#}%"
            },
            new LineSeries<double>
            {
                Name = "Thanh toán đúng hạn", Values = months.Select(m => (double)(m.OnTimeRate * 100)).ToArray(), Stroke = new SolidColorPaint(p.Secondary) { StrokeThickness = 2.5f },
                Fill = null, GeometrySize = 7, GeometryFill = new SolidColorPaint(p.Surface), GeometryStroke = new SolidColorPaint(p.Secondary) { StrokeThickness = 2 },
                LineSmoothness = 0.3, YToolTipLabelFormatter = point => $"{point.Coordinate.PrimaryValue:0.#}%"
            }
        ];
        RateXAxes = ChartStyles.MonthAxis(p, months.Select(m => m.Period.ShortLabel));
        RateYAxes =
        [
            new Axis
            {
                MinLimit = 0, MaxLimit = 100, Labeler = v => $"{v:0}%", LabelsPaint = ChartStyles.TextPaint(p), TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(p.Grid) { StrokeThickness = 1 }
            }
        ];
    }

    private void OnThemeChanged(object? sender, EventArgs e) => BuildCharts();

    [RelayCommand]
    private void ApplyPreset(RangePreset? preset)
    {
        if (preset is null) return;
        var current = BillingMonth.FromDate(_clock.Today);
        _suppress = true;
        To = current;
        From = preset.Key switch
        {
            "3m" => current.AddMonths(-2),
            "12m" => current.AddMonths(-11),
            "year" => new BillingMonth(current.Year, 1),
            _ => current.AddMonths(-5)
        };
        _suppress = false;
        _ = ReloadAsync();
    }

    [RelayCommand] private Task OpenPropertyAsync(ReportPropertyRow? row) => row is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.PropertyDetail, row.PropertyId);
    [RelayCommand] private Task OpenRoomAsync(ReportRoomRow? row) => row is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.RoomDetail, row.RoomId);
    [RelayCommand] private Task OpenMonthAsync(ReportMonthRow? row) => row is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.Invoices, row.Period);

    [RelayCommand]
    private async Task ExportAsync(string? table)
    {
        if (string.IsNullOrEmpty(table) || IsExporting) return;
        IsExporting = true;
        try
        {
            var (from, to) = From > To ? (To, From) : (From, To);
            var result = await _reports.ExportCsvAsync(table, from, to, PropertyId);
            if (!result.Success)
            {
                _toast.Error("Không xuất được", result.Message ?? result.ErrorSummary);
                return;
            }
            var name = $"smartrent-{table}-{from.Year}{from.Month:00}-{to.Year}{to.Month:00}.csv";
            var path = await _files.SaveCsvAsync(name, result.Value!);
            if (path is not null) _toast.Success("Đã xuất CSV", path);
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Xuất CSV thất bại");
            _toast.Error("Không ghi được tệp", ex.Message);
        }
        finally
        {
            IsExporting = false;
        }
    }

    public override void Dispose()
    {
        _theme.ThemeChanged -= OnThemeChanged;
        WeakReferenceMessenger.Default.UnregisterAll(this);
        base.Dispose();
    }
}
