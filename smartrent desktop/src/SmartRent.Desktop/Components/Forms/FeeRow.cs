using CommunityToolkit.Mvvm.ComponentModel;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Desktop.Components.Forms;

public sealed record EnumOption<T>(T Value, string Label) where T : struct, Enum
{
    public override string ToString() => Label;
}

public static class EnumOptions
{
    public static IReadOnlyList<EnumOption<FeeCycle>> FeeCycles { get; } = Enum.GetValues<FeeCycle>().Select(v => new EnumOption<FeeCycle>(v, Labels.Of(v))).ToList();
    public static IReadOnlyList<EnumOption<FeeBasis>> FeeBases { get; } = Enum.GetValues<FeeBasis>().Select(v => new EnumOption<FeeBasis>(v, Labels.Of(v))).ToList();
    public static IReadOnlyList<EnumOption<RoomType>> RoomTypes { get; } = Enum.GetValues<RoomType>().Select(v => new EnumOption<RoomType>(v, Labels.Of(v))).ToList();
    public static IReadOnlyList<EnumOption<IdDocumentType>> IdTypes { get; } = Enum.GetValues<IdDocumentType>().Select(v => new EnumOption<IdDocumentType>(v, Labels.Of(v))).ToList();
    public static IReadOnlyList<EnumOption<Gender>> Genders { get; } = Enum.GetValues<Gender>().Select(v => new EnumOption<Gender>(v, Labels.Of(v))).ToList();
    public static IReadOnlyList<EnumOption<AmenityGroup>> AmenityGroups { get; } = Enum.GetValues<AmenityGroup>().Select(v => new EnumOption<AmenityGroup>(v, Labels.Of(v))).ToList();

    public static IReadOnlyList<EnumOption<TicketCategory>> TicketCategories { get; } = Enum.GetValues<TicketCategory>().Select(v => new EnumOption<TicketCategory>(v, Labels.Of(v))).ToList();
    public static IReadOnlyList<EnumOption<TicketPriority>> TicketPriorities { get; } = Enum.GetValues<TicketPriority>().Select(v => new EnumOption<TicketPriority>(v, StatusMapper.Map(v).Label)).ToList();
    public static IReadOnlyList<EnumOption<AssetCategory>> AssetCategories { get; } = Enum.GetValues<AssetCategory>().Select(v => new EnumOption<AssetCategory>(v, Labels.Of(v))).ToList();
    public static IReadOnlyList<EnumOption<UserRole>> InvitableRoles { get; } =
        [.. new[] { UserRole.Admin, UserRole.Manager, UserRole.Accountant, UserRole.Staff }.Select(v => new EnumOption<UserRole>(v, StatusMapper.Map(v).Label))];

    public static IReadOnlyList<EnumOption<AssetCondition>> AssetConditions { get; } =
        Enum.GetValues<AssetCondition>().Where(c => c != AssetCondition.Disposed).Select(v => new EnumOption<AssetCondition>(v, StatusMapper.Map(v).Label)).ToList();

    /// <summary>Phương thức nhận/hoàn tiền thật (không gồm “cấn trừ cọc” và cổng thanh toán mô phỏng).</summary>
    public static IReadOnlyList<EnumOption<PaymentMethod>> CashMethods { get; } =
        [new(PaymentMethod.Cash, Labels.Of(PaymentMethod.Cash)), new(PaymentMethod.BankTransfer, Labels.Of(PaymentMethod.BankTransfer)), new(PaymentMethod.Other, Labels.Of(PaymentMethod.Other))];

    public static IReadOnlyList<EnumOption<RoomStatus>> RoomStatusesAfterCheckOut { get; } =
        [new(RoomStatus.Available, "Còn trống — sẵn sàng cho thuê"), new(RoomStatus.Maintenance, "Bảo trì — cần sửa chữa/dọn dẹp")];

    public static IReadOnlyList<EnumOption<RoomStatus>> EditableRoomStatuses { get; } =
        [new(RoomStatus.Available, "Còn trống"), new(RoomStatus.Maintenance, "Bảo trì"), new(RoomStatus.Hidden, "Tạm ẩn")];
}

/// <summary>Một dòng “phí khác” trong form bảng giá / giá riêng phòng.</summary>
public sealed partial class FeeRow : ObservableObject
{
    public string Key { get; init; } = Guid.NewGuid().ToString("N")[..10];
    [ObservableProperty] public partial string Name { get; set; } = string.Empty;
    [ObservableProperty] public partial decimal? Amount { get; set; }
    [ObservableProperty] public partial FeeCycle Cycle { get; set; } = FeeCycle.Monthly;
    [ObservableProperty] public partial FeeBasis Basis { get; set; } = FeeBasis.Fixed;
    [ObservableProperty] public partial string Unit { get; set; } = "tháng";

    public static FeeRow From(FeeDefinition fee) => new()
    {
        Key = fee.Key, Name = fee.Name, Amount = fee.Amount, Cycle = fee.Cycle, Basis = fee.Basis, Unit = fee.Unit
    };

    public FeeDefinition ToDefinition() => new()
    {
        Key = Key, Name = Name.Trim(), Amount = Amount ?? 0, Cycle = Cycle, Basis = Basis,
        Unit = Basis switch { FeeBasis.PerPerson => "người", FeeBasis.PerQuantity => string.IsNullOrWhiteSpace(Unit) || Unit == "tháng" ? "đơn vị" : Unit, _ => Cycle == FeeCycle.OneTime ? "lần" : "tháng" }
    };
}
