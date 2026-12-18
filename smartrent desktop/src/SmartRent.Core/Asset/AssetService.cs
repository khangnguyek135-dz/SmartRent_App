using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Tài sản theo cơ sở/phòng: lịch sử (mua, bàn giao, kiểm kê, bảo trì, đổi tình trạng, di chuyển, thanh lý), lịch bảo trì định kỳ,
/// bảo hành. Thanh lý giữ hồ sơ — không xóa. Chi phí bảo trì có thể ghi thành khoản chi trong Thu chi.
/// </summary>
public sealed class AssetService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), IAssetService
{
    private const int MaintenanceWindowDays = 30;
    private const int WarrantyWindowDays = 60;

    private bool IsMaintenanceDue(Asset a) => a.Condition != AssetCondition.Disposed && a.NextMaintenanceDate is { } d && d <= Today.AddDays(MaintenanceWindowDays);

    private bool IsWarrantyExpiring(Asset a) =>
        a.Condition != AssetCondition.Disposed && a.WarrantyUntil is { } w && w >= Today && w <= Today.AddDays(WarrantyWindowDays);

    private bool Matches(Asset a, string filter) => filter switch
    {
        "in-room" => a.RoomId is not null && a.Condition != AssetCondition.Disposed,
        "common" => a.RoomId is null && a.Condition != AssetCondition.Disposed,
        "attention" => a.Condition is AssetCondition.NeedsRepair or AssetCondition.Broken,
        "maintenance-due" => IsMaintenanceDue(a),
        "warranty" => IsWarrantyExpiring(a),
        "disposed" => a.Condition == AssetCondition.Disposed,
        _ => a.Condition != AssetCondition.Disposed
    };

    private IReadOnlyList<Asset> Scoped(int? propertyId)
    {
        var scope = ScopedPropertyIds(propertyId);
        return Data.Assets.Find(a => scope.Contains(a.PropertyId));
    }

