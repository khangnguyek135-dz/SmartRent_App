using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.MockData;

public class InMemoryRepository<T>(DemoDataStore store, List<T> items) : IRepository<T> where T : Entity
{
    protected DemoDataStore Store { get; } = store;

    public int Count
    {
        get { lock (Store.SyncRoot) return items.Count; }
    }

    public IReadOnlyList<T> GetAll()
    {
        lock (Store.SyncRoot) return items.ToList();
    }

    public T? GetById(int id)
    {
        lock (Store.SyncRoot) return items.FirstOrDefault(x => x.Id == id);
    }

    public IReadOnlyList<T> Find(System.Linq.Expressions.Expression<Func<T, bool>> predicate)
    {
        lock (Store.SyncRoot) return items.Where(predicate.Compile()).ToList();
    }

    public Task<IReadOnlyList<T>> FindAsync(System.Linq.Expressions.Expression<Func<T, bool>> predicate, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(Find(predicate));
    }

    public int CountWhere(System.Linq.Expressions.Expression<Func<T, bool>> predicate) => Find(predicate).Count;
    public bool Exists(System.Linq.Expressions.Expression<Func<T, bool>> predicate) => Find(predicate).Count > 0;

    public T Add(T entity)
    {
        lock (Store.SyncRoot)
        {
            if (entity.Id == 0) entity.Id = Store.NextId<T>();
            items.Add(entity);
            return entity;
        }
    }

    /// <summary>Đối tượng in-memory được sửa trực tiếp; phương thức giữ để tương thích với lưu trữ thật.</summary>
    public void Update(T entity)
    {
        lock (Store.SyncRoot)
        {
            var index = items.FindIndex(x => x.Id == entity.Id);
            if (index < 0) throw new InvalidOperationException($"{typeof(T).Name} #{entity.Id} không tồn tại.");
            items[index] = entity;
        }
    }

    public bool Remove(int id)
    {
        lock (Store.SyncRoot) return items.RemoveAll(x => x.Id == id) > 0;
    }
}

public sealed class InMemoryPropertyRepository(DemoDataStore s) : InMemoryRepository<Property>(s, s.Properties), IPropertyRepository;
public sealed class InMemoryFloorRepository(DemoDataStore s) : InMemoryRepository<Floor>(s, s.Floors), IFloorRepository;
public sealed class InMemoryPropertyTariffRepository(DemoDataStore s) : InMemoryRepository<PropertyTariff>(s, s.Tariffs), IPropertyTariffRepository;
public sealed class InMemoryRoomRepository(DemoDataStore s) : InMemoryRepository<Room>(s, s.Rooms), IRoomRepository;
public sealed class InMemoryRoomPhotoRepository(DemoDataStore s) : InMemoryRepository<RoomPhoto>(s, s.RoomPhotos), IRoomPhotoRepository;
public sealed class InMemoryReservationRepository(DemoDataStore s) : InMemoryRepository<Reservation>(s, s.Reservations), IReservationRepository;
public sealed class InMemoryTenantRepository(DemoDataStore s) : InMemoryRepository<Tenant>(s, s.Tenants), ITenantRepository;
public sealed class InMemoryOccupancyRepository(DemoDataStore s) : InMemoryRepository<Occupancy>(s, s.Occupancies), IOccupancyRepository;
public sealed class InMemoryContractRepository(DemoDataStore s) : InMemoryRepository<Contract>(s, s.Contracts), IContractRepository;
public sealed class InMemoryMeterRepository(DemoDataStore s) : InMemoryRepository<UtilityMeter>(s, s.Meters), IMeterRepository;
public sealed class InMemoryReadingRepository(DemoDataStore s) : InMemoryRepository<UtilityReading>(s, s.Readings), IReadingRepository;
public sealed class InMemoryBillingPeriodRepository(DemoDataStore s) : InMemoryRepository<BillingPeriod>(s, s.BillingPeriods), IBillingPeriodRepository;
public sealed class InMemoryInvoiceRepository(DemoDataStore s) : InMemoryRepository<Invoice>(s, s.Invoices), IInvoiceRepository;
public sealed class InMemoryPaymentRepository(DemoDataStore s) : InMemoryRepository<Payment>(s, s.Payments), IPaymentRepository;
public sealed class InMemoryDepositRepository(DemoDataStore s) : InMemoryRepository<DepositTransaction>(s, s.Deposits), IDepositRepository;
public sealed class InMemoryExpenseRepository(DemoDataStore s) : InMemoryRepository<CashEntry>(s, s.CashEntries), IExpenseRepository;
public sealed class InMemoryCashCategoryRepository(DemoDataStore s) : InMemoryRepository<CashCategory>(s, s.CashCategories), ICashCategoryRepository;
public sealed class InMemoryTicketRepository(DemoDataStore s) : InMemoryRepository<MaintenanceTicket>(s, s.Tickets), ITicketRepository;
public sealed class InMemoryAssetRepository(DemoDataStore s) : InMemoryRepository<Asset>(s, s.Assets), IAssetRepository;
public sealed class InMemoryNotificationRepository(DemoDataStore s) : InMemoryRepository<Notification>(s, s.Notifications), INotificationRepository;
public sealed class InMemoryAuditRepository(DemoDataStore s) : InMemoryRepository<AuditEntry>(s, s.AuditEntries), IAuditRepository;
public sealed class InMemoryUserRepository(DemoDataStore s) : InMemoryRepository<AppUser>(s, s.Users), IUserRepository;
public sealed class InMemoryAiConversationRepository(DemoDataStore s) : InMemoryRepository<AiConversation>(s, s.AiConversations), IAiConversationRepository;

