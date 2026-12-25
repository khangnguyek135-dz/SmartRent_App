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
        Connection = builder.ConnectionString;
    }

    internal void Initialize()
    {
        using var sp = new ServiceCollection().AddSmartRentDemo().BuildServiceProvider();
        using var sql = new SqlStore(Connection, sp.GetRequiredService<DemoDataStore>(), sp.GetRequiredService<DemoUserContext>());
        sql.Initialize(sp.GetRequiredService<DemoSeeder>());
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
        using var sp = new ServiceCollection().AddSmartRentDemo().BuildServiceProvider();
        var data = sp.GetRequiredService<DemoDataStore>();
        using var sql = new SqlStore(Connection, data, sp.GetRequiredService<DemoUserContext>());
        sql.Initialize(sp.GetRequiredService<DemoSeeder>());
        if (!data.Settings.AppearanceByUser.TryGetValue(userId, out var ui) || ui.Theme != "Dark" || ui.Language != "en-US")
            throw new Exception("Appearance lost after reopening database");
        var room = data.Rooms.Single(r => r.Id == id);
        if (room.InheritTariff || room.CustomTariff?.WaterPrice != 23456 ||
            data.Tariffs.Single(t => t.Id == TariffId).Prices.ElectricityPrice != 4321)
            throw new Exception("Tariffs lost after reopening database");
        if (UpdatedEntry is not { } entry || data.CashEntries.Single(c => c.Id == entry.Id).Amount != entry.Amount)
            throw new Exception("Cash edit lost after reopening database");
        if (room.MonthlyRent != 4200000 || !room.PriceHistory.Any(h => h.Reason == "SQL test"))
            throw new Exception("Room edit lost after reopening database");
        var context = sp.GetRequiredService<IDataContext>();
        try
        {
            context.Write(() => { room.Code = data.Rooms.First(x => x.PropertyId == room.PropertyId && x.Id != id).Code; });
            throw new Exception("Duplicate room code accepted");
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            if (context.Rooms.GetById(id)?.Code != "SMOKE-01") throw new Exception("Rollback failed");
        }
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

    public void Dispose()
    {
        using var drop = new SqlCommand($"DROP DATABASE [{name}]", master);
        try { drop.ExecuteNonQuery(); }
        finally { master.Dispose(); }
    }
}
