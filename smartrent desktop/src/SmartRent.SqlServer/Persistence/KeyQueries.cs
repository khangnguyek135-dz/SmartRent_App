using System.Text.Json;

namespace SmartRent.SqlServer;

// SQL fragments come exclusively from the feature definitions below. Filter values
// are EF parameters. Identifiers and sort expressions cannot come from user input.
internal sealed partial class SqlUnit
{
    private sealed partial class PageSql(ListQuery query, int[]? allowed, DateTime now)
    {
        private readonly List<object> values = [];
        private readonly List<string> conditions = [];
        private readonly Dictionary<string, string> columns = new(StringComparer.OrdinalIgnoreCase);
        internal string From = "", Key = "x.id", DefaultSort = "x.id";
        internal string Where => conditions.Count == 0 ? "" : " WHERE " + string.Join(" AND ", conditions);
        internal object[] Args => values.ToArray();
        internal string Order => query.SortBy != null && columns.TryGetValue(query.SortBy, out var column)
            ? column + (query.Descending ? " DESC" : " ASC") : DefaultSort;
        private string Param(object value)
        {
            values.Add(value is Enum ? value.ToString()! : value);
            return "{" + (values.Count - 1) + "}";
        }
        private void Add(string condition) => conditions.Add("(" + condition + ")");
        private void Eq(string column, object? value)
        {
            if (value != null) Add(column + "=" + Param(value));
        }
        private void Scope(int? selected, string column = "x.property_id")
        {
            Eq(column, selected);
            if (allowed != null)
                Add(column + " IN (SELECT CONVERT(int,value) FROM OPENJSON(" + Param(JsonSerializer.Serialize(allowed)) + "))");
        }
        private void Fields(string fields)
        {
            foreach (var word in TextSearch.Normalize(query.Search).Split(' ', StringSplitOptions.RemoveEmptyEntries))
                Add($"CHARINDEX({Param(word)},REPLACE(REPLACE(CONCAT_WS(N' ',{fields}),N'Đ',N'D'),N'đ',N'd') COLLATE Latin1_General_100_CI_AI)>0");
        }
        private void Sort(params (string Name, string Sql)[] items)
        {
            foreach (var (name, sql) in items) columns[name] = sql;
        }
        private void Dates(string field, DateOnly? from, DateOnly? to)
        {
            if (from.HasValue) Add(field + ">=" + Param(from.Value));
            if (to.HasValue) Add(field + "<=" + Param(to.Value));
        }
        private const string Balance = " JOIN dbo.v_invoice_balances b ON b.id=i.id ";
        private static string Debt(string key) => "(SELECT COALESCE(SUM(b.outstanding),0) FROM dbo.invoices i" + Balance + "WHERE i." + key + "=x.id)";
        private const string Location = " JOIN dbo.rooms r ON r.id=x.room_id JOIN dbo.properties p ON p.id=r.property_id JOIN dbo.tenants t ON t.id=x.tenant_id ";
        internal void Build(int warningDays)
        {
            switch (query)
            {
                case RoomQuery q: Rooms(q); break;
                case TenantQuery q: Tenants(q); break;
                case ContractQuery q: Contracts(q, warningDays); break;
                case OccupancyQuery q: Occupancies(q); break;
                case InvoiceQuery q: Invoices(q); break;
                case PaymentQuery q: Payments(q); break;
                case CashQuery q: Cash(q); break;
                case TicketQuery q: Tickets(q); break;
                case AuditQuery q: Audit(q); break;
                default: throw new NotSupportedException(query.GetType().Name);
            }
        }
    }

    public async Task<PagedResult<int>> KeysAsync(ListQuery query, int[]? allowed, DateTime now, CancellationToken ct)
    {
        var sql = new PageSql(query, allowed, now);
        sql.Build(Settings.Billing.ContractExpiringWarningDays);
        var source = " FROM " + sql.From + sql.Where;
        string countQuery = "SELECT COUNT(*) AS [Value]" + source;
        var total = await Database.Database.SqlQueryRaw<int>(countQuery, sql.Args).SingleAsync(ct);
        int size = Math.Clamp(query.PageSize, 1, 200);
        int page = Math.Clamp(query.PageIndex, 0, Math.Max(0, (total - 1) / size));
        if (total == 0) return new([], 0, page, size);
        string order = sql.Order == sql.Key ? sql.Key : sql.Order + ", " + sql.Key;
        var statement = "SELECT " + sql.Key + " AS [Value]" + source + " ORDER BY " + order +
            $" OFFSET {page * size} ROWS FETCH NEXT {size} ROWS ONLY";
        var ids = await Database.Database.SqlQueryRaw<int>(statement, sql.Args).ToListAsync(ct);
        if (query is InvoiceQuery) LoadPayments(ids.ToArray());
        return new(ids, total, page, size);
    }
}