    public async Task<PagedResult<AssetRow>> GetListAsync(AssetQuery q, CancellationToken ct = default)
    {
        if (Data is IPageRepository pages)
            return await pages.PageAsync(q, User.ScopedPropertyIds?.ToArray(), Today, ct);
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Mapper();
            var rows = Scoped(q.PropertyId)
                .Where(a => Matches(a, q.Filter))
                .Where(a => q.RoomId is null || a.RoomId == q.RoomId)
                .Where(a => q.Category is null || a.Category == q.Category)
                .Select(rm.ToRow)
                .Where(r => TextSearch.Matches(q.Search, r.Code, r.Name, r.Brand, r.RoomCode, r.PropertyName));
            IEnumerable<AssetRow> sorted = (q.SortBy, q.Descending) switch
            {
                ("Code", false) => rows.OrderBy(r => r.Code),
                ("Code", true) => rows.OrderByDescending(r => r.Code),
                ("Name", false) => rows.OrderBy(r => r.Name),
                ("Name", true) => rows.OrderByDescending(r => r.Name),
                ("Value", false) => rows.OrderBy(r => r.Value),
                ("Value", true) => rows.OrderByDescending(r => r.Value),
                ("Maintenance", false) => rows.OrderBy(r => r.NextMaintenance ?? DateOnly.MaxValue),
                ("Maintenance", true) => rows.OrderByDescending(r => r.NextMaintenance ?? DateOnly.MinValue),
                _ => rows.OrderBy(r => r.Condition is AssetCondition.Broken or AssetCondition.NeedsRepair ? 0 : 1).ThenBy(r => r.PropertyName)
                    .ThenBy(r => r.RoomCode ?? "~").ThenBy(r => r.Name)
            };
            return Page(sorted, q.PageIndex, q.PageSize);
        });
    }

    public async Task<AssetCounts> GetCountsAsync(int? propertyId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.3);
        return Data.Read(() =>
        {
            var assets = Scoped(propertyId);
            int C(string f) => assets.Count(a => Matches(a, f));
            return new AssetCounts(C("all"), C("in-room"), C("common"), C("attention"), C("maintenance-due"), C("warranty"), C("disposed"),
                assets.Where(a => a.Condition != AssetCondition.Disposed).Sum(a => a.PurchaseValue));
        });
    }

    public async Task<AssetDetail?> GetDetailAsync(int id, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var a = Data.Assets.GetById(id);
            if (a is null || !InScope(a.PropertyId)) return null;
            var rm = Mapper();
            var occupancy = a.RoomId is { } rid ? rm.ActiveOccupancyOfRoom(rid) : null;
            var related = Data.Tickets.Find(t => a.RoomId.HasValue ? t.RoomId == a.RoomId : t.PropertyId == a.PropertyId && t.RoomId == null)
                .Where(t => TextSearch.Normalize($"{t.Title} {t.Description}").Contains(TextSearch.Normalize(KeyWord(a.Name))) || a.RoomId is not null)
                .OrderByDescending(t => t.ReportedAt).Take(10).Select(rm.ToItem).ToList();
            return new AssetDetail
            {
                Asset = a,
                Row = rm.ToRow(a),
                History = a.History.OrderByDescending(h => h.At).ToList(),
                RelatedTickets = related,
                CurrentTenant = occupancy is null ? null : rm.TenantName(occupancy.TenantId),
                CanManage = User.Can(Permission.ManageAssets),
                IsMaintenanceDue = IsMaintenanceDue(a)
            };
        });
    }

    /// <summary>Từ khóa chính của tên tài sản (“Máy lạnh 1HP” → “máy lạnh”) để tìm ticket liên quan ở khu vực chung.</summary>
    private static string KeyWord(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words.Take(Math.Min(2, words.Length)));
    }

    private ValidationBag Validate(AssetInput input)
    {
        var errors = new ValidationBag();
        if (Validators.Text(input.Name, "tên tài sản", 120) is { } n) errors.Add(nameof(input.Name), n);
        var property = Data.Properties.GetById(input.PropertyId);
        if (property is null || !InScope(property.Id)) errors.Add(nameof(input.PropertyId), "Vui lòng chọn cơ sở trong phạm vi được phân quyền.");
        if (input.RoomId is { } rid && Data.Rooms.GetById(rid)?.PropertyId != input.PropertyId) errors.Add(nameof(input.RoomId), "Phòng không thuộc cơ sở đã chọn.");
        if (input.PurchaseDate > Today) errors.Add(nameof(input.PurchaseDate), "Ngày mua không được ở tương lai.");
        if (input.PurchaseValue < 0) errors.Add(nameof(input.PurchaseValue), "Giá trị không âm.");
        if (input.WarrantyUntil is { } w && w < input.PurchaseDate) errors.Add(nameof(input.WarrantyUntil), "Hạn bảo hành phải sau ngày mua.");
        if (input.MaintenanceIntervalMonths is < 0 or > 60) errors.Add(nameof(input.MaintenanceIntervalMonths), "Chu kỳ bảo trì 0–60 tháng (0 = không định kỳ).");
        if (input.Condition == AssetCondition.Disposed) errors.Add(nameof(input.Condition), "Dùng thao tác Thanh lý để thanh lý tài sản.");
        return errors;
    }

    private static DateOnly? NextMaintenance(DateOnly from, int months) => months > 0 ? from.AddMonths(months) : null;

    public async Task<OperationResult<int>> CreateAsync(AssetInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageAssets) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct);
        var errors = Validate(input);
        if (errors.HasErrors) return OperationResult<int>.Fail(errors.Errors);
        var id = Data.Write(() =>
        {
            var property = Data.Properties.GetById(input.PropertyId)!;
            var seq = Data.Assets.CountWhere(a => a.PropertyId == property.Id) + 1;
            string code;
            do code = $"TS-{property.Code}-{seq++:000}"; while (Data.Assets.Exists(a => a.Code == code));
            var asset = Data.Assets.Add(new Asset
            {
                Code = code, Name = input.Name.Trim(), Category = input.Category, PropertyId = input.PropertyId, RoomId = input.RoomId,
                Brand = input.Brand?.Trim(), SerialNumber = input.SerialNumber?.Trim(), PurchaseDate = input.PurchaseDate, PurchaseValue = input.PurchaseValue,
                Condition = input.Condition, WarrantyUntil = input.WarrantyUntil, MaintenanceIntervalMonths = input.MaintenanceIntervalMonths,
                NextMaintenanceDate = NextMaintenance(input.PurchaseDate > Today.AddMonths(-input.MaintenanceIntervalMonths) ? input.PurchaseDate : Today, input.MaintenanceIntervalMonths),
                Note = input.Note?.Trim()
            });
            asset.History.Add(new AssetHistoryEntry
            {
                At = Now, Type = AssetEventType.Purchased, Description = $"Ghi nhận tài sản, giá trị {Money.Format(input.PurchaseValue)}", Condition = input.Condition,
                Actor = User.ActorName, Cost = input.PurchaseValue
            });
            Audit("Thêm tài sản", EntityKind.Asset, asset.Id, asset.Code, asset.Name, asset.PropertyId);
            return asset.Id;
        }, EntityKind.Asset);
        return OperationResult<int>.Ok(id, "Đã thêm tài sản.");
    }

    public async Task<OperationResult> UpdateAsync(int id, AssetInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageAssets) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var asset = Data.Assets.GetById(id);
        if (asset is null || !InScope(asset.PropertyId)) return OperationResult.Fail("Không tìm thấy tài sản.");
        if (asset.Condition == AssetCondition.Disposed) return OperationResult.Fail("Tài sản đã thanh lý — không sửa.");
        var errors = Validate(input);
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);
        if (input.PropertyId != asset.PropertyId || input.RoomId != asset.RoomId) return OperationResult.Fail("Dùng thao tác Di chuyển để đổi vị trí (có ghi lịch sử).");
        Data.Write(() =>
        {
            if (asset.Condition != input.Condition)
                asset.History.Add(new AssetHistoryEntry { At = Now, Type = AssetEventType.ConditionChanged, Description = $"Cập nhật tình trạng: {StatusMapper.Map(input.Condition).Label}", Condition = input.Condition, Actor = User.ActorName });
            if (asset.MaintenanceIntervalMonths != input.MaintenanceIntervalMonths)
            {
                var last = asset.History.Where(h => h.Type == AssetEventType.Maintenance).Select(h => DateOnly.FromDateTime(h.At)).DefaultIfEmpty(asset.PurchaseDate).Max();
                asset.NextMaintenanceDate = NextMaintenance(last, input.MaintenanceIntervalMonths);
            }
            asset.Name = input.Name.Trim();
            asset.Category = input.Category;
            asset.Brand = input.Brand?.Trim();
            asset.SerialNumber = input.SerialNumber?.Trim();
            asset.PurchaseDate = input.PurchaseDate;
            asset.PurchaseValue = input.PurchaseValue;
            asset.Condition = input.Condition;
            asset.WarrantyUntil = input.WarrantyUntil;
            asset.MaintenanceIntervalMonths = input.MaintenanceIntervalMonths;
            asset.Note = input.Note?.Trim();
            Audit("Sửa tài sản", EntityKind.Asset, id, asset.Code, asset.Name, asset.PropertyId);
        }, EntityKind.Asset);
        return OperationResult.Ok("Đã cập nhật tài sản.");
    }

    public async Task<OperationResult> RecordMaintenanceAsync(int id, AssetMaintenanceInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageAssets) is { } denied) return denied;
        if (input.RecordExpense && Require(Permission.ManageFinance) is { } noFinance) return noFinance;
        await SimulateLatencyAsync(ct);
        var asset = Data.Assets.GetById(id);
        if (asset is null || !InScope(asset.PropertyId)) return OperationResult.Fail("Không tìm thấy tài sản.");
        if (asset.Condition == AssetCondition.Disposed) return OperationResult.Fail("Tài sản đã thanh lý.");
        if (input.Date > Today) return OperationResult.Fail("Date", "Ngày bảo trì không được ở tương lai.");
        if (Validators.Text(input.Description, "nội dung", 300) is { } d) return OperationResult.Fail("Description", d);
        if (input.Cost is < 0) return OperationResult.Fail("Cost", "Chi phí không âm.");
        if (input.ConditionAfter == AssetCondition.Disposed) return OperationResult.Fail("ConditionAfter", "Dùng thao tác Thanh lý.");
        var category = input.RecordExpense && input.Cost > 0
            ? Data.CashCategories.Find(c => c.IsSystem && c.Direction == CashDirection.Expense && c.Icon == "Wrench").FirstOrDefault()
            : null;
        if (input.RecordExpense && input.Cost > 0 && category is null) return OperationResult.Fail("Chưa có danh mục chi “Sửa chữa”.");
        Data.Write(() =>
        {
            asset.History.Add(new AssetHistoryEntry
            {
                At = input.Date.ToDateTime(TimeOnly.FromDateTime(Now)), Type = AssetEventType.Maintenance, Description = input.Description.Trim(),
                Condition = input.ConditionAfter, Actor = User.ActorName, Cost = input.Cost
            });
            asset.Condition = input.ConditionAfter;
            asset.NextMaintenanceDate = NextMaintenance(input.Date, asset.MaintenanceIntervalMonths);
            if (category is not null)
            {
                var entry = Data.CashEntries.Add(new CashEntry
                {
                    Code = Data.NextCode("PC", BillingMonth.FromDate(input.Date)), Direction = CashDirection.Expense, CategoryId = category.Id, Amount = input.Cost!.Value,
                    Date = input.Date, PropertyId = asset.PropertyId, RoomId = asset.RoomId, Description = $"Bảo trì tài sản {asset.Code} — {asset.Name}: {input.Description.Trim()}",
                    Method = PaymentMethod.Cash, RecordedBy = User.ActorName, CreatedAt = Now
                });
                Audit("Ghi chi phí bảo trì", EntityKind.CashEntry, entry.Id, entry.Code, $"{Money.Format(entry.Amount)} cho {asset.Code}", asset.PropertyId);
            }
            Audit("Ghi bảo trì tài sản", EntityKind.Asset, id, asset.Code, input.Description.Trim(), asset.PropertyId);
        }, EntityKind.Asset, EntityKind.CashEntry);
        return OperationResult.Ok(asset.NextMaintenanceDate is { } next ? $"Đã ghi bảo trì. Lần kế tiếp: {DateFormats.Date(next)}." : "Đã ghi bảo trì.");
    }

    public async Task<OperationResult> ChangeConditionAsync(int id, AssetCondition condition, string note, CancellationToken ct = default)
    {
        if (Require(Permission.ManageAssets) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.5);
        var asset = Data.Assets.GetById(id);
        if (asset is null || !InScope(asset.PropertyId)) return OperationResult.Fail("Không tìm thấy tài sản.");
        if (asset.Condition == AssetCondition.Disposed) return OperationResult.Fail("Tài sản đã thanh lý.");
        if (condition == AssetCondition.Disposed) return OperationResult.Fail("Dùng thao tác Thanh lý.");
        if (condition == asset.Condition) return OperationResult.Ok("Không có thay đổi.");
        var before = asset.Condition;
        Data.Write(() =>
        {
            asset.Condition = condition;
            asset.History.Add(new AssetHistoryEntry
            {
                At = Now, Type = AssetEventType.ConditionChanged,
                Description = string.IsNullOrWhiteSpace(note) ? $"Cập nhật tình trạng: {StatusMapper.Map(condition).Label}" : note.Trim(), Condition = condition, Actor = User.ActorName
            });
            Audit("Đổi tình trạng tài sản", EntityKind.Asset, id, asset.Code, $"{StatusMapper.Map(before).Label} → {StatusMapper.Map(condition).Label}", asset.PropertyId, note,
                StatusMapper.Map(before).Label, StatusMapper.Map(condition).Label);
        }, EntityKind.Asset);
        return OperationResult.Ok("Đã cập nhật tình trạng.");
    }

    public async Task<OperationResult> MoveAsync(int id, int propertyId, int? roomId, string note, CancellationToken ct = default)
    {
        if (Require(Permission.ManageAssets) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.5);
        var asset = Data.Assets.GetById(id);
        if (asset is null || !InScope(asset.PropertyId)) return OperationResult.Fail("Không tìm thấy tài sản.");
        if (asset.Condition == AssetCondition.Disposed) return OperationResult.Fail("Tài sản đã thanh lý.");
        if (!InScope(propertyId) || Data.Properties.GetById(propertyId) is null) return OperationResult.Fail("PropertyId", "Cơ sở ngoài phạm vi.");
        if (roomId is { } rid && Data.Rooms.GetById(rid)?.PropertyId != propertyId) return OperationResult.Fail("RoomId", "Phòng không thuộc cơ sở đã chọn.");
        if (asset.PropertyId == propertyId && asset.RoomId == roomId) return OperationResult.Fail("Vị trí mới trùng vị trí hiện tại.");
        if (string.IsNullOrWhiteSpace(note) || note.Trim().Length < 3) return OperationResult.Fail("Note", "Ghi lý do di chuyển.");
        string Where(int pid, int? r) => r is { } x ? $"phòng {Data.Rooms.GetById(x)?.Code}" : $"khu vực chung {Data.Properties.GetById(pid)?.Name}";
        var from = Where(asset.PropertyId, asset.RoomId);
        var to = Where(propertyId, roomId);
        Data.Write(() =>
        {
            asset.PropertyId = propertyId;
            asset.RoomId = roomId;
            asset.History.Add(new AssetHistoryEntry { At = Now, Type = AssetEventType.Moved, Description = $"Di chuyển từ {from} sang {to}: {note.Trim()}", Condition = asset.Condition, Actor = User.ActorName });
            Audit("Di chuyển tài sản", EntityKind.Asset, id, asset.Code, $"{from} → {to}", propertyId, note, from, to);
        }, EntityKind.Asset);
        return OperationResult.Ok($"Đã chuyển tài sản sang {to}.");
    }

    public async Task<OperationResult> DisposeAsync(int id, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.ManageAssets) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.5);
        var asset = Data.Assets.GetById(id);
        if (asset is null || !InScope(asset.PropertyId)) return OperationResult.Fail("Không tìm thấy tài sản.");
        if (asset.Condition == AssetCondition.Disposed) return OperationResult.Fail("Tài sản đã thanh lý trước đó.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return OperationResult.Fail("Reason", "Ghi lý do thanh lý (ít nhất 5 ký tự).");
        Data.Write(() =>
        {
            asset.Condition = AssetCondition.Disposed;
            asset.NextMaintenanceDate = null;
            asset.History.Add(new AssetHistoryEntry { At = Now, Type = AssetEventType.Disposed, Description = $"Thanh lý: {reason.Trim()}", Condition = AssetCondition.Disposed, Actor = User.ActorName });
            Audit("Thanh lý tài sản", EntityKind.Asset, id, asset.Code, asset.Name, asset.PropertyId, reason);
        }, EntityKind.Asset);
        return OperationResult.Ok("Đã thanh lý tài sản (hồ sơ được giữ lại).");
    }
}
