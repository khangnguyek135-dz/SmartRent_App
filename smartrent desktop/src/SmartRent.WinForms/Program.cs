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
        var testMode = args.Contains("--sql-smoke");
        using var test = testMode ? new SqlSmoke() : null;
        var connection = test?.Connection ?? Environment.GetEnvironmentVariable("SMARTRENT_SQLSERVER") ?? SqlStore.DefaultConnection;
        var formsOnly = args.Contains("--smoke-forms");
        var memoryTest = (args.Contains("--smoke") || formsOnly) && !testMode;
        var registry = new ServiceCollection();
        if (memoryTest) registry.AddSmartRentDemo();
        else registry.AddSmartRentSql(connection);
        // Khi chạy kiểm tra chỉ dùng danh mục địa chỉ đi kèm, không gọi mạng và không ghi tệp nào.
        var addresses = memoryTest || testMode ? new AddressDirectory() : new AddressDirectory(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SmartRent", "dia-chi.json"));
        registry.AddSingleton(addresses);
        if (!memoryTest && !testMode) registry.AddSingleton<IMailSecrets>(new MailSecrets(connection));
        using var services = registry.BuildServiceProvider();
        var sql = new SqlStore(connection);
        var setup = args.Contains("--init-db");
        try
        {
            if (memoryTest) services.GetRequiredService<DemoSeeder>().Seed();
            else sql.Initialize();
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
        if (memoryTest || testMode)
        {
            Smoke.Run(services, test, formsOnly);
            return;
        }
        _ = Task.Run(() => addresses.RefreshIfOldAsync());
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
