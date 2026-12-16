using System.Data;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;
using SmartRent.Core.Services;

namespace SmartRent.SqlServer;

public sealed class SqlStore : IDisposable
{
    public const string DefaultConnection = @"Server=.\SQLEXPRESS;Database=SmartRent;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Application Name=SmartRent";
    private readonly RentalDb db;
    private readonly DemoDataStore store;
    private readonly DemoUserContext user;
    private Workspace workspace = null!;
    private readonly List<Action> loaders = [];
    private readonly List<IEnumerable<Entity>> lists = [];
    private HashSet<Entity> tracked = [];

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
        [typeof(AiConversation)] = "ai_conversations"
    };

    public SqlStore(string connection, DemoDataStore store, DemoUserContext user)
    {
        this.store = store;
        this.user = user;
        db = new RentalDb(connection);
        void Map<T>(List<T> list) where T : Entity
        {
            lists.Add(list);
            loaders.Add(() =>
            {
                list.Clear();
                list.AddRange(db.Set<T>().OrderBy(x => x.Id));
            });
        }
        Map(store.Users); Map(store.Properties); Map(store.Floors); Map(store.Tariffs);
        Map(store.Rooms); Map(store.Reservations); Map(store.Tenants); Map(store.Contracts);
        Map(store.Occupancies); Map(store.Meters); Map(store.Readings); Map(store.BillingPeriods);
        Map(store.Invoices); Map(store.Payments); Map(store.Deposits); Map(store.CashCategories);
        Map(store.CashEntries); Map(store.Tickets); Map(store.Assets); Map(store.Notifications);
        Map(store.AuditEntries); Map(store.AiConversations);
    }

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

    public string SchemaScript() => db.Database.GenerateCreateScript() + Environment.NewLine +
        string.Join("\nGO\n", ExtraDdl()) + "\nGO\n";

    public void Initialize(DemoSeeder seeder)
    {
        lock (store.SyncRoot)
        {
            var creator = db.GetService<IRelationalDatabaseCreator>();
            if (!creator.Exists()) creator.Create();
            using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
            db.Database.ExecuteSqlRaw("""
                DECLARE @r int;
                EXEC @r = sys.sp_getapplock @Resource=N'SmartRent.Setup', @LockMode='Exclusive', @LockOwner='Transaction';
                IF @r < 0 THROW 50001, 'Cannot acquire setup lock', 1;
                """);
            if (!creator.HasTables()) creator.CreateTables();
            if (!db.Set<Workspace>().Any())
            {
                foreach (var batch in ExtraDdl()) db.Database.ExecuteSqlRaw(batch);
                seeder.Seed();
                workspace = new Workspace { Id = 1, SeededAt = store.SeededAt };
                db.Add(workspace);
                Commit();
            }
            else ReadAll();
            transaction.Commit();
            store.Commit = Commit;
            store.Rollback = Reload;
        }
    }

    private void ReadAll()
    {
        workspace = db.Set<Workspace>().Single();
        if (workspace.SchemaVersion != 1) throw new InvalidOperationException("Phiên bản dữ liệu SmartRent không tương thích.");
        foreach (var load in loaders) load();
        store.Settings = workspace.Settings;
        store.RolePermissions = workspace.Permissions;
        store.RestoreCounters(workspace.Counters);
        store.SeededAt = workspace.SeededAt;
        store.IsSeeded = true;
        tracked = lists.SelectMany(list => list).ToHashSet();
    }

    private void Reload()
    {
        var id = user.CurrentUser?.Id;
        try
        {
            db.ChangeTracker.Clear();
            using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
            ReadAll();
            transaction.Commit();
            if (id.HasValue) user.SetUser(store.Users.SingleOrDefault(u => u.Id == id));
        }
        catch (Exception error)
        {
            store.Commit = () => throw new InvalidOperationException("Cần mở lại ứng dụng để kết nối SQL Server.");
            throw new InvalidOperationException("Không thể tải lại từ SQL Server. Hãy đóng và mở lại ứng dụng.", error);
        }
    }

    private void Commit()
    {
        var current = lists.SelectMany(list => list).ToHashSet();
        db.RemoveRange(tracked.Except(current));
        db.AddRange(current.Except(tracked));
        workspace.Settings = store.Settings;
        workspace.Permissions = store.RolePermissions;
        workspace.Counters = store.Counters();

        var changes = db.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList();
        if (changes.Count == 0) return;
        workspace.Revision++;
        var now = DateTime.Now;
        foreach (var entry in changes)
        {
            if (entry.State == EntityState.Deleted) continue;
            var created = entry.Property("CreatedAt");
            var updated = entry.Property("UpdatedAt");
            if (entry.State == EntityState.Added)
            {
                if ((DateTime)created.CurrentValue! == default)
                    created.CurrentValue = entry.Entity switch
                    {
                        Payment p when p.RecordedAt != default => p.RecordedAt,
                        AuditEntry a => a.At,
                        MaintenanceTicket t => t.ReportedAt,
                        DepositTransaction d => d.Date,
                        _ => now
                    };
                if ((DateTime)updated.CurrentValue! < (DateTime)created.CurrentValue!) updated.CurrentValue = created.CurrentValue;
            }
            else
            {
                created.IsModified = false;
                updated.CurrentValue = now;
            }
        }
        db.Entry(workspace).Property<DateTime>("UpdatedAt").CurrentValue = now;
        try
        {
            // One SaveChanges transaction covers the business rows, counters and audit trail.
            db.SaveChanges();
            tracked = current;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new InvalidOperationException("Dữ liệu đã thay đổi ở phiên khác. Hãy tải lại danh sách trước khi lưu.", ex);
        }
    }

    public void Dispose()
    {
        store.Commit = store.Rollback = null;
        db.Dispose();
    }
}
