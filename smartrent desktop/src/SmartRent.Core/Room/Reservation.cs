using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

/// <summary>Giữ chỗ/đặt trước — lớp thông tin riêng, KHÔNG thay đổi trạng thái sử dụng của phòng.</summary>
public sealed class Reservation : Entity
{
    public int RoomId { get; set; }
    public string ContactName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public DateOnly ExpectedMoveIn { get; set; }
    public DateOnly HoldUntil { get; set; }
    /// <summary>Tiền giữ chỗ — không phải doanh thu, không phải tiền cọc hợp đồng.</summary>
    public decimal HoldAmount { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Active;
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
    public int? TenantId { get; set; }
}
