using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.MockData;

/// <summary>
/// Sinh bộ dữ liệu demo có liên kết, tương đối theo ngày hiện tại của <see cref="IClock"/>.
/// Tên, email (@*.test), số điện thoại (0900 000 xxx) và số giấy tờ đều là dữ liệu giả.
/// Dùng Random cố định hạt giống → cùng một ngày cho ra cùng bộ dữ liệu.
/// </summary>
public sealed partial class DemoSeeder(DemoDataStore store, IClock clock)
{
    public const string DemoPassword = "demo123";

    private readonly Random _rng = new(20261015);
    private DateTime _now;
    private DateOnly _today;
    private BillingMonth _current;

    private AppUser _owner = null!, _admin = null!, _manager = null!, _accountant = null!, _staffTech = null!, _staffOps = null!;
    private Property _lotus = null!, _riverside = null!, _garden = null!, _sunrise = null!;
    private readonly Dictionary<string, Room> _rooms = [];
    private readonly List<Tenant> _tenants = [];
    private readonly Dictionary<string, int> _categories = [];

    public void Seed()
    {
        lock (store.SyncRoot)
        {
            if (store.IsSeeded) return;
            _now = clock.Now;
            _today = DateOnly.FromDateTime(_now);
            _current = BillingMonth.FromDate(_today);

            SeedSettings();
            SeedUsers();
            SeedCategories();
            SeedProperties();
            SeedRooms();
            SeedAssets();
            SeedTenants();
            SeedRentals();
            SeedAssetHistory();
            SeedBillingPeriods();
            SeedExpenses();
            SeedTickets();
            SeedReservations();
            SeedAudit();
            SeedAiConversation();

            store.IsSeeded = true;
            store.SeededAt = _now;
        }

        // Thông báo cảnh báo được sinh bằng cùng bộ quy tắc với NotificationService.
        Services.NotificationGenerator.Refresh(new InMemoryDataContext(store), clock, markOldAsRead: true);
    }

    // ───────────────────────── Helpers ─────────────────────────

    private int Next(int min, int maxInclusive) => _rng.Next(min, maxInclusive + 1);
    private bool Chance(double p) => _rng.NextDouble() < p;
    private T Pick<T>(IReadOnlyList<T> items) => items[_rng.Next(items.Count)];

    private DateOnly MonthDay(int monthsAgo, int day)
    {
        var m = _current.AddMonths(-monthsAgo);
        return new DateOnly(m.Year, m.Month, Math.Min(day, m.DaysInMonth));
    }

    private DateTime At(DateOnly date, int hour, int minute = 0) => date.ToDateTime(new TimeOnly(hour, minute));

    private DateTime RandomTime(DateOnly date, int fromHour = 8, int toHour = 20) =>
        At(date, Next(fromHour, toHour), Next(0, 59));

    private T Add<T>(List<T> list, T entity) where T : Entity
    {
        if (entity.Id == 0) entity.Id = store.NextId<T>();
        list.Add(entity);
        return entity;
    }

    private void Audit(DateTime at, AppUser actor, string action, EntityKind kind, int? id, string label, string description,
        int? propertyId = null, string? reason = null, string? before = null, string? after = null)
    {
        if (at > _now) return;
        Add(store.AuditEntries, new AuditEntry
        {
            At = at, Actor = actor.FullName, ActorRole = actor.Role, Action = action, EntityKind = kind, EntityId = id,
            EntityLabel = label, Description = description, PropertyId = propertyId, Reason = reason, Before = before, After = after
        });
    }

    // ───────────────────────── Cài đặt & người dùng ─────────────────────────

