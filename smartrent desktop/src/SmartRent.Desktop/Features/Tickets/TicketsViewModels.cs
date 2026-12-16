using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Components.Forms;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Tickets;

public sealed record PriorityOption(TicketPriority? Value, string Label);

/// <summary>
/// Ticket &amp; bảo trì: inbox ưu tiên ticket quá SLA/ưu tiên cao, pill trạng thái = KPI, lọc cơ sở/ưu tiên/người xử lý, tìm kiếm, phân trang.
/// </summary>
public sealed partial class TicketsViewModel : ListPageViewModel<TicketRow>
{
    private readonly ITicketService _tickets;
    private readonly ILookupService _lookup;
    private readonly IOccupancyService _occupancy;
    private readonly ITenantService _tenants;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IUserContext _user;
    private bool _suppress;

    public TicketsViewModel(ITicketService tickets, ILookupService lookup, IOccupancyService occupancy, ITenantService tenants, INavigationService navigation,
        IDialogService dialogs, IToastService toast, IUserContext user, ILogger<TicketsViewModel> logger)
    {
        _tickets = tickets;
        _lookup = lookup;
        _occupancy = occupancy;
        _tenants = tenants;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _user = user;
        Logger = logger;
        Title = "Ticket & Bảo trì";
        SelectedPriority = Priorities[0];
    }

    public ObservableCollection<LookupItem> Properties { get; } = [];
    public ObservableCollection<LookupItem> Assignees { get; } = [];
    public IReadOnlyList<PriorityOption> Priorities { get; } =
        [new(null, "Mọi mức ưu tiên"), .. Enum.GetValues<TicketPriority>().Reverse().Select(p => new PriorityOption(p, StatusMapper.Map(p).Label))];
    public bool CanManage => _user.Can(Permission.ManageTickets);

    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial LookupItem? SelectedAssignee { get; set; }
    [ObservableProperty] public partial PriorityOption SelectedPriority { get; set; }
    [ObservableProperty] public partial string Filter { get; set; } = "open";
    [ObservableProperty] public partial TicketCounts? Counts { get; set; }

    public string AverageResolveText => Counts?.AverageResolveHours is { } h ? h >= 24 ? $"{h / 24:0.#} ngày" : $"{h:0.#} giờ" : "—";

    protected override EntityKind[] WatchedKinds => [EntityKind.Ticket, EntityKind.CashEntry];
    protected override bool HasActiveFilters => base.HasActiveFilters || SelectedProperty?.Id > 0 || SelectedAssignee?.Id > 0 || SelectedPriority.Value is not null || Filter != "open";

    partial void OnSelectedPropertyChanged(LookupItem? value) { if (!_suppress) FilterChanged(); }
    partial void OnSelectedAssigneeChanged(LookupItem? value) { if (!_suppress) FilterChanged(); }
    partial void OnSelectedPriorityChanged(PriorityOption value) { if (!_suppress) FilterChanged(); }
    partial void OnFilterChanged(string value) { if (!_suppress) FilterChanged(); }

    protected override void ApplyParameter(object? parameter, bool isBack)
    {
        if (Properties.Count == 0)
        {
            _suppress = true;
            Properties.Add(new LookupItem(0, "Tất cả cơ sở"));
            foreach (var p in _lookup.GetProperties()) Properties.Add(p);
            SelectedProperty = Properties[0];
            Assignees.Add(new LookupItem(0, "Mọi người xử lý"));
            foreach (var a in _tickets.GetAssignees(null)) Assignees.Add(a);
            SelectedAssignee = Assignees[0];
            _suppress = false;
        }
        if (isBack || parameter is not string filter) return;
        _suppress = true;
        Filter = filter switch { "new" => "New", "urgent" or "overdue" => "breached", _ => filter };
        _suppress = false;
        Paging.Reset();
    }

    protected override void ResetFilters()
    {
        _suppress = true;
        SelectedProperty = Properties.FirstOrDefault();
        SelectedAssignee = Assignees.FirstOrDefault();
        SelectedPriority = Priorities[0];
        Filter = "open";
        _suppress = false;
    }

    protected override Task<PagedResult<TicketRow>> QueryAsync(CancellationToken ct) =>
        _tickets.GetListAsync(new TicketQuery(SearchText, SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null, Filter, SelectedPriority.Value, null,
            SelectedAssignee?.Id is > 0 ? SelectedAssignee.Id : null, null, Paging.PageIndex, Paging.PageSize, SortBy, SortDescending), ct);

