using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using SmartRent.Core.Interfaces;

namespace SmartRent.Desktop.Features.Tenants;

public partial class TenantsView : UserControl
{
    public TenantsView() => InitializeComponent();
}

/// <summary>
/// Màu ngày “đã thanh toán đến” của một dòng khách: đỏ chỉ khi khách có hóa đơn QUÁ HẠN. Ngày đã qua nhưng kỳ mới chưa lập hóa đơn
/// không phải nợ quá hạn (website báo “quá hạn” chỉ dựa vào ngày — không sao chép lỗi này).
/// </summary>
public sealed class PaidThroughBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var key = value switch
        {
            TenantListItem { PaidThrough: null } => "Brush.TextMuted",
            TenantListItem { OverdueInvoices: > 0 } => "Brush.Tone.Danger.Text",
            _ => "Brush.TextPrimary"
        };
        return Application.Current.TryFindResource(key) as Brush ?? Brushes.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}