public sealed class InMemoryDataContext : IDataContext
{
    private readonly DemoDataStore _store;

    public InMemoryDataContext(DemoDataStore store)
    {
        _store = store;
        Properties = new InMemoryPropertyRepository(store);
        Floors = new InMemoryFloorRepository(store);
        Tariffs = new InMemoryPropertyTariffRepository(store);
        Rooms = new InMemoryRoomRepository(store);
        RoomPhotos = new InMemoryRoomPhotoRepository(store);
        Reservations = new InMemoryReservationRepository(store);
        Tenants = new InMemoryTenantRepository(store);
        Occupancies = new InMemoryOccupancyRepository(store);
        Contracts = new InMemoryContractRepository(store);
        Meters = new InMemoryMeterRepository(store);
        Readings = new InMemoryReadingRepository(store);
        BillingPeriods = new InMemoryBillingPeriodRepository(store);
        Invoices = new InMemoryInvoiceRepository(store);
        Payments = new InMemoryPaymentRepository(store);
        Deposits = new InMemoryDepositRepository(store);
        CashEntries = new InMemoryExpenseRepository(store);
        CashCategories = new InMemoryCashCategoryRepository(store);
        Tickets = new InMemoryTicketRepository(store);
        Assets = new InMemoryAssetRepository(store);
        Notifications = new InMemoryNotificationRepository(store);
        Audit = new InMemoryAuditRepository(store);
        Users = new InMemoryUserRepository(store);
        AiConversations = new InMemoryAiConversationRepository(store);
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

    public AppSettings Settings
    {
        get => _store.Settings;
        set => _store.Settings = value;
    }

    public Dictionary<UserRole, HashSet<Permission>> RolePermissions => _store.RolePermissions;

    public event EventHandler<DataChangedEventArgs>? Changed
    {
        add => _store.Changed += value;
        remove => _store.Changed -= value;
    }

    public void Write(Action action, params EntityKind[] changed) =>
        Write(() => { action(); return true; }, changed);

    public TResult Write<TResult>(Func<TResult> action, params EntityKind[] changed)
    {
        TResult result;
        lock (_store.SyncRoot)
        {
            result = action();
        }
        _store.NotifyChanged(changed);
        return result;
    }

    public TResult Read<TResult>(Func<TResult> query)
    {
        lock (_store.SyncRoot) return query();
    }

    public string NextCode(string prefix, BillingMonth? period = null, int width = 4) => _store.NextCode(prefix, period, width);
}