    protected override async Task OnLoadedAsync(CancellationToken ct)
    {
        Counts = await _tickets.GetCountsAsync(SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null, ct);
        OnPropertyChanged(nameof(AverageResolveText));
    }

    [RelayCommand] private void SetFilter(string? filter) => Filter = filter ?? "open";
    [RelayCommand] private Task OpenAsync(TicketRow? row) => row is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.TicketDetail, row.Id);

    [RelayCommand]
    private async Task NewTicketAsync()
    {
        var dialog = new TicketEditorDialogViewModel(_tickets, _lookup, _occupancy, _tenants, null, SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null);
        if (!await _dialogs.ShowAsync<bool>(dialog) || dialog.CreatedId is not { } id) return;
        _toast.Success("Đã tạo ticket");
        await _navigation.NavigateAsync(PageKey.TicketDetail, id);
    }
}

public sealed record ConversationItem(TicketMessage Message)
{
    public bool IsMine => !Message.FromTenant && !Message.IsInternalNote;
    public bool IsTenant => Message.FromTenant;
    public bool IsNote => Message.IsInternalNote;
}

/// <summary>
/// Chi tiết ticket: hội thoại (phản hồi khách — mô phỏng, ghi chú nội bộ), trạng thái theo ma trận, phân công, SLA, mở lại có lý do,
/// chi phí sửa chữa → một khoản chi liên kết trong Thu chi; tài sản trong phòng; dòng sự kiện.
/// </summary>
public sealed partial class TicketDetailViewModel : PageViewModel, ITransientPage, IRecipient<DataChangedMessage>
{
    private readonly ITicketService _tickets;
    private readonly ILookupService _lookup;
    private readonly IOccupancyService _occupancy;
    private readonly ITenantService _tenants;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IClock _clock;
    private bool _syncing;
    private int _id;

    public TicketDetailViewModel(ITicketService tickets, ILookupService lookup, IOccupancyService occupancy, ITenantService tenants, INavigationService navigation,
        IDialogService dialogs, IToastService toast, IClock clock, ILogger<TicketDetailViewModel> logger)
    {
        _tickets = tickets;
        _lookup = lookup;
        _occupancy = occupancy;
        _tenants = tenants;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _clock = clock;
        Logger = logger;
        Title = "Chi tiết ticket";
        WeakReferenceMessenger.Default.Register(this);
    }

    [ObservableProperty] public partial TicketDetail? Detail { get; set; }
    [ObservableProperty] public partial string ReplyText { get; set; } = string.Empty;
    [ObservableProperty] public partial bool ReplyIsInternal { get; set; }
    [ObservableProperty] public partial bool ShowInternalNotes { get; set; } = true;
    [ObservableProperty] public partial LookupItem? SelectedAssignee { get; set; }
    [ObservableProperty] public partial bool IsSending { get; set; }

    public ObservableCollection<ConversationItem> Conversation { get; } = [];
    public ObservableCollection<LookupItem> Assignees { get; } = [];
    public ObservableCollection<StatusAction> StatusActions { get; } = [];
    public IReadOnlyList<TicketEvent> Events => Detail?.Ticket.Events.OrderByDescending(e => e.At).ToList() ?? [];
    public bool IsOpen => Detail is not null && SlaRules.IsOpen(Detail.Ticket.Status);

    partial void OnShowInternalNotesChanged(bool value) => BuildConversation();

