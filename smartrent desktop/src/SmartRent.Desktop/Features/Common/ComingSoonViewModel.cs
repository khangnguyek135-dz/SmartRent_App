using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Common;

/// <summary>
/// Trang cho module chưa triển khai: nói rõ trạng thái và Phase dự kiến, không giả vờ đã có chức năng.
/// </summary>
public sealed class ComingSoonViewModel : PageViewModel
{
    public ComingSoonViewModel(PageDefinition definition)
    {
        Definition = definition;
        Title = definition.Title;
        State = ViewState.Loaded;
    }

    public PageDefinition Definition { get; }
    public string PhaseText => $"Dự kiến hoàn thiện ở Phase {Definition.Phase}";
    public IReadOnlyList<string> PlannedScreens => Definition.PlannedScreens ?? [];

    /// <summary>Ngữ cảnh được yêu cầu (ví dụ mở hóa đơn #12 từ dashboard).</summary>
    public string? RequestedContext { get; private set; }

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        RequestedContext = parameter switch
        {
            null => null,
            int id => $"Đối tượng được yêu cầu: #{id}. Màn hình chi tiết sẽ mở trực tiếp đối tượng này khi module hoàn thiện.",
            string filter => $"Bộ lọc được yêu cầu: “{filter}”. Danh sách sẽ áp dụng bộ lọc này khi module hoàn thiện.",
            _ => $"Tham số: {parameter}"
        };
        OnPropertyChanged(nameof(RequestedContext));
        State = ViewState.Loaded;
        return Task.CompletedTask;
    }
}
