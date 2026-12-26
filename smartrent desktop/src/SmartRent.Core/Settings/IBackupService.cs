using SmartRent.Core.Common;

namespace SmartRent.Core.Interfaces;

/// <summary>Chỉ có khi chạy với SQL Server.</summary>
public interface IBackupService
{
    /// <summary>Tạo tệp .bak trên máy cài SQL Server và trả đường dẫn. Thư mục trống nghĩa là thư mục sao lưu mặc định của SQL Server.</summary>
    Task<OperationResult<string>> RunAsync(string? folder, CancellationToken ct = default);
}
