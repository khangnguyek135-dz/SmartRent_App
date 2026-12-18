using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

/// <summary>Phòng thuộc đúng một cơ sở. Người đang ở được suy ra từ <see cref="Occupancy"/> đang hiệu lực.</summary>
public sealed class Room : Entity
{
    public int PropertyId { get; set; }
    public int? FloorId { get; set; }
    /// <summary>Mã phòng, viết hoa, duy nhất trong cơ sở.</summary>
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public RoomType Type { get; set; } = RoomType.Boarding;
    public decimal Area { get; set; }
    public int Capacity { get; set; } = 2;
    public string? Position { get; set; }

    public decimal MonthlyRent { get; set; }
    public decimal Deposit { get; set; }
    /// <summary>True: dùng bảng giá cơ sở đang hiệu lực; False: dùng <see cref="CustomTariff"/>.</summary>
    public bool InheritTariff { get; set; } = true;
    public TariffSet? CustomTariff { get; set; }

    public List<string> Amenities { get; set; } = [];
    public List<CustomAmenity> CustomAmenities { get; set; } = [];
    public List<string> InfoNotes { get; set; } = [];
    public string? Description { get; set; }
    public string? Note { get; set; }
    public List<RoomImage> Images { get; set; } = [];

    public RoomStatus Status { get; set; } = RoomStatus.Available;
    /// <summary>Lý do bảo trì/tạm ẩn (nếu có).</summary>
    public string? StatusNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<RoomPriceChange> PriceHistory { get; set; } = [];

    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? $"Phòng {Code}" : Name;
}
