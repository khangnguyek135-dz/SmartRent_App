using Microsoft.Data.SqlClient;

namespace SmartRent.SqlServer;

internal sealed class SqlBackup(IDataContext data, IUserContext user, IClock clock, RentalDb db)
    : RentalServiceBase(data, user, clock), IBackupService
{
    public async Task<OperationResult<string>> RunAsync(string? folder, CancellationToken ct = default)
    {
        if (Require(Permission.ManageSettings) is { } denied) return OperationResult<string>.Fail(denied.ErrorSummary);
        folder = folder?.Trim().TrimEnd('\\') ?? "";
        if (folder.Length > 0 && !Path.IsPathFullyQualified(folder + "\\"))
            return OperationResult<string>.Fail("Folder", "Nhập đường dẫn đầy đủ, ví dụ D:\\SaoLuu.");
        // Chỉ có tên tệp thì SQL Server tự đặt vào thư mục sao lưu mặc định.
        var target = folder.Length > 0 ? folder : (await db.Database
            .SqlQueryRaw<string?>("SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(4000)) AS Value").SingleAsync(ct))?.TrimEnd('\\') ?? "";
        var file = $"{db.Database.GetDbConnection().Database}_{Now:yyyyMMdd_HHmmss}.bak";
        var path = target.Length > 0 ? $"{target}\\{file}" : file;
        db.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "DECLARE @name sysname = DB_NAME(); BACKUP DATABASE @name TO DISK = @path WITH COPY_ONLY, CHECKSUM;", [new SqlParameter("@path", path)], ct);
        }
        catch (SqlException ex)
        {
            var codes = ex.Errors.Cast<SqlError>().Select(e => e.Number).ToHashSet();
            return OperationResult<string>.Fail(codes.Contains(3201)
                ? "SQL Server không ghi được vào thư mục này. Chọn thư mục có sẵn trên máy cài SQL Server mà dịch vụ SQL Server được phép ghi, hoặc để trống để dùng thư mục mặc định."
                : codes.Overlaps([262, 916]) ? "Tài khoản SQL Server đang dùng không có quyền sao lưu database." : $"Sao lưu chưa thành công: {ex.Message}");
        }
        // Sao lưu có thể lâu, người khác có thể đã đổi cài đặt trong lúc đó.
        await db.Entry(db.Set<Workspace>().Local.Single()).ReloadAsync(ct);
        Data.Write(() =>
        {
            Data.Settings.Backup.Location = folder;
            Data.Settings.Backup.LastBackupAt = Now;
            Audit("Sao lưu dữ liệu", EntityKind.Settings, null, "Sao lưu", path);
        }, EntityKind.Settings);
        return OperationResult<string>.Ok(path, $"Đã sao lưu dữ liệu vào tệp:\n{path}");
    }
}