    private void SeedSettings()
    {
        store.RolePermissions = PermissionMatrix.CreateDefaults();
        store.Settings = new AppSettings
        {
            Organization = new OrganizationSettings
            {
                LegalName = "Công ty TNHH SmartRent Demo",
                OwnerName = "Trần Minh Khang",
                TaxCode = "0000000000 (demo)",
                Address = "128 Nguyễn Gia Trí, Phường Thạnh Mỹ Tây, TP. Hồ Chí Minh",
                Phone = "0900 000 001",
                Email = "lienhe@smartrent.test",
                BankName = "Ngân hàng Demo (không có thật)",
                BankAccount = "0000 1111 2222",
                BankAccountName = "CONG TY SMARTRENT DEMO"
            },
            Smtp = new SmtpSettings { Enabled = false, Host = "", Port = 587, Encryption = "STARTTLS", FromName = "SmartRent", FromEmail = "no-reply@smartrent.test" },
            EmailTemplates =
            [
                new EmailTemplate { Key = "invoice-new", Name = "Hóa đơn mới", Subject = "[SmartRent] Hóa đơn {MaHoaDon} kỳ {Ky}", Body = "Chào {TenKhach},\n\nSmartRent gửi bạn hóa đơn {MaHoaDon} kỳ {Ky} của phòng {Phong}.\nTổng tiền: {TongTien}. Hạn thanh toán: {HanThanhToan}.\n\nTrân trọng,\n{TenDonVi}" },
                new EmailTemplate { Key = "payment-reminder", Name = "Nhắc thanh toán", Subject = "[SmartRent] Nhắc thanh toán hóa đơn {MaHoaDon}", Body = "Chào {TenKhach},\n\nHóa đơn {MaHoaDon} còn {SoTienConLai} chưa thanh toán, hạn {HanThanhToan}.\nVui lòng thanh toán hoặc liên hệ {HoTro} nếu cần hỗ trợ.\n\nTrân trọng,\n{TenDonVi}" },
                new EmailTemplate { Key = "contract-expiring", Name = "Nhắc hợp đồng sắp hết hạn", Subject = "[SmartRent] Hợp đồng {MaHopDong} sắp hết hạn", Body = "Chào {TenKhach},\n\nHợp đồng {MaHopDong} của phòng {Phong} sẽ hết hạn ngày {NgayKetThuc}.\nVui lòng phản hồi nếu bạn muốn gia hạn.\n\nTrân trọng,\n{TenDonVi}" },
                new EmailTemplate { Key = "payment-receipt", Name = "Biên nhận thanh toán", Subject = "[SmartRent] Biên nhận {MaGiaoDich}", Body = "Chào {TenKhach},\n\nSmartRent đã ghi nhận {SoTien} cho hóa đơn {MaHoaDon} lúc {ThoiGian}.\n\nTrân trọng,\n{TenDonVi}" }
            ]
        };
    }

    private void SeedUsers()
    {
        AppUser U(string name, string email, string phone, UserRole role, string title, string color, params int[] props) =>
            Add(store.Users, new AppUser
            {
                FullName = name, Email = email, Phone = phone, Role = role, Title = title, AvatarHex = color,
                AllowedPropertyIds = [.. props], CreatedAt = _now.AddMonths(-24), LastLoginAt = _now.AddDays(-Next(0, 3)).AddHours(-Next(1, 9))
            });

        _owner = U("Trần Minh Khang", "owner@smartrent.test", "0900 000 001", UserRole.Owner, "Chủ sở hữu", "#7C3AED");
        _admin = U("Lê Thu Hà", "admin@smartrent.test", "0900 000 002", UserRole.Admin, "Quản trị hệ thống", "#2563EB");
        _accountant = U("Nguyễn Ngọc Ánh", "accountant@smartrent.test", "0900 000 004", UserRole.Accountant, "Kế toán", "#16A34A");
        // Manager và Staff được gán cơ sở sau khi tạo cơ sở.
        _manager = U("Phạm Quốc Bảo", "manager@smartrent.test", "0900 000 003", UserRole.Manager, "Quản lý cơ sở", "#0891B2");
        _staffTech = U("Võ Văn Tài", "staff@smartrent.test", "0900 000 005", UserRole.Staff, "Kỹ thuật bảo trì", "#F59E0B");
        _staffOps = U("Đặng Thị Mai", "mai.dang@smartrent.test", "0900 000 006", UserRole.Staff, "Nhân viên vận hành", "#DB2777");
        _staffOps.CreatedAt = _now.AddMonths(-5);
    }

