using CommunityToolkit.Mvvm.ComponentModel;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Desktop.Features.Stays;

/// <summary>Một dòng kiểm kê tài sản khi bàn giao.</summary>
public sealed partial class AssetCheckRow : ObservableObject
{
    public int AssetId { get; init; }
    public string Name { get; init; } = string.Empty;
    public AssetCondition OriginalCondition { get; init; }
    [ObservableProperty] public partial bool Present { get; set; } = true;
    [ObservableProperty] public partial AssetCondition Condition { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }

    public static AssetCheckRow From(AssetCheckItem item) =>
        new() { AssetId = item.AssetId, Name = item.AssetName, OriginalCondition = item.Condition, Condition = item.Condition, Present = item.Present, Note = item.Note };

    public AssetCheckItem ToItem() => new() { AssetId = AssetId, AssetName = Name, Present = Present, Condition = Condition, Note = Note };
}

public sealed partial class CoResidentRow : ObservableObject
{
    [ObservableProperty] public partial string FullName { get; set; } = string.Empty;
    [ObservableProperty] public partial string? Phone { get; set; }
    [ObservableProperty] public partial string? IdNumber { get; set; }
    [ObservableProperty] public partial string? Relationship { get; set; }
}

/// <summary>Số lượng cho phí tính theo số lượng (ví dụ số xe gửi).</summary>
public sealed partial class FeeQuantityRow(FeeDefinition fee) : ObservableObject
{
    public FeeDefinition Fee { get; } = fee;
    public string Key => Fee.Key;
    public string Name => Fee.Name;
    public string Unit => Fee.Unit;
    public decimal Amount => Fee.Amount;
    [ObservableProperty] public partial decimal? Quantity { get; set; }
}

/// <summary>Phí phát sinh khi trả/chuyển phòng (hư hỏng, vệ sinh...).</summary>
public sealed partial class ChargeRow : ObservableObject
{
    [ObservableProperty] public partial string Description { get; set; } = string.Empty;
    [ObservableProperty] public partial decimal? Amount { get; set; }

    public ChargeLine ToLine() => new() { Description = Description.Trim(), Amount = Amount ?? 0 };
}

/// <summary>Tham số mở wizard nhận phòng.</summary>
public sealed record CheckInArgs(int? RoomId = null, int? TenantId = null);

public static class DurationPresets
{
    public static IReadOnlyList<int> Months { get; } = [3, 6, 12, 24];
}