    partial void OnSelectedAssigneeChanged(LookupItem? value)
    {
        if (_syncing || Detail is null || value is null) return;
        var target = value.Id > 0 ? value.Id : (int?)null;
        if (target == Detail.Ticket.AssigneeUserId) return;
        _ = AssignAsync(target);
    }

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        if (parameter is int id) _id = id;
        return ReloadAsync();
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        var detail = await _tickets.GetDetailAsync(_id, ct);
        ct.ThrowIfCancellationRequested();
        if (detail is null)
        {
            ErrorMessage = "Không tìm thấy ticket hoặc ngoài phạm vi được phân quyền.";
            State = ViewState.Error;
            return;
        }
        Detail = detail;
        Title = detail.Ticket.Code;
        Subtitle = $"{detail.Row.Location} · {detail.Ticket.ReporterName} · {DateFormats.DateTime(detail.Ticket.ReportedAt)}";
        _syncing = true;
        Assignees.Clear();
        Assignees.Add(new LookupItem(0, "Chưa phân công"));
        foreach (var a in _tickets.GetAssignees(detail.Ticket.PropertyId)) Assignees.Add(a);
        SelectedAssignee = Assignees.FirstOrDefault(a => a.Id == (detail.Ticket.AssigneeUserId ?? 0)) ?? Assignees[0];
        _syncing = false;
        StatusActions.Clear();
        foreach (var s in detail.NextStatuses) StatusActions.Add(new StatusAction(s, ActionLabel(s), s is TicketStatus.Cancelled ? StatusTone.Danger : s is TicketStatus.Resolved ? StatusTone.Success : StatusTone.Primary));
        BuildConversation();
        OnPropertyChanged(nameof(Events));
        OnPropertyChanged(nameof(IsOpen));
        State = ViewState.Loaded;
    }

    private static string ActionLabel(TicketStatus s) => s switch
    {
        TicketStatus.Acknowledged => "Tiếp nhận",
        TicketStatus.InProgress => "Bắt đầu xử lý",
        TicketStatus.AwaitingParts => "Chờ vật tư",
        TicketStatus.Resolved => "Hoàn tất",
        TicketStatus.Closed => "Đóng ticket",
        TicketStatus.Cancelled => "Hủy ticket",
        _ => StatusMapper.Map(s).Label
    };

    private void BuildConversation()
    {
        Conversation.Clear();
        if (Detail is null) return;
        foreach (var m in Detail.Ticket.Messages.OrderBy(m => m.At).Where(m => ShowInternalNotes || !m.IsInternalNote)) Conversation.Add(new ConversationItem(m));
    }

    public void Receive(DataChangedMessage message)
    {
        if (HasLoadedOnce && ReferenceEquals(_navigation.Current, this) && message.Affects(EntityKind.Ticket, EntityKind.CashEntry)) _ = ReloadAsync();
    }

    private async Task AssignAsync(int? userId)
    {
        var result = await _tickets.AssignAsync(_id, userId);
        if (result.Success) _toast.Success(result.Message ?? "Đã phân công");
        else _toast.Error("Không phân công được", result.Message);
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task ChangeStatusAsync(StatusAction? action)
    {
        if (action is null || Detail is null) return;
        string? note = null;
        switch (action.Status)
        {
            case TicketStatus.Resolved:
                var resolved = await _dialogs.ConfirmWithReasonAsync("Hoàn tất ticket", "Ghi kết quả xử lý để khách và người quản lý theo dõi.", "Hoàn tất", DialogTone.Primary,
                    Detail.CanRecordCost && Detail.Ticket.ActualCost is null ? "Có chi phí sửa chữa? Ghi ở “Ghi chi phí” để vào Thu chi." : null, "Ví dụ: đã thay vòi nước mới, kiểm tra không rò rỉ");
                if (!resolved.Confirmed) return;
                note = resolved.Reason;
                break;
            case TicketStatus.Cancelled:
                var cancelled = await _dialogs.ConfirmWithReasonAsync($"Hủy ticket {Detail.Ticket.Code}", "Ticket chuyển sang Đã hủy; có thể mở lại khi cần.", "Hủy ticket", DialogTone.Danger,
                    null, "Ví dụ: khách đã tự xử lý");
                if (!cancelled.Confirmed) return;
                note = cancelled.Reason;
                break;
            case TicketStatus.Closed:
                if (!await _dialogs.ConfirmAsync("Đóng ticket", "Xác nhận khách đã hài lòng với kết quả xử lý. Ticket đã đóng vẫn có thể mở lại.", "Đóng ticket")) return;
                break;
        }
        var result = await _tickets.ChangeStatusAsync(_id, action.Status, note);
        if (result.Success) _toast.Success(result.Message ?? "Đã cập nhật trạng thái");
        else _toast.Warning("Chưa đổi được trạng thái", result.Message ?? result.ErrorSummary);
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task SendAsync()
    {
        if (string.IsNullOrWhiteSpace(ReplyText) || IsSending) return;
        IsSending = true;
        try
        {
            var result = await _tickets.AddMessageAsync(_id, ReplyText, ReplyIsInternal);
            if (!result.Success)
            {
                _toast.Error("Không gửi được", result.Message ?? result.ErrorSummary);
                return;
            }
            if (ReplyIsInternal) _toast.Success(result.Message ?? "Đã thêm ghi chú");
            else _toast.Info("Đã lưu phản hồi", result.Message);
            ReplyText = string.Empty;
            await ReloadAsync();
        }
        finally
        {
            IsSending = false;
        }
    }

    [RelayCommand]
    private async Task ReopenAsync()
    {
        if (Detail is null) return;
        var confirm = await _dialogs.ConfirmWithReasonAsync($"Mở lại {Detail.Ticket.Code}", "Ticket quay lại trạng thái xử lý; SLA được tính lại từ thời điểm mở lại.", "Mở lại",
            DialogTone.Warning, null, "Ví dụ: khách báo lỗi tái diễn");
        if (!confirm.Confirmed) return;
        var result = await _tickets.ReopenAsync(_id, confirm.Reason!);
        if (result.Success) _toast.Success(result.Message ?? "Đã mở lại");
        else _toast.Error("Không mở lại được", result.Message ?? result.ErrorSummary);
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task EditAsync()
    {
        if (Detail is null) return;
        if (await _dialogs.ShowAsync<bool>(new TicketEditorDialogViewModel(_tickets, _lookup, _occupancy, _tenants, Detail.Ticket, null)))
        {
            _toast.Success("Đã cập nhật ticket");
            await ReloadAsync();
        }
    }

    [RelayCommand]
    private async Task RecordCostAsync()
    {
        if (Detail is null) return;
        var dialog = new TicketCostDialogViewModel(_tickets, Detail.Ticket, _clock.Today);
        if (await _dialogs.ShowAsync<bool>(dialog))
        {
            _toast.Success("Đã ghi chi phí", dialog.ResultMessage);
            await ReloadAsync();
        }
    }

    [RelayCommand] private Task OpenRoomAsync() => Detail?.Ticket.RoomId is { } id ? _navigation.NavigateAsync(PageKey.RoomDetail, id) : Task.CompletedTask;
    [RelayCommand] private Task OpenReporterAsync() => Detail?.ReporterTenantId is { } id ? _navigation.NavigateAsync(PageKey.TenantDetail, id) : Task.CompletedTask;
    [RelayCommand] private Task OpenExpenseAsync() => _navigation.NavigateAsync(PageKey.Finance, "Expense");
    [RelayCommand] private Task OpenAssetAsync(AssetRow? row) => row is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.AssetDetail, row.Id);

    public override void Dispose()
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        base.Dispose();
    }
}

