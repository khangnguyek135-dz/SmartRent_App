using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Models
{
    public sealed record ContractPerson(string Name, DateOnly? Born, string IdLabel, string? IdNumber, DateOnly? IdIssuedOn, string? IdIssuedPlace,
        string? Address, string? Phone, string? Email);

    public sealed record ContractFee(string Name, decimal Amount, string Unit);

    public sealed record ContractAsset(string Name, string Condition, string? Note);

    /// <summary>Toàn bộ dữ liệu in trên hợp đồng thuê phòng. Trường trống được in thành dòng kẻ để điền tay.</summary>
    public sealed class ContractDocument
    {
        public required string Code { get; init; }
        public ContractStatus Status { get; init; }
        public DateOnly? SignedOn { get; init; }
        public required ContractPerson Landlord { get; init; }
        public string? LandlordUnit { get; init; }
        public string? LandlordTaxCode { get; init; }
        public string? LandlordBank { get; init; }
        public required ContractPerson Tenant { get; init; }
        public required IReadOnlyList<CoResident> CoResidents { get; init; }
        public required string PropertyName { get; init; }
        public required string Address { get; init; }
        public required string RoomCode { get; init; }
        public required string RoomType { get; init; }
        public string? FloorName { get; init; }
        public decimal Area { get; init; }
        public int Capacity { get; init; }
        public required IReadOnlyList<string> Amenities { get; init; }
        /// <summary>Điều khoản lúc ký; các lần gia hạn và phụ lục nằm ở <see cref="Annexes"/>.</summary>
        public required ContractVersion Terms { get; init; }
        public required IReadOnlyList<ContractVersion> Annexes { get; init; }
        public decimal ElectricityPrice { get; init; }
        public decimal WaterPrice { get; init; }
        public required IReadOnlyList<ContractFee> Fees { get; init; }
        public required string OtherTerms { get; init; }
        public required IReadOnlyList<ContractAsset> Assets { get; init; }
        public decimal? ElectricityReading { get; init; }
        public decimal? WaterReading { get; init; }
        /// <summary>Thông tin pháp luật yêu cầu nhưng hồ sơ chưa có.</summary>
        public required IReadOnlyList<string> Missing { get; init; }
    }
}

namespace SmartRent.Core.Services
{
    public sealed partial class ContractService
    {
        public async Task<ContractDocument?> GetDocumentAsync(int id, CancellationToken ct = default)
        {
            await SimulateLatencyAsync(ct);
            return Data.Write(() =>
            {
                var rm = Mapper();
                return rm.Contracts.TryGetValue(id, out var contract) && InScope(contract.PropertyId) ? Document(rm, contract) : null;
            });
        }

        public async Task<ContractDocument?> PreviewDocumentAsync(ContractDraftInput input, int? contractId, CancellationToken ct = default)
        {
            await SimulateLatencyAsync(ct);
            return Data.Write(() =>
            {
                var rm = Mapper();
                if (!rm.Tenants.TryGetValue(input.TenantId, out _) || !rm.Rooms.TryGetValue(input.RoomId, out var room) || !InScope(room.PropertyId)) return null;
                return Document(rm, new Contract
                {
                    Code = contractId is { } id && rm.Contracts.TryGetValue(id, out var saved) ? saved.Code : "", TenantId = input.TenantId, RoomId = room.Id,
                    PropertyId = room.PropertyId, Terms = string.IsNullOrWhiteSpace(input.TermsText) ? DefaultTerms : input.TermsText.Trim(),
                    Versions = [ToVersion(1, ContractVersionKind.Original, input.Terms)]
                });
            });
        }

