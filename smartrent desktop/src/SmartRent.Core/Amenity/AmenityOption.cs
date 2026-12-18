using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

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