public sealed record StatusAction(TicketStatus Status, string Label, StatusTone Tone);

/// <summary>Tạo/sửa ticket. Tiêu đề gợi ý loại & mức ưu tiên (“mất nước” → Nước/ống, Khẩn cấp) cho đến khi người dùng tự chọn.</summary>
public sealed partial class TicketEditorDialogViewModel : DialogViewModel
{
    private readonly ITicketService _tickets;
    private readonly IOccupancyService _occupancy;
    private readonly MaintenanceTicket? _existing;
    private bool _categoryTouched;
    private bool _priorityTouched;
    private bool _applying;

    public TicketEditorDialogViewModel(ITicketService tickets, ILookupService lookup, IOccupancyService occupancy, ITenantService tenants, MaintenanceTicket? existing, int? propertyId)
    {
        _tickets = tickets;
        _occupancy = occupancy;
        _existing = existing;
        Title = existing is null ? "Tạo ticket" : $"Sửa ticket {existing.Code}";
        Subtitle = existing is null ? "Ghi nhận sự cố/yêu cầu bảo trì; khách báo qua điện thoại có thể chọn khách báo." : "Đổi mức ưu tiên sẽ tính lại hạn SLA từ thời điểm tiếp nhận.";
        foreach (var p in lookup.GetProperties()) PropertyOptions.Add(p);
        ReporterOptions.Add(new LookupItem(0, "Nhân viên ghi nhận"));
        foreach (var t in tenants.GetTenantLookup()) ReporterOptions.Add(t);
        _applying = true;
        if (existing is not null)
        {
            TicketTitle = existing.Title;
            Description = existing.Description;
            Category = Categories.First(c => c.Value == existing.Category);
            Priority = Priorities.First(p => p.Value == existing.Priority);
            SelectedProperty = PropertyOptions.FirstOrDefault(p => p.Id == existing.PropertyId);
            LoadRooms();
            Room = RoomOptions.FirstOrDefault(r => r.Id == existing.RoomId);
            Reporter = ReporterOptions.FirstOrDefault(r => r.Id == (existing.ReporterTenantId ?? 0)) ?? ReporterOptions[0];
            EstimatedCost = existing.EstimatedCost;
            _categoryTouched = _priorityTouched = true;
        }
        else
        {
            Category = Categories.First(c => c.Value == TicketCategory.Other);
            Priority = Priorities.First(p => p.Value == TicketPriority.Normal);
            SelectedProperty = PropertyOptions.FirstOrDefault(p => p.Id == propertyId) ?? PropertyOptions.FirstOrDefault();
            LoadRooms();
            Reporter = ReporterOptions[0];
            LoadAssignees();
            Assignee = AssigneeOptions[0];
        }
        _applying = false;
    }