    private void SeedCategories()
    {
        void C(string key, string name, CashDirection dir, string icon, string color) =>
            _categories[key] = Add(store.CashCategories, new CashCategory { Name = name, Direction = dir, Icon = icon, ColorHex = color, IsSystem = key is "repair" or "other-expense" or "other-income" }).Id;

        C("repair", "Sửa chữa", CashDirection.Expense, "Wrench", "#F59E0B");
        C("power", "Điện chung", CashDirection.Expense, "Flash", "#EAB308");
        C("water", "Nước chung", CashDirection.Expense, "Drop", "#06B6D4");
        C("internet", "Internet", CashDirection.Expense, "Wifi1", "#6366F1");
        C("cleaning", "Vệ sinh", CashDirection.Expense, "Broom", "#10B981");
        C("security", "Bảo vệ", CashDirection.Expense, "ShieldCheckmark", "#64748B");
        C("salary", "Lương nhân viên", CashDirection.Expense, "People", "#7C3AED");
        C("equipment", "Mua thiết bị", CashDirection.Expense, "Box", "#2563EB");
        C("other-expense", "Chi phí khác", CashDirection.Expense, "MoreHorizontal", "#94A3B8");
        C("parking", "Thu gửi xe vãng lai", CashDirection.Income, "VehicleBicycle", "#16A34A");
        C("liquidation", "Thanh lý tài sản", CashDirection.Income, "ArrowSwap", "#0EA5E9");
        C("other-income", "Thu khác", CashDirection.Income, "MoneyHand", "#22C55E");
    }

    // ───────────────────────── Cơ sở & bảng giá ─────────────────────────

