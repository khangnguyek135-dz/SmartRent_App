using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

/// <summary>
/// Truy vấn theo biểu thức, EF dịch điều kiện sang SQL. GetAll chỉ dành cho dữ liệu demo và kiểm thử.
/// </summary>
public interface IRepository<T> where T : Entity
{
    int Count { get; }
    IReadOnlyList<T> GetAll();
    T? GetById(int id);
    IReadOnlyList<T> Find(System.Linq.Expressions.Expression<Func<T, bool>> predicate);
    Task<IReadOnlyList<T>> FindAsync(System.Linq.Expressions.Expression<Func<T, bool>> predicate,
        CancellationToken ct = default);
    int CountWhere(System.Linq.Expressions.Expression<Func<T, bool>> predicate);
    bool Exists(System.Linq.Expressions.Expression<Func<T, bool>> predicate);
    T Add(T entity);
    void Update(T entity);
    bool Remove(int id);
}

public interface IPropertyRepository : IRepository<Property>;
public interface IFloorRepository : IRepository<Floor>;
public interface IPropertyTariffRepository : IRepository<PropertyTariff>;
public interface IRoomRepository : IRepository<Room>;
public interface IRoomPhotoRepository : IRepository<RoomPhoto>;
public interface IReservationRepository : IRepository<Reservation>;
public interface ITenantRepository : IRepository<Tenant>;
public interface IOccupancyRepository : IRepository<Occupancy>;
public interface IContractRepository : IRepository<Contract>;
public interface IMeterRepository : IRepository<UtilityMeter>;
public interface IReadingRepository : IRepository<UtilityReading>;
public interface IBillingPeriodRepository : IRepository<BillingPeriod>;
public interface IInvoiceRepository : IRepository<Invoice>;
public interface IPaymentRepository : IRepository<Payment>;
public interface IDepositRepository : IRepository<DepositTransaction>;
/// <summary>Sổ thu chi vận hành (khoản chi và khoản thu khác).</summary>
public interface IExpenseRepository : IRepository<CashEntry>;
public interface ICashCategoryRepository : IRepository<CashCategory>;
public interface ITicketRepository : IRepository<MaintenanceTicket>;
public interface IAssetRepository : IRepository<Asset>;
public interface INotificationRepository : IRepository<Notification>;
public interface IAuditRepository : IRepository<AuditEntry>;
public interface IUserRepository : IRepository<AppUser>;
public interface IAiConversationRepository : IRepository<AiConversation>;

/// <summary>
/// Đơn vị công việc cho một lần gọi service. Write lưu nghiệp vụ và nhật ký trong cùng giao dịch.
/// </summary>
public interface IDataContext
{
    IPropertyRepository Properties { get; }
    IFloorRepository Floors { get; }
    IPropertyTariffRepository Tariffs { get; }
    IRoomRepository Rooms { get; }
    IRoomPhotoRepository RoomPhotos { get; }
    IReservationRepository Reservations { get; }
    ITenantRepository Tenants { get; }
    IOccupancyRepository Occupancies { get; }
    IContractRepository Contracts { get; }
    IMeterRepository Meters { get; }
    IReadingRepository Readings { get; }
    IBillingPeriodRepository BillingPeriods { get; }
    IInvoiceRepository Invoices { get; }
    IPaymentRepository Payments { get; }
    IDepositRepository Deposits { get; }
    IExpenseRepository CashEntries { get; }
    ICashCategoryRepository CashCategories { get; }
    ITicketRepository Tickets { get; }
    IAssetRepository Assets { get; }
    INotificationRepository Notifications { get; }
    IAuditRepository Audit { get; }
    IUserRepository Users { get; }
    IAiConversationRepository AiConversations { get; }

    AppSettings Settings { get; set; }
    Dictionary<UserRole, HashSet<Permission>> RolePermissions { get; }

    /// <summary>Thực hiện thao tác ghi nguyên tử rồi phát sự kiện thay đổi.</summary>
    void Write(Action action, params EntityKind[] changed);
    TResult Write<TResult>(Func<TResult> action, params EntityKind[] changed);
    TResult Read<TResult>(Func<TResult> query);
    string NextCode(string prefix, BillingMonth? period = null, int width = 4);

    event EventHandler<DataChangedEventArgs>? Changed;
}
