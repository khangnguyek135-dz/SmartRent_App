using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.MockData;

public sealed class DataChangedEventArgs(IReadOnlySet<EntityKind> kinds) : EventArgs
{
    public IReadOnlySet<EntityKind> Kinds { get; } = kinds;
    public bool Affects(params EntityKind[] kinds) => kinds.Any(Kinds.Contains);
}

/// <summary>Bộ dữ liệu làm việc của phiên. WinForms lưu thay đổi xuống SQL Server qua Commit.</summary>
public sealed class DemoDataStore
{
    private readonly Dictionary<Type, int> _ids = [];
    private readonly Dictionary<string, int> _codes = [];

    internal Action? Commit { get; set; }
    internal Action? Rollback { get; set; }
    internal Dictionary<string, int> Counters() =>
        _codes.Concat(_ids.Select(x => KeyValuePair.Create("id:" + x.Key.Name, x.Value))).ToDictionary();

    internal void RestoreCounters(Dictionary<string, int> counters)
    {
        _ids.Clear();
        _codes.Clear();
        foreach (var (key, value) in counters)
        {
            if (key.StartsWith("id:", StringComparison.Ordinal))
                _ids[typeof(Entity).Assembly.GetType(typeof(Entity).Namespace + "." + key[3..], true)!] = value;
            else _codes[key] = value;
        }
    }

    public object SyncRoot { get; } = new();
    public bool IsSeeded { get; set; }
    public DateTime SeededAt { get; set; }

    public List<Property> Properties { get; } = [];
    public List<Floor> Floors { get; } = [];
    public List<PropertyTariff> Tariffs { get; } = [];
    public List<Room> Rooms { get; } = [];
    public List<Reservation> Reservations { get; } = [];
    public List<Tenant> Tenants { get; } = [];
    public List<Occupancy> Occupancies { get; } = [];
    public List<Contract> Contracts { get; } = [];
    public List<UtilityMeter> Meters { get; } = [];
    public List<UtilityReading> Readings { get; } = [];
    public List<BillingPeriod> BillingPeriods { get; } = [];
    public List<Invoice> Invoices { get; } = [];
    public List<Payment> Payments { get; } = [];
    public List<DepositTransaction> Deposits { get; } = [];
    public List<CashEntry> CashEntries { get; } = [];
    public List<CashCategory> CashCategories { get; } = [];
    public List<MaintenanceTicket> Tickets { get; } = [];
    public List<Asset> Assets { get; } = [];
    public List<Notification> Notifications { get; } = [];
    public List<AuditEntry> AuditEntries { get; } = [];
    public List<AppUser> Users { get; } = [];
    public List<AiConversation> AiConversations { get; } = [];

    public AppSettings Settings { get; set; } = new();
    public Dictionary<UserRole, HashSet<Permission>> RolePermissions { get; set; } = [];

    public event EventHandler<DataChangedEventArgs>? Changed;

    public int NextId<T>() where T : Entity
    {
        lock (SyncRoot)
        {
            var next = _ids.GetValueOrDefault(typeof(T)) + 1;
            _ids[typeof(T)] = next;
            return next;
        }
    }

    /// <summary>Sinh mã tuần tự: NextCode("INV", 2026-10) → INV-202610-0001.</summary>
    public string NextCode(string prefix, BillingMonth? period = null, int width = 4)
    {
        lock (SyncRoot)
        {
            var key = period is null ? prefix : $"{prefix}-{period.Value.Key}";
            var next = _codes.GetValueOrDefault(key) + 1;
            _codes[key] = next;
            return $"{key}-{next.ToString().PadLeft(width, '0')}";
        }
    }

    public void NotifyChanged(params EntityKind[] kinds)
    {
        if (kinds.Length == 0) return;
        Changed?.Invoke(this, new DataChangedEventArgs(kinds.ToHashSet()));
    }
}