    public override DialogSize Size => DialogSize.Large;
    public bool IsNew => _existing is null;
    public int? CreatedId { get; private set; }
    public IReadOnlyList<EnumOption<TicketCategory>> Categories => EnumOptions.TicketCategories;
    public IReadOnlyList<EnumOption<TicketPriority>> Priorities => EnumOptions.TicketPriorities;
    public ObservableCollection<LookupItem> PropertyOptions { get; } = [];
    public ObservableCollection<RoomOption> RoomOptions { get; } = [];
    public ObservableCollection<LookupItem> ReporterOptions { get; } = [];
    public ObservableCollection<LookupItem> AssigneeOptions { get; } = [];

    [ObservableProperty] public partial string TicketTitle { get; set; } = string.Empty;
    [ObservableProperty] public partial string Description { get; set; } = string.Empty;
    [ObservableProperty] public partial EnumOption<TicketCategory>? Category { get; set; }
    [ObservableProperty] public partial EnumOption<TicketPriority>? Priority { get; set; }
    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial RoomOption? Room { get; set; }
    [ObservableProperty] public partial LookupItem? Reporter { get; set; }
    [ObservableProperty] public partial LookupItem? Assignee { get; set; }
    [ObservableProperty] public partial decimal? EstimatedCost { get; set; }
    [ObservableProperty] public partial string? SuggestionText { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }

    public string SlaText => Priority is null ? string.Empty : $"Hạn SLA: {Describe(SlaRules.For(Priority.Value))} kể từ lúc tiếp nhận";

    private static string Describe(TimeSpan span) => span.TotalHours >= 24 ? $"{span.TotalDays:0.#} ngày" : $"{span.TotalHours:0} giờ";

    partial void OnTicketTitleChanged(string value) => ApplySuggestion();
    partial void OnDescriptionChanged(string value) => ApplySuggestion();
    partial void OnCategoryChanged(EnumOption<TicketCategory>? value) { if (!_applying) _categoryTouched = true; }

    partial void OnPriorityChanged(EnumOption<TicketPriority>? value)
    {
        if (!_applying) _priorityTouched = true;
        OnPropertyChanged(nameof(SlaText));
    }

    partial void OnSelectedPropertyChanged(LookupItem? value)
    {
        if (_applying) return;
        LoadRooms();
        Room = null;
        LoadAssignees();
        Assignee = AssigneeOptions.FirstOrDefault();
    }

    private void LoadRooms()
    {
        RoomOptions.Clear();
        if (SelectedProperty is not null) foreach (var r in _occupancy.GetRoomOptions(SelectedProperty.Id)) RoomOptions.Add(r);
    }

    /// <summary>Điền sẵn khi tạo ticket từ tài sản/phòng.</summary>
    public void Prefill(string title, string description, int? roomId)
    {
        _applying = true;
        TicketTitle = title;
        Description = description;
        Room = RoomOptions.FirstOrDefault(r => r.Id == roomId);
        _applying = false;
        ApplySuggestion();
    }

    private void LoadAssignees()
    {
        AssigneeOptions.Clear();
        AssigneeOptions.Add(new LookupItem(0, "Chưa phân công"));
        foreach (var a in _tickets.GetAssignees(SelectedProperty?.Id)) AssigneeOptions.Add(a);
    }

