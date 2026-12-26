using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

/// <summary>Ảnh minh họa của bản demo. Ảnh thật nằm ở <see cref="RoomPhoto"/>.</summary>
public sealed class RoomImage
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    /// <summary>Đường dẫn file cục bộ hoặc "demo:{n}" cho ảnh minh họa sinh tự động.</summary>
    public string Source { get; set; } = string.Empty;
    public bool IsCover { get; set; }
    public string? Caption { get; set; }
}

/// <summary>Lịch sử thay đổi giá niêm yết của phòng (không ảnh hưởng hợp đồng/hóa đơn đã có).</summary>
public sealed class RoomPriceChange
{
    public DateOnly EffectiveFrom { get; set; }
    public decimal OldRent { get; set; }
    public decimal NewRent { get; set; }
    public decimal OldDeposit { get; set; }
    public decimal NewDeposit { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
    public string ChangedBy { get; set; } = string.Empty;
}
