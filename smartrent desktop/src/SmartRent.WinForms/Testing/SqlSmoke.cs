using Microsoft.Data.SqlClient;
using SmartRent.Core.Services;
using SmartRent.SqlServer;

namespace SmartRent.WinForms;

// Never use the application's database for tests that create and delete records.
internal sealed class SqlSmoke : IDisposable
{
    private readonly string name = "SmartRent_Test_" + Guid.NewGuid().ToString("N");
    private readonly SqlConnection master;
    internal string Connection { get; }

    internal SqlSmoke()
    {
        var builder = new SqlConnectionStringBuilder(SqlStore.DefaultConnection)
            { InitialCatalog = "master", Pooling = false };
        master = new SqlConnection(builder.ConnectionString);
        master.Open();
        using var create = new SqlCommand($"CREATE DATABASE [{name}]", master);
        create.ExecuteNonQuery();
        builder.InitialCatalog = name;
        builder.Pooling = true;
        Connection = builder.ConnectionString;
    }

    internal (decimal Rent, DateTime Created, DateTime Updated)? ReadRoom(int id)
    {
        using var connection = new SqlConnection(Connection);
        connection.Open();
        using var query = new SqlCommand("SELECT monthly_rent, created_at, updated_at FROM dbo.rooms WHERE id=@id", connection);
        query.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = id;
        using var reader = query.ExecuteReader();
        return reader.Read() ? (reader.GetDecimal(0), reader.GetDateTime(1), reader.GetDateTime(2)) : null;
    }

    internal int TariffId { get; set; }
    internal CashEntryRow? UpdatedEntry { get; set; }

