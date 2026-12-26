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

    private object? Master(string sql, string path = "")
    {
        using var command = new SqlCommand(sql, master) { CommandTimeout = 120 };
        command.Parameters.AddWithValue("@path", path);
        return command.ExecuteScalar();
    }

    // Khôi phục tệp sao lưu thành một database tạm rồi so số dòng với database gốc.
    internal void CheckBackup(string path)
    {
        var moves = new List<string>();
        using (var files = new SqlCommand("RESTORE FILELISTONLY FROM DISK=@path", master))
        {
            files.Parameters.AddWithValue("@path", path);
            using var reader = files.ExecuteReader();
            while (reader.Read())
                moves.Add($"MOVE N'{reader["LogicalName"]}' TO N'{reader["PhysicalName"].ToString()!.Replace(name, name + "_R")}'");
        }
        try
        {
            Master($"RESTORE DATABASE [{name}_R] FROM DISK=@path WITH CHECKSUM, {string.Join(", ", moves)}", path);
            if (Master($"SELECT COUNT(*) - (SELECT COUNT(*) FROM [{name}].dbo.rooms) FROM [{name}_R].dbo.rooms") is not 0) throw new Exception("Restored rows");
        }
        finally { Master($"DROP DATABASE IF EXISTS [{name}_R]"); }
    }

    // Tệp nằm trong thư mục của SQL Server nên nhờ chính SQL Server xóa.
    internal void DeleteBackup(string path)
    {
        Master($"EXEC master.dbo.xp_delete_file 0, @path; EXEC msdb.dbo.sp_delete_database_backuphistory N'{name}';", path);
        if (Master("DECLARE @found int; EXEC master.dbo.xp_fileexist @path, @found OUTPUT; SELECT @found;", path) is not 0)
            throw new Exception("Test backup not removed: " + path);
    }

    private object? Scalar(string sql)
    {
        using var connection = new SqlConnection(Connection);
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        return command.ExecuteScalar();
    }

    // Bỏ bảng ảnh để giống database của bản cũ. Bảng tạo lại phải giống bảng của database mới.
    internal void CheckPhotoUpgrade()
    {
        const string shape = """
            SELECT (SELECT c.name, TYPE_NAME(c.user_type_id) AS type, c.max_length, c.is_nullable FROM sys.columns c WHERE c.object_id=OBJECT_ID('dbo.room_photos') ORDER BY c.column_id FOR JSON PATH) +
                (SELECT name FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.room_photos') ORDER BY name FOR JSON PATH) +
                (SELECT name FROM sys.triggers WHERE parent_id=OBJECT_ID('dbo.room_photos') FOR JSON PATH) +
                (SELECT name FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID('dbo.room_photos') FOR JSON PATH)
            """;
        var before = Scalar(shape) as string ?? throw new Exception("Photo table missing");
        Scalar("DROP VIEW dbo.v_website_room_photos; DROP VIEW dbo.v_website_rooms; DROP TABLE dbo.room_photos;");
        new SqlStore(Connection).Initialize();
        new SqlStore(Connection).Initialize();
        if (Scalar(shape) as string != before) throw new Exception("Photo table upgrade");
    }

    internal void CheckWebsiteViews(int roomId, int coverId)
    {
        if (Scalar($"SELECT cover_photo_id FROM dbo.v_website_rooms WHERE room_id={roomId} AND photo_count=3") is not int cover || cover != coverId)
            throw new Exception("Website room view");
        if (Scalar($"SELECT COUNT(*) FROM dbo.v_website_room_photos WHERE room_id={roomId} AND content_type='image/jpeg' AND SUBSTRING(content,1,3)=0xFFD8FF AND SUBSTRING(thumbnail,1,3)=0xFFD8FF") is not 3)
            throw new Exception("Website photo view");
        if (Scalar("SELECT COUNT(*) - (SELECT COUNT(*) FROM dbo.rooms r JOIN dbo.properties p ON p.id=r.property_id WHERE r.status<>'Hidden' AND p.status='Active') FROM dbo.v_website_rooms") is not 0)
            throw new Exception("Website room rows");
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
