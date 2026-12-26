using System.Data;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;
using SmartRent.Core.Common;

namespace SmartRent.SqlServer;

public sealed class SqlStore(string connection)
{
    public const string DefaultConnection = @"Server=.\SQLEXPRESS;Database=SmartRent;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Application Name=SmartRent";
    internal static readonly Dictionary<Type,string> Tables = new()
    {
        [typeof(Workspace)] = "workspace", [typeof(AppUser)] = "users",
        [typeof(Property)] = "properties", [typeof(Floor)] = "floors",
        [typeof(PropertyTariff)] = "tariffs", [typeof(Room)] = "rooms",
        [typeof(Reservation)] = "reservations", [typeof(Tenant)] = "tenants",
        [typeof(Contract)] = "contracts", [typeof(Occupancy)] = "occupancies",
        [typeof(UtilityMeter)] = "meters", [typeof(UtilityReading)] = "readings",
        [typeof(BillingPeriod)] = "billing_periods", [typeof(Invoice)] = "invoices",
        [typeof(Payment)] = "payments", [typeof(DepositTransaction)] = "deposits",
        [typeof(CashCategory)] = "cash_categories", [typeof(CashEntry)] = "cash_entries",
        [typeof(MaintenanceTicket)] = "tickets", [typeof(Asset)] = "assets",
        [typeof(Notification)] = "notifications", [typeof(AuditEntry)] = "audit_entries",
        [typeof(AiConversation)] = "ai_conversations", [typeof(RoomPhoto)] = "room_photos"
    };

    private static IEnumerable<string> ExtraDdl()
    {
        // Also maintain updated_at when a row is edited manually from SSMS.
        foreach (var table in Tables.Values)
            yield return $"""
                CREATE OR ALTER TRIGGER dbo.tr_{table}_updated ON dbo.[{table}] AFTER UPDATE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
                    UPDATE t SET updated_at = SYSDATETIME()
                    FROM dbo.[{table}] t JOIN inserted i ON i.id = t.id;
                END
                """;
        using var reader = new StreamReader(typeof(SqlStore).Assembly.GetManifestResourceStream("Views.sql")!);
        foreach (var batch in Regex.Split(reader.ReadToEnd(), @"(?im)^GO\s*$"))
            if (!string.IsNullOrWhiteSpace(batch)) yield return batch;
    }

    public string SchemaScript()
    {
        using var db = new RentalDb(connection);
        return db.Database.GenerateCreateScript() + Environment.NewLine +
            string.Join("\nGO\n", ExtraDdl()) + "\nGO\n";
    }

    public void Initialize()
    {
        using var db = new RentalDb(connection);
        var creator = db.GetService<IRelationalDatabaseCreator>();
        if (!creator.Exists()) creator.Create();
        using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
        db.Database.ExecuteSqlRaw("""
            DECLARE @r int;
            EXEC @r = sys.sp_getapplock @Resource=N'SmartRent.Setup', @LockMode='Exclusive', @LockOwner='Transaction';
            IF @r < 0 THROW 50001, 'Cannot acquire setup lock', 1;
            """);
        if (!creator.HasTables())
        {
            creator.CreateTables();
            foreach (var batch in ExtraDdl()) db.Database.ExecuteSqlRaw(batch);
            SeedNewDatabase(db);
        }
        else if (db.Set<Workspace>().Select(w => w.SchemaVersion).SingleOrDefault() != 1)
            throw new InvalidOperationException("Thiếu workspace hoặc phiên bản không tương thích. Kiểm tra dữ liệu trước khi mở SmartRent.");
        EnsureAuthColumns(db);
        EnsureRoomPhotos(db);
        transaction.Commit();
    }

    private static void EnsureAuthColumns(RentalDb db)
    {
        foreach (var statement in new[]
        {
            "IF COL_LENGTH('dbo.users','password_hash') IS NULL ALTER TABLE dbo.users ADD password_hash nvarchar(512) NOT NULL CONSTRAINT DF_users_password_hash DEFAULT N''",
            "IF COL_LENGTH('dbo.users','password_changed_at') IS NULL ALTER TABLE dbo.users ADD password_changed_at datetime2 NULL",
            "IF COL_LENGTH('dbo.users','failed_login_attempts') IS NULL ALTER TABLE dbo.users ADD failed_login_attempts int NOT NULL CONSTRAINT DF_users_failed_login_attempts DEFAULT 0",
            "IF COL_LENGTH('dbo.users','locked_until') IS NULL ALTER TABLE dbo.users ADD locked_until datetime2 NULL",
            "IF COL_LENGTH('dbo.users','password_reset_code') IS NULL ALTER TABLE dbo.users ADD password_reset_code nvarchar(20) NULL",
            "IF COL_LENGTH('dbo.users','password_reset_expires_at') IS NULL ALTER TABLE dbo.users ADD password_reset_expires_at datetime2 NULL"
        }) db.Database.ExecuteSqlRaw(statement);
    }

    // Database của bản cũ chưa có bảng ảnh: lấy đúng lệnh tạo bảng của EF rồi cài lại trigger và view.
    private static void EnsureRoomPhotos(RentalDb db)
    {
        if (db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sys.tables WHERE object_id=OBJECT_ID('dbo.room_photos')").Single() > 0) return;
        foreach (var batch in Regex.Split(db.Database.GenerateCreateScript(), @"(?im)^GO\s*$").Where(b => b.Contains("[room_photos]")))
            db.Database.ExecuteSqlRaw(batch);
        foreach (var batch in ExtraDdl()) db.Database.ExecuteSqlRaw(batch);
    }

    private static void SeedNewDatabase(RentalDb db)
    {
        var store = new DemoDataStore();
        new DemoSeeder(store, new SystemClock()).Seed();
        var workspace = new Workspace { Id = 1, SeededAt = store.SeededAt, Settings = store.Settings,
            Permissions = store.RolePermissions, Counters = store.Counters() };
        db.Add(workspace);
        db.AddRange(store.Properties);
        db.AddRange(store.Floors);
        db.AddRange(store.Tariffs);
        db.AddRange(store.Rooms);
        db.AddRange(store.Reservations);
        db.AddRange(store.Tenants);
        db.AddRange(store.Occupancies);
        db.AddRange(store.Contracts);
        db.AddRange(store.Meters);
        db.AddRange(store.Readings);
        db.AddRange(store.BillingPeriods);
        db.AddRange(store.Invoices);
        db.AddRange(store.Payments);
        db.AddRange(store.Deposits);
        db.AddRange(store.CashEntries);
        db.AddRange(store.CashCategories);
        db.AddRange(store.Tickets);
        db.AddRange(store.Assets);
        db.AddRange(store.Notifications);
        db.AddRange(store.AuditEntries);
        db.AddRange(store.Users);
        db.AddRange(store.AiConversations);
        SqlUnit.Save(db, workspace);
    }
}
