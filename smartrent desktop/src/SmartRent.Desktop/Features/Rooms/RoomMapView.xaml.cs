using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;

namespace SmartRent.Desktop.Features.Rooms;

public partial class RoomMapView : UserControl
{
    public RoomMapView() => InitializeComponent();
}

/// <summary>Làm mờ ô phòng không khớp lớp đang làm nổi bật trên sơ đồ.</summary>
public sealed class RoomHighlightConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Length < 2 || values[0] is not RoomListItem room || values[1] is not string highlight || highlight == "all") return 1d;
        var match = highlight switch
        {
            "reserved" => room.HasReservation,
            "attention" => room.HasOverdue || room.ContractExpiring || room.ContractMissing,
            _ => Enum.TryParse<RoomStatus>(highlight, out var status) && room.Status == status
        };
        return match ? 1d : 0.28d;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