        private ContractDocument Document(DtoMapper rm, Contract c)
        {
            var tenant = rm.Tenants[c.TenantId];
            var room = rm.Rooms[c.RoomId];
            var property = rm.Properties[c.PropertyId];
            var owner = Data.Settings.Organization;
            var terms = c.Original;
            var stay = c.OccupancyId is { } id ? rm.Occupancies.GetById(id)
                : rm.Occupancies.Find(o => o.Status == OccupancyStatus.Active && o.TenantId == c.TenantId && o.RoomId == c.RoomId).FirstOrDefault();
            var prices = TariffResolver.Resolve(room, TariffResolver.EffectiveTariff(Data.Tariffs.Find(t => t.PropertyId == room.PropertyId), terms.StartDate), terms, c.Code);
            var handover = stay?.CheckInHandover;

            // Người lập hợp đồng cần giấy tờ đầy đủ để in; vai trò chỉ xem thì theo quyền xem thông tin nhạy cảm.
            var full = User.Can(Permission.ManageContracts) || User.Can(Permission.ViewSensitiveTenantData);
            if (full) Audit("Xem thông tin nhạy cảm", EntityKind.Tenant, tenant.Id, tenant.FullName, $"Mở bản in hợp đồng {c.Code}".TrimEnd());
            var person = new ContractPerson(tenant.FullName, full ? tenant.DateOfBirth : null, tenant.IdType == IdDocumentType.None ? "CCCD" : Labels.Of(tenant.IdType),
                full || string.IsNullOrEmpty(tenant.IdNumber) ? tenant.IdNumber : TextSearch.Mask(tenant.IdNumber), full ? tenant.IdIssuedOn : null,
                full ? tenant.IdIssuedPlace : null, full ? tenant.PermanentAddress : null, tenant.Phone, tenant.Email);
            var landlord = new ContractPerson(First(owner.OwnerName, owner.LegalName) ?? "", owner.OwnerBirthDate, "CCCD", First(owner.OwnerIdNumber), owner.OwnerIdIssuedOn,
                First(owner.OwnerIdIssuedPlace), First(owner.Address), First(owner.Phone, property.HotlinePhone), First(owner.Email));

            var fees = new List<ContractFee>();
            void Fee(string name, decimal amount, string unit = "tháng") { if (amount > 0) fees.Add(new(name, amount, unit)); }
            Fee("Phí dịch vụ", prices.ServiceFee);
            Fee("Phí internet", prices.InternetFee);
            Fee("Phí rác", prices.GarbageFee);
            Fee("Phí quản lý", prices.ManagementFee);
            foreach (var fee in prices.ExtraFees)
                Fee(fee.Name, fee.Amount, (fee.Basis switch { FeeBasis.PerPerson => "người", FeeBasis.PerQuantity => string.IsNullOrWhiteSpace(fee.Unit) || fee.Unit == "tháng" ? "đơn vị" : fee.Unit, _ => "" },
                    fee.Cycle == FeeCycle.OneTime) switch { ("", true) => "lần", ("", false) => "tháng", (var unit, true) => $"{unit}, thu một lần", (var unit, false) => $"{unit}/tháng" });

            var assets = handover is { Assets.Count: > 0 }
                ? handover.Assets.Where(a => a.Present).Select(a => new ContractAsset(a.AssetName, StatusMapper.Map(a.Condition).Label, a.Note)).ToList()
                : Data.Assets.Find(a => a.RoomId == room.Id && a.Condition != AssetCondition.Disposed).OrderBy(a => a.Name)
                    .Select(a => new ContractAsset(a.Name, StatusMapper.Map(a.Condition).Label, First(a.Brand))).ToList();
            return new ContractDocument
            {
                Code = c.Code, Status = c.Status, SignedOn = c.SignedOn, Landlord = landlord, Tenant = person,
                LandlordUnit = string.IsNullOrWhiteSpace(owner.OwnerName) || owner.LegalName.Trim() == owner.OwnerName.Trim() ? null : First(owner.LegalName),
                LandlordTaxCode = First(owner.TaxCode),
                LandlordBank = string.IsNullOrWhiteSpace(owner.BankAccount) ? null
                    : string.Join(", ", new[] { $"số tài khoản {owner.BankAccount.Trim()}", First(owner.BankName) is { } bank ? $"tại {bank}" : null, First(owner.BankAccountName) is { } holder ? $"chủ tài khoản {holder}" : null }.OfType<string>()),
                CoResidents = stay?.CoResidents.Where(p => p.ToDate is null || p.ToDate >= Today).Select(p => full ? p
                    : new CoResident { FullName = p.FullName, Relationship = p.Relationship, FromDate = p.FromDate, Phone = p.Phone, IdNumber = TextSearch.Mask(p.IdNumber) }).ToList() ?? [],
                PropertyName = property.Name, Address = property.FullAddress, RoomCode = room.Code, RoomType = Labels.Of(room.Type),
                FloorName = room.FloorId is { } floor && rm.Floors.TryGetValue(floor, out var f) ? f.Name : null, Area = room.Area, Capacity = room.Capacity,
                // Quy định như "Cho nấu ăn" không phải đồ trang bị nên không đưa vào danh sách này.
                Amenities = [.. room.Amenities.Where(a => AmenityCatalog.All.FirstOrDefault(o => o.Code == a)?.Group != AmenityGroup.Rule).Select(AmenityCatalog.NameOf),
                    .. room.CustomAmenities.Where(a => a.Group != AmenityGroup.Rule).Select(a => a.Name)],
                Terms = terms, Annexes = c.Versions.Where(v => v.VersionNo > terms.VersionNo).OrderBy(v => v.VersionNo).ToList(),
                ElectricityPrice = prices.ElectricityPrice, WaterPrice = prices.WaterPrice, Fees = fees, OtherTerms = c.Terms.Replace(DemoNote, ""), Assets = assets,
                ElectricityReading = handover?.ElectricityReading ?? rm.LastMeterValue(room.Id, MeterKind.Electricity),
                WaterReading = handover?.WaterReading ?? rm.LastMeterValue(room.Id, MeterKind.Water),
                Missing = Missing()
            };

            List<string> Missing()
            {
                var list = new List<string>();
                void Need(bool ok, string what) { if (!ok) list.Add(what); }
                Need(landlord.Name.Length > 0, "họ tên chủ trọ");
                Need(landlord.IdNumber is not null, "số CCCD chủ trọ");
                Need(landlord.Address is not null, "địa chỉ chủ trọ");
                Need(landlord.Phone is not null, "điện thoại chủ trọ");
                if (!full) return list;
                Need(person.Born is not null, "ngày sinh khách thuê");
                Need(!string.IsNullOrWhiteSpace(person.IdNumber), "số giấy tờ khách thuê");
                Need(person.IdIssuedOn is not null && !string.IsNullOrWhiteSpace(person.IdIssuedPlace), "ngày và nơi cấp giấy tờ của khách");
                Need(!string.IsNullOrWhiteSpace(person.Address), "địa chỉ thường trú của khách");
                return list;
            }
        }

        // Câu này có sẵn trong hợp đồng của dữ liệu mẫu, không được in vào bản để ký.
        private const string DemoNote = "(Điều khoản mẫu cho bản demo — không có giá trị pháp lý.)";

        private static string? First(params string?[] values) => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();
    }
}