    private void SeedProperties()
    {
        Property P(string code, string name, string address, string ward, string province, string desc, string accent, DateOnly opened, int floors, string hotline)
        {
            var p = Add(store.Properties, new Property
            {
                Code = code, Name = name, AddressLine = address, Ward = ward, Province = province, Description = desc,
                AccentHex = accent, OpenedOn = opened, CreatedAt = At(opened.AddDays(-20), 9), HotlinePhone = hotline, Status = PropertyStatus.Active
            });
            for (var level = 1; level <= floors; level++)
                Add(store.Floors, new Floor { PropertyId = p.Id, Name = $"Tầng {level}", Level = level });
            return p;
        }

        _lotus = P("LOTUS", "SmartRent Lotus Residence", "128 Nguyễn Gia Trí", "Phường Thạnh Mỹ Tây", "TP. Hồ Chí Minh",
            "Tòa căn hộ dịch vụ 4 tầng gần các trường đại học, có thang máy, bảo vệ 24/7 và hầm xe.", "#2563EB", MonthDay(30, 1), 4, "0900 000 101");
        _riverside = P("RIVER", "SmartRent Riverside", "45 Đường số 9", "Phường Hiệp Bình", "TP. Hồ Chí Minh",
            "Khu phòng trọ ven sông, giá hợp lý cho sinh viên và người đi làm.", "#0891B2", MonthDay(26, 1), 3, "0900 000 102");
        _garden = P("GARDEN", "SmartRent Garden House", "36 Trần Thái Tông", "Phường Cầu Giấy", "TP. Hà Nội",
            "Nhà phố 2 tầng có sân vườn, phù hợp người đi làm văn phòng.", "#16A34A", MonthDay(20, 1), 2, "0900 000 103");
        _sunrise = P("SUNRISE", "SmartRent Sunrise Studio", "88 Lê Lợi", "Phường Hải Châu", "TP. Đà Nẵng",
            "Studio mới khai trương, nội thất đầy đủ, gần biển.", "#F59E0B", MonthDay(5, 1), 2, "0900 000 104");

        _lotus.ManagerUserId = _manager.Id;
        _riverside.ManagerUserId = _manager.Id;
        _garden.ManagerUserId = _staffOps.Id;
        _sunrise.ManagerUserId = _staffOps.Id;
        _manager.AllowedPropertyIds = [_lotus.Id, _riverside.Id];
        _staffTech.AllowedPropertyIds = [_lotus.Id, _garden.Id];
        _staffOps.AllowedPropertyIds = [_garden.Id, _sunrise.Id];

        // Lotus: đổi đơn giá cách đây 5 tháng → hóa đơn cũ vẫn giữ giá cũ (minh họa FLOW 09).
        var parking = new FeeDefinition { Key = "lotus-parking", Name = "Gửi xe máy", Amount = 100_000, Cycle = FeeCycle.Monthly, Basis = FeeBasis.PerQuantity, Unit = "xe" };
        Tariff(_lotus, _lotus.OpenedOn!.Value, 1, "Bảng giá khai trương", new TariffSet
        {
            ElectricityPrice = 3_800, WaterPrice = 25_000, ServiceFee = 120_000, InternetFee = 100_000, GarbageFee = 30_000,
            ExtraFees = [parking.Clone()]
        });
        Tariff(_lotus, MonthDay(5, 1), 1, "Điều chỉnh giá điện theo biểu giá mới, tăng phí dịch vụ (thêm bảo vệ ban đêm)", new TariffSet
        {
            ElectricityPrice = 4_000, WaterPrice = 25_000, ServiceFee = 150_000, InternetFee = 100_000, GarbageFee = 30_000,
            ExtraFees = [parking.Clone()]
        });

        var cardFee = new FeeDefinition { Key = "river-card", Name = "Phí làm thẻ từ", Amount = 50_000, Cycle = FeeCycle.OneTime, Basis = FeeBasis.Fixed, Unit = "lần" };
        var hallway = new FeeDefinition { Key = "river-clean", Name = "Vệ sinh hành lang", Amount = 50_000, Cycle = FeeCycle.Monthly, Basis = FeeBasis.Fixed };
        Tariff(_riverside, _riverside.OpenedOn!.Value, 5, "Bảng giá mặc định", new TariffSet
        {
            ElectricityPrice = 3_500, WaterPrice = 20_000, ServiceFee = 100_000, InternetFee = 80_000, GarbageFee = 20_000,
            ExtraFees = [cardFee.Clone(), hallway.Clone()]
        });
        // Bảng giá đã lên lịch cho tháng sau (chưa có hiệu lực).
        Tariff(_riverside, _current.Next.FirstDay, 5, "Tăng giá nước theo thông báo của đơn vị cấp nước", new TariffSet
        {
            ElectricityPrice = 3_500, WaterPrice = 22_000, ServiceFee = 100_000, InternetFee = 80_000, GarbageFee = 20_000,
            ExtraFees = [cardFee.Clone(), hallway.Clone()]
        }, createdAt: _now.AddDays(-2));

        Tariff(_garden, _garden.OpenedOn!.Value, 5, "Bảng giá mặc định", new TariffSet
        {
            ElectricityPrice = 4_000, WaterPrice = 30_000, ServiceFee = 100_000, InternetFee = 100_000, GarbageFee = 0, ManagementFee = 80_000,
            ExtraFees = [new FeeDefinition { Key = "garden-common", Name = "Vệ sinh khu vực chung", Amount = 30_000, Cycle = FeeCycle.Monthly, Basis = FeeBasis.PerPerson, Unit = "người" }]
        });

        Tariff(_sunrise, _sunrise.OpenedOn!.Value, 10, "Bảng giá khai trương", new TariffSet
        {
            ElectricityPrice = 3_900, WaterPrice = 22_000, ServiceFee = 200_000, InternetFee = 0, GarbageFee = 25_000,
            ExtraFees = [new FeeDefinition { Key = "sunrise-setup", Name = "Phí kích hoạt dịch vụ", Amount = 150_000, Cycle = FeeCycle.OneTime, Basis = FeeBasis.Fixed, Unit = "lần" }]
        });
    }

    private PropertyTariff Tariff(Property p, DateOnly from, int invoiceDay, string note, TariffSet prices, DateTime? createdAt = null) =>
        Add(store.Tariffs, new PropertyTariff
        {
            PropertyId = p.Id, EffectiveFrom = from, InvoiceDay = invoiceDay, Note = note, Prices = prices,
            CreatedAt = createdAt ?? At(from.AddDays(-10), 10), CreatedBy = _owner.FullName
        });

    // ───────────────────────── Phòng ─────────────────────────

