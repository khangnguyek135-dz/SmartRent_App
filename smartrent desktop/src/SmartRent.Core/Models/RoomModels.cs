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

public sealed class CustomAmenity
{
    public string Name { get; set; } = string.Empty;
    public AmenityGroup Group { get; set; } = AmenityGroup.Other;
}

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

public sealed record AmenityOption(string Code, string Name, AmenityGroup Group, string Icon);

public static class AmenityCatalog
{
    public static readonly IReadOnlyList<AmenityOption> All =
    [
        new("ac", "Máy lạnh", AmenityGroup.Furniture, "WeatherHaze"),
        new("bed", "Giường", AmenityGroup.Furniture, "Bed"),
        new("wardrobe", "Tủ quần áo", AmenityGroup.Furniture, "Box"),
        new("fridge", "Tủ lạnh", AmenityGroup.Furniture, "FoodApple"),
        new("heater", "Máy nước nóng", AmenityGroup.Furniture, "Fire"),
        new("washer", "Máy giặt", AmenityGroup.Furniture, "Washer"),
        new("desk", "Bàn làm việc", AmenityGroup.Furniture, "TableSimple"),
        new("kitchen", "Bếp riêng", AmenityGroup.Furniture, "Food"),
        new("wifi", "Wi-Fi", AmenityGroup.Utility, "Rss"),
        new("elevator", "Thang máy", AmenityGroup.Utility, "ArrowsBidirectional"),
        new("balcony", "Ban công", AmenityGroup.Utility, "WindowWrench"),
        new("window", "Cửa sổ thoáng", AmenityGroup.Utility, "Window"),
        new("parking", "Chỗ để xe", AmenityGroup.Utility, "VehicleBicycle"),
        new("security", "Bảo vệ / camera", AmenityGroup.Utility, "ShieldCheckmark"),
        new("private-wc", "WC riêng", AmenityGroup.Utility, "Drop"),
        new("pet", "Cho nuôi thú cưng", AmenityGroup.Rule, "AnimalCat"),
        new("cooking", "Cho nấu ăn", AmenityGroup.Rule, "FoodPizza"),
        new("free-hours", "Giờ giấc tự do", AmenityGroup.Rule, "Clock"),
        new("no-smoking", "Không hút thuốc", AmenityGroup.Rule, "Prohibited"),
    ];

    public static string NameOf(string code) => All.FirstOrDefault(a => a.Code == code)?.Name ?? code;
}
