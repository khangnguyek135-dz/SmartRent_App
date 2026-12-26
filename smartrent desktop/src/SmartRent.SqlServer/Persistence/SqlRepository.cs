using System.Linq.Expressions;

namespace SmartRent.SqlServer;

internal class SqlRepository<T>(SqlUnit unit) : IRepository<T> where T : Entity
{
    private DbSet<T> Rows => unit.Database.Set<T>();
    public int Count => Rows.Count();
    public T? GetById(int id) => Rows.Find(id);
    public IReadOnlyList<T> GetAll() => Rows.OrderBy(x => x.Id).ToList();
    public IReadOnlyList<T> Find(Expression<Func<T, bool>> predicate) =>
        Rows.Where(predicate).OrderBy(x => x.Id).ToList();

    public async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default) =>
        await Rows.Where(predicate).OrderBy(x => x.Id).ToListAsync(ct);
    public int CountWhere(Expression<Func<T, bool>> predicate) => Rows.Count(predicate);
    public bool Exists(Expression<Func<T, bool>> predicate) => Rows.Any(predicate);

    public T Add(T entity)
    {
        if (entity.Id == 0)
            entity.Id = unit.Next("id:" + typeof(T).Name, () => Rows.Max(x => (int?)x.Id) ?? 0);
        Rows.Add(entity);
        return entity;
    }

    public void Update(T entity) => Rows.Update(entity);
    public bool Remove(int id)
    {
        if (GetById(id) is not { } row) return false;
        Rows.Remove(row);
        return true;
    }
}

internal sealed class SqlPropertyRepository(SqlUnit unit) : SqlRepository<Property>(unit), IPropertyRepository;
internal sealed class SqlFloorRepository(SqlUnit unit) : SqlRepository<Floor>(unit), IFloorRepository;
internal sealed class SqlPropertyTariffRepository(SqlUnit unit) : SqlRepository<PropertyTariff>(unit), IPropertyTariffRepository;
internal sealed class SqlRoomRepository(SqlUnit unit) : SqlRepository<Room>(unit), IRoomRepository;
internal sealed class SqlRoomPhotoRepository(SqlUnit unit) : SqlRepository<RoomPhoto>(unit), IRoomPhotoRepository;
internal sealed class SqlReservationRepository(SqlUnit unit) : SqlRepository<Reservation>(unit), IReservationRepository;
internal sealed class SqlTenantRepository(SqlUnit unit) : SqlRepository<Tenant>(unit), ITenantRepository;
internal sealed class SqlOccupancyRepository(SqlUnit unit) : SqlRepository<Occupancy>(unit), IOccupancyRepository;
internal sealed class SqlContractRepository(SqlUnit unit) : SqlRepository<Contract>(unit), IContractRepository;
internal sealed class SqlMeterRepository(SqlUnit unit) : SqlRepository<UtilityMeter>(unit), IMeterRepository;
internal sealed class SqlReadingRepository(SqlUnit unit) : SqlRepository<UtilityReading>(unit), IReadingRepository;
internal sealed class SqlBillingPeriodRepository(SqlUnit unit) : SqlRepository<BillingPeriod>(unit), IBillingPeriodRepository;
internal sealed class SqlInvoiceRepository(SqlUnit unit) : SqlRepository<Invoice>(unit), IInvoiceRepository;
internal sealed class SqlPaymentRepository(SqlUnit unit) : SqlRepository<Payment>(unit), IPaymentRepository;
internal sealed class SqlDepositRepository(SqlUnit unit) : SqlRepository<DepositTransaction>(unit), IDepositRepository;
internal sealed class SqlExpenseRepository(SqlUnit unit) : SqlRepository<CashEntry>(unit), IExpenseRepository;
internal sealed class SqlCashCategoryRepository(SqlUnit unit) : SqlRepository<CashCategory>(unit), ICashCategoryRepository;
internal sealed class SqlTicketRepository(SqlUnit unit) : SqlRepository<MaintenanceTicket>(unit), ITicketRepository;
internal sealed class SqlAssetRepository(SqlUnit unit) : SqlRepository<Asset>(unit), IAssetRepository;
internal sealed class SqlNotificationRepository(SqlUnit unit) : SqlRepository<Notification>(unit), INotificationRepository;
internal sealed class SqlAuditRepository(SqlUnit unit) : SqlRepository<AuditEntry>(unit), IAuditRepository;
internal sealed class SqlUserRepository(SqlUnit unit) : SqlRepository<AppUser>(unit), IUserRepository;
internal sealed class SqlAiConversationRepository(SqlUnit unit) : SqlRepository<AiConversation>(unit), IAiConversationRepository;
