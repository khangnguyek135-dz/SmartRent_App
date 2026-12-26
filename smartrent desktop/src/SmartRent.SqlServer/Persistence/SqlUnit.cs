using SmartRent.Core.MockData;

namespace SmartRent.SqlServer;

// One instance per public service call, including validation and business rules.
internal sealed partial class SqlUnit : IDataContext, ISelectionQueries, IDisposable
{
    internal RentalDb Database { get; }
    private readonly Workspace workspace;
    public SqlUnit(RentalDb db)
    {
        Database = db;
        db.Database.OpenConnection();
        workspace = db.Set<Workspace>().Single();
        Properties = new SqlPropertyRepository(this);
        Floors = new SqlFloorRepository(this);
        Tariffs = new SqlPropertyTariffRepository(this);
        Rooms = new SqlRoomRepository(this);
        RoomPhotos = new SqlRoomPhotoRepository(this);
        Reservations = new SqlReservationRepository(this);
        Tenants = new SqlTenantRepository(this);
        Occupancies = new SqlOccupancyRepository(this);
        Contracts = new SqlContractRepository(this);
        Meters = new SqlMeterRepository(this);
        Readings = new SqlReadingRepository(this);
        BillingPeriods = new SqlBillingPeriodRepository(this);
        Invoices = new SqlInvoiceRepository(this);
        Payments = new SqlPaymentRepository(this);
        Deposits = new SqlDepositRepository(this);
        CashEntries = new SqlExpenseRepository(this);
        CashCategories = new SqlCashCategoryRepository(this);
        Tickets = new SqlTicketRepository(this);
        Assets = new SqlAssetRepository(this);
        Notifications = new SqlNotificationRepository(this);
        Audit = new SqlAuditRepository(this);
        Users = new SqlUserRepository(this);
        AiConversations = new SqlAiConversationRepository(this);
    }

    public IPropertyRepository Properties { get; }
    public IFloorRepository Floors { get; }
    public IPropertyTariffRepository Tariffs { get; }
    public IRoomRepository Rooms { get; }
    public IRoomPhotoRepository RoomPhotos { get; }
    public IReservationRepository Reservations { get; }
    public ITenantRepository Tenants { get; }
    public IOccupancyRepository Occupancies { get; }
    public IContractRepository Contracts { get; }
    public IMeterRepository Meters { get; }
    public IReadingRepository Readings { get; }
    public IBillingPeriodRepository BillingPeriods { get; }
    public IInvoiceRepository Invoices { get; }
    public IPaymentRepository Payments { get; }
    public IDepositRepository Deposits { get; }
    public IExpenseRepository CashEntries { get; }
    public ICashCategoryRepository CashCategories { get; }
    public ITicketRepository Tickets { get; }
    public IAssetRepository Assets { get; }
    public INotificationRepository Notifications { get; }
    public IAuditRepository Audit { get; }
    public IUserRepository Users { get; }
    public IAiConversationRepository AiConversations { get; }

    public AppSettings Settings { get => workspace.Settings; set => workspace.Settings = value; }
    public Dictionary<UserRole, HashSet<Permission>> RolePermissions => workspace.Permissions;
    public event EventHandler<DataChangedEventArgs>? Changed;

    internal int Next(string key, Func<int>? floor = null)
    {
        var last = workspace.Counters.GetValueOrDefault(key);
        return workspace.Counters[key] = checked(Math.Max(last, floor?.Invoke() ?? 0) + 1);
    }

    public string NextCode(string prefix, BillingMonth? period = null, int width = 4)
    {
        var key = period == null ? prefix : $"{prefix}-{period.Value.Key}";
        return $"{key}-{Next(key).ToString().PadLeft(width, '0')}";
    }

    public TResult Read<TResult>(Func<TResult> query) => query();
    public void Write(Action action, params EntityKind[] changed) =>
        Write(() => { action(); return true; }, changed);

    public TResult Write<TResult>(Func<TResult> action, params EntityKind[] changed)
    {
        using var transaction = Database.Database.BeginTransaction();
        var result = action();
        Save(Database, workspace);
        transaction.Commit();
        Changed?.Invoke(this, new DataChangedEventArgs(changed.ToHashSet()));
        return result;
    }

    internal static void Save(RentalDb db, Workspace workspace)
    {
        workspace.Revision++;
        var now = DateTime.Now;
        var changes = db.ChangeTracker.Entries<Entity>().Where(x => x.State is EntityState.Added or EntityState.Modified).ToArray();
        foreach (var entry in changes)
        {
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
        try { db.SaveChanges(); }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new InvalidOperationException("Dữ liệu đã thay đổi ở phiên khác. Hãy tải lại trước khi lưu.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql)
        {
            throw new InvalidOperationException($"SQL Server ({sql.Number}): {sql.Message}", ex);
        }
    }

    public void Dispose() => Database.Dispose();
}
