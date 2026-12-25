using SmartRent.SqlServer;
using SmartRent.Core.Services;
using System.Globalization;

namespace SmartRent.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("vi-VN");
        using var services = new ServiceCollection().AddSmartRentDemo().BuildServiceProvider();
        var testMode = args.Contains("--sql-smoke");
        using var test = testMode ? new SqlSmoke() : null;
        var connection = test?.Connection ?? Environment.GetEnvironmentVariable("SMARTRENT_SQLSERVER") ?? SqlStore.DefaultConnection;
        using var sql = new SqlStore(connection, services.GetRequiredService<DemoDataStore>(),
            services.GetRequiredService<DemoUserContext>());
        var setup = args.Contains("--init-db");
        try
        {
            test?.Initialize();
            var seeder = services.GetRequiredService<DemoSeeder>();
            if (!testMode && args.Contains("--smoke")) seeder.Seed();
            else sql.Initialize(seeder);
            if (setup)
            {
                File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "schema.sql"), sql.SchemaScript());
                return;
            }
        }
        catch (Exception error)
        {
            Environment.ExitCode = 1;
            if (setup || args.Contains("--sql-smoke"))
                File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "sql-error.log"), error.ToString());
            else MessageBox.Show("Không thể mở dữ liệu SQL Server.\n" + error.GetBaseException().Message,
                "SmartRent", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        if (args.Contains("--smoke") || args.Contains("--sql-smoke"))
        {
            Smoke.Run(services, test);
            return;
        }
        while (true)
        {
            Ui.Set(new AppearanceSettings());
            using var login = new FrmDangNhap(services.GetRequiredService<IAuthService>());
            if (login.ShowDialog() != DialogResult.OK) return;
            using var main = new FrmChinh(services);
            Application.Run(main);
            services.GetRequiredService<IAuthService>().LogoutAsync().GetAwaiter().GetResult();
            if (!main.DangXuat) return;
        }
    }
}