    private void ApplySuggestion()
    {
        if (_applying || string.IsNullOrWhiteSpace(TicketTitle)) return;
        var (category, priority) = _tickets.Suggest(TicketTitle, Description);
        _applying = true;
        if (!_categoryTouched) Category = Categories.First(c => c.Value == category);
        if (!_priorityTouched) Priority = Priorities.First(p => p.Value == priority);
        _applying = false;
        SuggestionText = $"Gợi ý: {Labels.Of(category)} · {StatusMapper.Map(priority).Label}";
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        SetError(nameof(TicketTitle), Validators.Text(TicketTitle, "tiêu đề", 120) ?? (TicketTitle.Trim().Length < 5 ? "Tiêu đề ít nhất 5 ký tự." : null));
        SetError(nameof(Description), Validators.Text(Description, "mô tả", 2000));
        SetError(nameof(SelectedProperty), SelectedProperty is null ? "Vui lòng chọn cơ sở." : null);
        if (HasErrors) return;
        IsBusy = true;
        try
        {
            var input = new TicketInput(TicketTitle.Trim(), Description.Trim(), Category!.Value, Priority!.Value, SelectedProperty!.Id, Room?.Id,
                Reporter?.Id is > 0 ? Reporter.Id : null, Assignee?.Id is > 0 ? Assignee.Id : null, EstimatedCost);
            if (_existing is null)
            {
                var result = await _tickets.CreateAsync(input);
                if (!result.Success) { GeneralError = MapErrors(result); return; }
                CreatedId = result.Value;
            }
            else
            {
                var result = await _tickets.UpdateAsync(_existing.Id, input);
                if (!result.Success) { GeneralError = MapErrors(result); return; }
            }
            Close(true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private string? MapErrors(OperationResult result)
    {
        string? general = null;
        foreach (var e in result.Errors)
        {
            var field = e.Field switch { "Title" => nameof(TicketTitle), "PropertyId" => nameof(SelectedProperty), "RoomId" => nameof(Room), "AssigneeId" => nameof(Assignee), _ => e.Field };
            if (string.IsNullOrEmpty(field)) general ??= e.Message; else SetError(field, e.Message);
        }
        return general ?? (result.Errors.Count == 0 ? result.Message : FirstError);
    }
}

/// <summary>Ghi chi phí sửa chữa → tạo đúng một khoản chi “Sửa chữa” liên kết ticket trong Thu chi.</summary>
public sealed partial class TicketCostDialogViewModel : DialogViewModel
{
    private readonly ITicketService _tickets;
    private readonly MaintenanceTicket _ticket;
    private readonly DateOnly _today;

    public TicketCostDialogViewModel(ITicketService tickets, MaintenanceTicket ticket, DateOnly today)
    {
        _tickets = tickets;
        _ticket = ticket;
        _today = today;
        Title = "Ghi chi phí sửa chữa";
        Subtitle = $"{ticket.Code} · {ticket.Title}";
        Amount = ticket.EstimatedCost;
        Date = today.ToDateTime(TimeOnly.MinValue);
        Method = Methods.First(m => m.Value == PaymentMethod.Cash);
    }

    public override DialogSize Size => DialogSize.Small;
    public IReadOnlyList<EnumOption<PaymentMethod>> Methods => EnumOptions.CashMethods;
    public string? ResultMessage { get; private set; }
    public decimal? Estimated => _ticket.EstimatedCost;

    [ObservableProperty] public partial decimal? Amount { get; set; }
    [ObservableProperty] public partial DateTime? Date { get; set; }
    [ObservableProperty] public partial EnumOption<PaymentMethod>? Method { get; set; }
    [ObservableProperty] public partial string? Counterparty { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        SetError(nameof(Amount), Validators.Positive(Amount, "số tiền"));
        SetError(nameof(Date), Date is null ? "Vui lòng chọn ngày." : DateOnly.FromDateTime(Date.Value) > _today ? "Ngày không được ở tương lai." : null);
        if (HasErrors) return;
        IsBusy = true;
        try
        {
            var result = await _tickets.RecordCostAsync(_ticket.Id, new TicketCostInput(Amount!.Value, DateOnly.FromDateTime(Date!.Value), Method?.Value ?? PaymentMethod.Cash, Counterparty, Note));
            if (!result.Success)
            {
                GeneralError = ApplyErrors(result) ?? FirstError;
                return;
            }
            ResultMessage = result.Message;
            Close(true);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
