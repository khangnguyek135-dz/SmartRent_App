using SmartRent.Core.Common;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

public sealed record AiConversationSummary(int Id, string Title, DateTime UpdatedAt, int MessageCount, string? LastPreview);

/// <param name="Answer">Câu trả lời kèm card kết quả, gợi ý tiếp theo, nguồn dữ liệu và (nếu có) hành động đề xuất cần xác nhận.</param>
public sealed record AiReply(int ConversationId, AiMessage Question, AiMessage Answer);

/// <summary>
/// Trợ lý SmartRent AI — bản demo trả lời bằng quy tắc từ dữ liệu mẫu qua chính các service nghiệp vụ (cùng định nghĩa KPI với danh sách/báo cáo).
/// Không dùng API key, không gọi mô hình bên ngoài; hành động đề xuất luôn cần xác nhận và không thực hiện gửi email/thanh toán/xóa dữ liệu thật.
/// </summary>
public interface IAiAssistantService
{
    const int MaxMessageLength = 1000;

    bool IsEnabled { get; }
    IReadOnlyList<string> GetSuggestions();
    Task<IReadOnlyList<AiConversationSummary>> GetConversationsAsync(CancellationToken ct = default);
    Task<AiConversation?> GetConversationAsync(int id, CancellationToken ct = default);
    /// <summary>Gửi câu hỏi. conversationId null = bắt đầu hội thoại mới.</summary>
    Task<OperationResult<AiReply>> AskAsync(int? conversationId, string message, CancellationToken ct = default);
    /// <summary>Xác nhận hành động đề xuất — chỉ thực hiện thao tác an toàn trong dữ liệu demo (ví dụ ghi nhận nhắc nợ mô phỏng, lưu bản nháp).</summary>
    Task<OperationResult> ConfirmActionAsync(int conversationId, string messageId, CancellationToken ct = default);
    Task<OperationResult> DismissActionAsync(int conversationId, string messageId, CancellationToken ct = default);
    Task<OperationResult> DeleteConversationAsync(int id, CancellationToken ct = default);
}