    internal void CheckReopen(int id, int userId)
    {
        new SqlStore(Connection).Initialize();
        using var sp = new ServiceCollection().AddSmartRentSql(Connection).BuildServiceProvider();
        using var scope = sp.CreateScope();
        var data = scope.ServiceProvider.GetRequiredService<IDataContext>();
        if (!data.Settings.AppearanceByUser.TryGetValue(userId, out var ui) || ui.Theme != "Dark" || ui.Language != "en-US")
            throw new Exception("Appearance lost after reopening database");
        var room = data.Rooms.GetById(id)!;
        if (room.InheritTariff || room.CustomTariff?.WaterPrice != 23456 ||
            data.Tariffs.GetById(TariffId)!.Prices.ElectricityPrice != 4321)
            throw new Exception("Tariffs lost after reopening database");
        if (UpdatedEntry is not { } entry || data.CashEntries.GetById(entry.Id)!.Amount != entry.Amount)
            throw new Exception("Cash edit lost after reopening database");
        if (room.MonthlyRent != 4200000 || !room.PriceHistory.Any(h => h.Reason == "SQL test"))
            throw new Exception("Room edit lost after reopening database");
        using (var competing = sp.CreateScope())
        {
            var stale = competing.ServiceProvider.GetRequiredService<IDataContext>();
            var old = stale.Rooms.GetById(id)!;
            data.Write(() => { room.Note = "First editor"; });
            try
            {
                stale.Write(() => { old.Note = "Second editor"; });
                throw new Exception("Stale write accepted");
            }
            catch (InvalidOperationException ex) when (ex.InnerException is Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
            {
                using var verify = sp.CreateScope();
                if (verify.ServiceProvider.GetRequiredService<IDataContext>().Rooms.GetById(id)?.Note != "First editor")
                    throw new Exception("Concurrent update overwritten");
            }
        }
        var context = data;
        try
        {
            context.Write(() => { room.Code = data.Rooms.Find(x => x.PropertyId == room.PropertyId && x.Id != id).First().Code; });
            throw new Exception("Duplicate room code accepted");
        }
        catch (InvalidOperationException ex) when (ex.InnerException is Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            using var fresh = sp.CreateScope();
            if (fresh.ServiceProvider.GetRequiredService<IDataContext>().Rooms.GetById(id)?.Code != "SMOKE-01") throw new Exception("Rollback failed");
        }
    }

    internal async Task CheckQueriesAsync(IServiceProvider services)
    {
        if (services.GetService<DemoDataStore>() != null) throw new Exception("Demo store registered in SQL mode");
        var rooms = services.GetRequiredService<IRoomService>();
        var room = (await rooms.GetListAsync(new(PageSize: 1))).Items.Single();
        using var connection = new SqlConnection(Connection);
        await connection.OpenAsync();
        using var update = new SqlCommand("UPDATE dbo.rooms SET name=N'Phòng Đặc Biệt' WHERE id=@id", connection);
        update.Parameters.AddWithValue("@id", room.Id);
        await update.ExecuteNonQueryAsync();
        var found = await rooms.GetListAsync(new(Search: "phong dac biet", PropertyId: room.PropertyId));
        if (found.TotalCount != 1 || found.Items.Single().Id != room.Id) throw new Exception("External update or accent search failed");
        if ((await rooms.GetListAsync(new(Search: "' OR 1=1 --"))).Items.Any()) throw new Exception("Literal search failed");
        var invoices = services.GetRequiredService<IInvoiceService>();
        var counts = await invoices.GetCountsAsync(null, null);
        var month = BillingMonth.FromDate(DateTime.Today);
        var report = await services.GetRequiredService<IReportService>().GetAsync(month.AddMonths(-11), month, null);
        var dashboard = await services.GetRequiredService<IDashboardService>().GetAsync(
            new(null, PeriodMode.Month, month, month.Year, month.FirstDay, month.LastDay));
        if (report.Months[^1].Revenue != dashboard.Revenue || report.Outstanding != dashboard.Outstanding ||
            dashboard.RevenueTrend.Sum(m => m.Primary) != report.Revenue)
            throw new Exception("SQL financial aggregates disagree");
        var results = await services.GetRequiredService<ISearchService>().SearchAsync("dac biet");
        if (!results.Any()) throw new Exception("Global SQL search failed");
        var billing = await services.GetRequiredService<IBillingService>().GetPeriodAsync(month, null, "zz-no-match");
        var utilities = await services.GetRequiredService<IUtilityService>().GetPeriodAsync(month, null, "zz-no-match");
        if (billing.Count + utilities.Count != 0) throw new Exception("Period SQL search failed");
        var settings = services.GetRequiredService<ISettingsService>();
        var config = settings.GetCopy();
        config.General.WorkspaceName = "Smoke test";
        if (!(await settings.SaveSectionAsync(SettingsSection.General, config)).Success ||
            settings.GetCopy().General.WorkspaceName != "Smoke test") throw new Exception("SQL settings write");
    }

    internal async Task CheckPaymentAsync(IServiceProvider services)
    {
        var invoices = services.GetRequiredService<IInvoiceService>();
        var payments = services.GetRequiredService<IPaymentService>();
        var invoice = (await invoices.GetListAsync(new InvoiceQuery(PageSize: 200))).Items.First(r => r.Outstanding > 0);
        var input = new PaymentInput(invoice.TenantId, invoice.Outstanding, PaymentMethod.Cash, DateTime.Now,
            null, "SQL test", [new(invoice.Id, invoice.Outstanding)], Guid.NewGuid().ToString("N"), true);
        var result = await payments.RecordAsync(input);
        if (!result.Success) throw new Exception(result.ErrorSummary);
        using var connection = new SqlConnection(Connection);
        connection.Open();
        using var query = new SqlCommand("SELECT outstanding FROM dbo.v_invoice_balances WHERE id=@id", connection);
        query.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = invoice.Id;
        if (query.ExecuteScalar() is not decimal balance || balance != 0) throw new Exception("Payment balance not saved");
    }

    // Bỏ các cột tài khoản để giống database của bản cũ, rồi mở lại.
    internal void CheckAuthUpgrade()
    {
        using var connection = new SqlConnection(Connection);
        connection.Open();
        object? Run(string sql) { using var command = new SqlCommand(sql, connection); return command.ExecuteScalar(); }
        const string columns = "'password_hash','password_changed_at','failed_login_attempts','locked_until','password_reset_code','password_reset_expires_at'";
        const string count = "SELECT COUNT(*) FROM sys.columns WHERE object_id=OBJECT_ID('dbo.users') AND name IN (" + columns + ")";
        var users = Run("SELECT COUNT(*) FROM dbo.users");
        Run($"""
            DECLARE @sql nvarchar(max)=N'';
            SELECT @sql += N'ALTER TABLE dbo.users DROP CONSTRAINT ' + QUOTENAME(d.name) + N';'
            FROM sys.default_constraints d JOIN sys.columns c ON c.object_id=d.parent_object_id AND c.column_id=d.parent_column_id
            WHERE d.parent_object_id=OBJECT_ID('dbo.users') AND c.name IN ({columns});
            SELECT @sql += N'ALTER TABLE dbo.users DROP COLUMN ' + QUOTENAME(name) + N';'
            FROM sys.columns WHERE object_id=OBJECT_ID('dbo.users') AND name IN ({columns});
            EXEC sp_executesql @sql;
            """);
        if (Run(count) is not 0) throw new Exception("Account columns not removed");
        new SqlStore(Connection).Initialize();
        new SqlStore(Connection).Initialize();
        if (Run(count) is not 6 || !Equals(Run("SELECT COUNT(*) FROM dbo.users"), users)) throw new Exception("Database upgrade");
        using var sp = new ServiceCollection().AddSmartRentSql(Connection).BuildServiceProvider();
        var auth = sp.GetRequiredService<IAuthService>();
        if (!auth.LoginAsync(auth.GetDemoAccounts()[0].Email, DemoSeeder.DemoPassword).GetAwaiter().GetResult().Success)
            throw new Exception("Sign in after upgrade");
    }

    public void Dispose()
    {
        using var pool = new SqlConnection(Connection);
        SqlConnection.ClearPool(pool);
        using var drop = new SqlCommand($"DROP DATABASE [{name}]", master);
        try { drop.ExecuteNonQuery(); }
        finally { master.Dispose(); }
    }
}