    private void SeedRooms()
    {
        void R(Property p, string code, int level, RoomType type, decimal area, int capacity, decimal rent, string[] amenities,
            RoomStatus status = RoomStatus.Available, string? statusNote = null, string? position = null, string? note = null)
        {
            var floor = store.Floors.First(f => f.PropertyId == p.Id && f.Level == level);
            var stable = code.Sum(c => c);
            var room = Add(store.Rooms, new Room
            {
                PropertyId = p.Id, FloorId = floor.Id, Code = code, Name = $"Phòng {code}", Type = type, Area = area, Capacity = capacity,
                MonthlyRent = rent, Deposit = rent, Amenities = [.. amenities], Status = status, StatusNote = statusNote, Position = position,
                InfoNotes = note is null ? [] : [note], CreatedAt = At(p.OpenedOn!.Value.AddDays(-7), 14),
                Images = [new RoomImage { Source = $"demo:{stable % 6}", IsCover = true, Caption = "Ảnh minh họa (demo)" },
                          new RoomImage { Source = $"demo:{(stable / 7) % 6}", Caption = "Góc phòng (demo)" }],
                Description = $"{Labels.Of(type)} {area:0.#} m² tại {p.Name}, tối đa {capacity} người."
            });
            _rooms[code] = room;
            var installed = p.OpenedOn!.Value.AddDays(-7);
            Add(store.Meters, new UtilityMeter { RoomId = room.Id, Kind = MeterKind.Electricity, SerialNumber = $"DT-{code}-{Next(1000, 9999)}", InstalledOn = installed, InitialReading = Next(150, 1200) });
            Add(store.Meters, new UtilityMeter { RoomId = room.Id, Kind = MeterKind.Water, SerialNumber = $"NC-{code}-{Next(1000, 9999)}", InstalledOn = installed, InitialReading = Next(20, 180) });
        }

        string[] std = ["ac", "bed", "wardrobe", "heater", "wifi", "window", "parking", "security", "private-wc", "cooking"];
        string[] lux = [.. std, "fridge", "desk", "kitchen", "balcony", "elevator"];
        string[] basic = ["bed", "wifi", "parking", "private-wc", "cooking", "free-hours"];

        // Lotus — 12 phòng, 4 tầng
        R(_lotus, "L101", 1, RoomType.Studio, 28, 2, 4_500_000, [.. lux], position: "Mặt tiền, hướng Đông");
        R(_lotus, "L102", 1, RoomType.Single, 20, 2, 3_800_000, std);
        R(_lotus, "L103", 1, RoomType.Double, 32, 3, 5_200_000, lux, note: "Có gác lửng");
        R(_lotus, "L201", 2, RoomType.Studio, 28, 2, 4_600_000, lux);
        R(_lotus, "L202", 2, RoomType.Double, 35, 4, 5_500_000, lux, note: "Tối đa 4 người, 2 xe máy");
        R(_lotus, "L203", 2, RoomType.Single, 22, 2, 3_900_000, std);
        R(_lotus, "L301", 3, RoomType.Studio, 30, 2, 4_700_000, lux);
        R(_lotus, "L302", 3, RoomType.Apartment, 40, 3, 6_200_000, [.. lux, "washer"], note: "1 phòng ngủ + phòng khách");
        R(_lotus, "L303", 3, RoomType.Single, 22, 2, 3_900_000, std, RoomStatus.Maintenance, "Thấm trần, đang chống thấm và sơn lại");
        R(_lotus, "L401", 4, RoomType.Penthouse, 45, 3, 7_500_000, [.. lux, "washer"], position: "Tầng thượng, sân phơi riêng");
        R(_lotus, "L402", 4, RoomType.Studio, 30, 2, 4_800_000, lux);
        R(_lotus, "L403", 4, RoomType.Single, 24, 2, 4_000_000, std);

        // Riverside — 9 phòng, 3 tầng
        R(_riverside, "R101", 1, RoomType.Boarding, 22, 2, 3_200_000, basic);
        R(_riverside, "R102", 1, RoomType.Boarding, 20, 2, 3_000_000, basic);
        R(_riverside, "R103", 1, RoomType.Single, 24, 2, 3_500_000, [.. basic, "ac"]);
        R(_riverside, "R201", 2, RoomType.Studio, 26, 2, 3_900_000, [.. basic, "ac", "wardrobe", "heater"]);
        R(_riverside, "R202", 2, RoomType.Double, 30, 3, 4_300_000, [.. basic, "ac", "wardrobe"]);
        R(_riverside, "R203", 2, RoomType.Boarding, 20, 2, 3_000_000, basic);
        R(_riverside, "R301", 3, RoomType.Studio, 26, 2, 4_000_000, [.. basic, "ac", "wardrobe", "heater", "balcony"]);
        R(_riverside, "R302", 3, RoomType.Single, 24, 2, 3_600_000, [.. basic, "ac"]);
        R(_riverside, "R303", 3, RoomType.Boarding, 18, 1, 2_800_000, basic, RoomStatus.Hidden, "Dành làm kho dụng cụ, tạm không cho thuê");

        // Garden — 6 phòng, 2 tầng
        R(_garden, "G101", 1, RoomType.Studio, 30, 2, 4_800_000, lux, position: "Cạnh sân vườn");
        R(_garden, "G102", 1, RoomType.Single, 25, 2, 4_200_000, std);
        R(_garden, "G103", 1, RoomType.Studio, 30, 2, 4_800_000, lux, RoomStatus.Maintenance, "Thay sàn gỗ bị phồng do ẩm");
        R(_garden, "G201", 2, RoomType.Double, 34, 3, 5_300_000, lux);
        R(_garden, "G202", 2, RoomType.Single, 25, 2, 4_200_000, std);
        R(_garden, "G203", 2, RoomType.Studio, 28, 2, 4_600_000, lux);

        // Sunrise — 5 phòng, 2 tầng
        R(_sunrise, "S101", 1, RoomType.Apartment, 38, 3, 5_800_000, [.. lux, "washer"]);
        R(_sunrise, "S102", 1, RoomType.Studio, 28, 2, 4_200_000, lux);
        R(_sunrise, "S103", 1, RoomType.Studio, 28, 2, 4_200_000, lux);
        R(_sunrise, "S201", 2, RoomType.Studio, 30, 2, 4_400_000, lux, position: "View biển");
        R(_sunrise, "S202", 2, RoomType.Penthouse, 48, 4, 7_200_000, [.. lux, "washer"], position: "Tầng thượng, view biển");

        // Phòng dùng giá riêng (không kế thừa bảng giá cơ sở)
        _rooms["G202"].InheritTariff = false;
        _rooms["G202"].CustomTariff = new TariffSet
        {
            ElectricityPrice = 3_800, WaterPrice = 30_000, ServiceFee = 120_000, InternetFee = 100_000, ManagementFee = 80_000,
            ExtraFees = [new FeeDefinition { Key = "g202-common", Name = "Vệ sinh khu vực chung", Amount = 30_000, Cycle = FeeCycle.Monthly, Basis = FeeBasis.PerPerson, Unit = "người" }]
        };
        _rooms["S202"].InheritTariff = false;
        _rooms["S202"].CustomTariff = new TariffSet { ElectricityPrice = 3_900, WaterPrice = 22_000, ServiceFee = 300_000, GarbageFee = 25_000, ManagementFee = 200_000 };

        // Lịch sử giá phòng
        var l101 = _rooms["L101"];
        l101.PriceHistory.Add(new RoomPriceChange
        {
            EffectiveFrom = MonthDay(5, 1), OldRent = 4_200_000, NewRent = 4_500_000, OldDeposit = 4_200_000, NewDeposit = 4_500_000,
            Reason = "Nâng cấp nội thất, áp dụng cho hợp đồng mới", ChangedAt = At(MonthDay(5, 1).AddDays(-3), 10), ChangedBy = _owner.FullName
        });
        var r101 = _rooms["R101"];
        r101.PriceHistory.Add(new RoomPriceChange
        {
            EffectiveFrom = MonthDay(8, 1), OldRent = 3_000_000, NewRent = 3_200_000, OldDeposit = 3_000_000, NewDeposit = 3_200_000,
            Reason = "Điều chỉnh giá thị trường", ChangedAt = At(MonthDay(8, 1).AddDays(-5), 9), ChangedBy = _manager.FullName
        });
    }
}
