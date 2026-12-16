using System.IO;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace SmartRent.Desktop.Services;

/// <summary>Lưu tệp do người dùng chọn vị trí (xuất CSV/báo cáo). Không tự ghi tệp khi người dùng hủy.</summary>
public interface IFileSaveService
{
    /// <returns>Đường dẫn đã lưu, hoặc null nếu người dùng hủy.</returns>
    Task<string?> SaveCsvAsync(string suggestedName, string content);

    /// <summary>Lưu tệp văn bản UTF-8 (ví dụ xuất cấu hình JSON).</summary>
    Task<string?> SaveTextAsync(string suggestedName, string filterLabel, string extension, string content);
}

public sealed class FileSaveService(ILogger<FileSaveService> logger) : IFileSaveService
{
    public async Task<string?> SaveCsvAsync(string suggestedName, string content)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Xuất tệp CSV",
            FileName = suggestedName,
            DefaultExt = ".csv",
            Filter = "Tệp CSV (*.csv)|*.csv",
            AddExtension = true,
            OverwritePrompt = true
        };
        if (dialog.ShowDialog() != true) return null;
        // UTF-8 có BOM để Excel nhận đúng tiếng Việt.
        await File.WriteAllTextAsync(dialog.FileName, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        logger.LogInformation("Đã xuất CSV: {Path}", dialog.FileName);
        return dialog.FileName;
    }

    public async Task<string?> SaveTextAsync(string suggestedName, string filterLabel, string extension, string content)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Lưu tệp", FileName = suggestedName, DefaultExt = extension, Filter = $"{filterLabel} (*{extension})|*{extension}", AddExtension = true, OverwritePrompt = true
        };
        if (dialog.ShowDialog() != true) return null;
        await File.WriteAllTextAsync(dialog.FileName, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        logger.LogInformation("Đã lưu tệp: {Path}", dialog.FileName);
        return dialog.FileName;
    }
}
