using LiveChartsCore;
using LiveChartsCore.Kernel;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.Painting.Effects;
using SkiaSharp;
using SmartRent.Core.Common;

namespace SmartRent.Desktop.Components.Charts;

/// <summary>
/// Bảng màu và trục chuẩn cho LiveCharts2, đồng bộ với token Light/Dark.
/// Dữ liệu tiền vẫn tính bằng decimal ở Core; chỉ chuyển sang double để vẽ.
/// </summary>
public sealed class ChartPalette
{
    public required SKColor Primary { get; init; }
    public required SKColor Secondary { get; init; }
    public required SKColor Accent { get; init; }
    public required SKColor Success { get; init; }
    public required SKColor Warning { get; init; }
    public required SKColor Danger { get; init; }
    public required SKColor Neutral { get; init; }
    public required SKColor Text { get; init; }
    public required SKColor Grid { get; init; }
    public required SKColor Surface { get; init; }
    public required SKColor TooltipBackground { get; init; }
    public required SKColor TooltipText { get; init; }

    public static ChartPalette Light { get; } = new()
    {
        Primary = SKColor.Parse("#2563EB"), Secondary = SKColor.Parse("#7C3AED"), Accent = SKColor.Parse("#06B6D4"),
        Success = SKColor.Parse("#16A34A"), Warning = SKColor.Parse("#F59E0B"), Danger = SKColor.Parse("#DC2626"),
        Neutral = SKColor.Parse("#94A3B8"), Text = SKColor.Parse("#64748B"), Grid = SKColor.Parse("#E9EEF5"),
        Surface = SKColor.Parse("#FFFFFF"), TooltipBackground = SKColor.Parse("#0F172A"), TooltipText = SKColor.Parse("#F8FAFC")
    };

    public static ChartPalette Dark { get; } = new()
    {
        Primary = SKColor.Parse("#3B82F6"), Secondary = SKColor.Parse("#8B5CF6"), Accent = SKColor.Parse("#22D3EE"),
        Success = SKColor.Parse("#22C55E"), Warning = SKColor.Parse("#F59E0B"), Danger = SKColor.Parse("#EF4444"),
        Neutral = SKColor.Parse("#64748B"), Text = SKColor.Parse("#9AA8BD"), Grid = SKColor.Parse("#1E2A40"),
        Surface = SKColor.Parse("#121B2D"), TooltipBackground = SKColor.Parse("#E8EDF5"), TooltipText = SKColor.Parse("#0B1120")
    };
}

public static class ChartStyles
{
    public static readonly SKTypeface Typeface = SKTypeface.FromFamilyName("Segoe UI");

    public static void ConfigureGlobal() =>
        LiveCharts.Configure(config => config.HasTextSettings(new TextSettings { DefaultTypeface = Typeface }));

    public static SolidColorPaint Paint(SKColor color) => new(color);

    public static SolidColorPaint TextPaint(ChartPalette p) => new(p.Text) { SKTypeface = Typeface };

    public static Axis[] MonthAxis(ChartPalette p, IEnumerable<string> labels) =>
    [
        new Axis
        {
            Labels = labels.ToArray(),
            LabelsPaint = TextPaint(p),
            TextSize = 11,
            SeparatorsPaint = null,
            TicksPaint = null,
            Padding = new LiveChartsCore.Drawing.Padding(0, 8, 0, 0)
        }
    ];

    public static Axis[] MoneyAxis(ChartPalette p) =>
    [
        new Axis
        {
            Labeler = value => Money.Compact((decimal)value),
            LabelsPaint = TextPaint(p),
            TextSize = 11,
            MinLimit = 0,
            SeparatorsPaint = new SolidColorPaint(p.Grid) { StrokeThickness = 1, PathEffect = new DashEffect([4, 4]) },
            Padding = new LiveChartsCore.Drawing.Padding(0, 0, 8, 0)
        }
    ];

    public static Axis[] SignedMoneyAxis(ChartPalette p) =>
    [
        new Axis
        {
            Labeler = value => Money.Compact((decimal)value),
            LabelsPaint = TextPaint(p),
            TextSize = 11,
            SeparatorsPaint = new SolidColorPaint(p.Grid) { StrokeThickness = 1, PathEffect = new DashEffect([4, 4]) },
            Padding = new LiveChartsCore.Drawing.Padding(0, 0, 8, 0)
        }
    ];

    public static string MoneyTooltip(ChartPoint point) => Money.Format((decimal)point.Coordinate.PrimaryValue);
}
