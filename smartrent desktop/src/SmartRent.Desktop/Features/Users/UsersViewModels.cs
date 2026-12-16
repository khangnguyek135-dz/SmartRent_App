using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Components.Forms;
using SmartRent.Desktop.Components.Tables;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Users;

public sealed record RoleOption(UserRole? Value, string Label);
public sealed record KindOption(EntityKind? Value, string Label);

public sealed partial class PermissionCellViewModel(UsersViewModel owner, Permission permission, UserRole role, bool granted, bool locked) : ObservableObject
{
    private bool _syncing;
    public Permission Permission { get; } = permission;
    public UserRole Role { get; } = role;
    public bool Locked { get; } = locked;
    public bool IsEditable => !Locked && owner.CanManage;
    [ObservableProperty] public partial bool Granted { get; set; } = granted;

    partial void OnGrantedChanged(bool value)
    {
        if (_syncing) return;
        _ = owner.TogglePermissionAsync(this, value);
    }

    public void Revert(bool value)
    {
        _syncing = true;
        Granted = value;
        _syncing = false;
    }
}

public sealed class PermissionRowViewModel(PermissionRow row, IReadOnlyList<PermissionCellViewModel> cells)
{
    public string Label { get; } = row.Label;
    public string Group { get; } = row.Group;
    public Permission Permission { get; } = row.Permission;
    public IReadOnlyList<PermissionCellViewModel> Cells { get; } = cells;
}

public sealed record PermissionGroupViewModel(string Header, IReadOnlyList<PermissionRowViewModel> Rows);

/// <summary>
/// Nhân viên &amp; phân quyền (mô phỏng phía frontend): danh sách nhân viên, mời/sửa/khóa; ma trận quyền theo vai trò (Chủ sở hữu khóa cố định);
/// nhật ký hoạt động có lọc. Backend tương lai phải kiểm tra lại quyền ở mọi request.
/// </summary>
public sealed partial class UsersViewModel : PageViewModel, IRecipient<DataChangedMessage>
{
    private readonly IUserAdminService _users;
    private readonly IAuditService _audit;
    private readonly ILookupService _lookup;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IUserContext _user;
    private readonly Debouncer _debouncer = new(TimeSpan.FromMilliseconds(300));
    private bool _active;
    private bool _suppress;

    public UsersViewModel(IUserAdminService users, IAuditService audit, ILookupService lookup, INavigationService navigation, IDialogService dialogs, IToastService toast,
        IUserContext user, ILogger<UsersViewModel> logger)
    {
        _users = users;
        _audit = audit;
        _lookup = lookup;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _user = user;
        Logger = logger;
        Title = "Nhân viên & Phân quyền";
        SelectedRole = Roles[0];
        SelectedKind = Kinds[0];
        AuditPaging.Changed += (_, _) => _ = LoadAuditAsync(CancellationToken.None);
        WeakReferenceMessenger.Default.Register(this);
    }

    public IReadOnlyList<RoleOption> Roles { get; } = [new(null, "Mọi vai trò"), .. Enum.GetValues<UserRole>().Select(r => new RoleOption(r, StatusMapper.Map(r).Label))];
    public IReadOnlyList<KindOption> Kinds { get; } = [new(null, "Mọi đối tượng"), .. Enum.GetValues<EntityKind>().Select(k => new KindOption(k, Labels.Of(k)))];
    public IReadOnlyList<string> RoleHeaders { get; } = Enum.GetValues<UserRole>().Select(r => StatusMapper.Map(r).Label).ToList();
    public ObservableCollection<UserRow> Users { get; } = [];
    public ObservableCollection<PermissionGroupViewModel> PermissionGroups { get; } = [];
    public ObservableCollection<ActivityItem> AuditItems { get; } = [];
    public PagingState AuditPaging { get; } = new();
    public bool CanManage => _user.Can(Permission.ManageUsers);
    public bool CanViewAudit => _user.Can(Permission.ViewAuditLog);
    public bool IsOwner => _user.Role == UserRole.Owner;

    [ObservableProperty] public partial string SearchText { get; set; } = string.Empty;
    [ObservableProperty] public partial RoleOption SelectedRole { get; set; }
    /// <summary>all · Active · Locked · Invited</summary>
    [ObservableProperty] public partial string StatusFilter { get; set; } = "all";
    [ObservableProperty] public partial UserCounts? Counts { get; set; }
    [ObservableProperty] public partial int SelectedTab { get; set; }
    [ObservableProperty] public partial string AuditSearch { get; set; } = string.Empty;
    [ObservableProperty] public partial KindOption SelectedKind { get; set; }
    [ObservableProperty] public partial DateTime? AuditFrom { get; set; }
    [ObservableProperty] public partial DateTime? AuditTo { get; set; }
    [ObservableProperty] public partial bool IsAuditLoading { get; set; }

    partial void OnSearchTextChanged(string value) { if (HasLoadedOnce) _ = _debouncer.RunAsync(_ => LoadUsersAsync(CancellationToken.None)); }
    partial void OnSelectedRoleChanged(RoleOption value) { if (HasLoadedOnce && !_suppress) _ = LoadUsersAsync(CancellationToken.None); }
    partial void OnStatusFilterChanged(string value) { if (HasLoadedOnce && !_suppress) _ = LoadUsersAsync(CancellationToken.None); }
    partial void OnAuditSearchChanged(string value) => AuditFilterChanged();
    partial void OnSelectedKindChanged(KindOption value) => AuditFilterChanged();
    partial void OnAuditFromChanged(DateTime? value) => AuditFilterChanged();
    partial void OnAuditToChanged(DateTime? value) => AuditFilterChanged();

    private void AuditFilterChanged()
    {
        if (!HasLoadedOnce || _suppress) return;
        AuditPaging.Reset();
        _ = _debouncer.RunAsync(_ => LoadAuditAsync(CancellationToken.None));
    }

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        _active = true;
        if (!isBack && parameter is string tab) SelectedTab = tab switch { "permissions" => 1, "audit" => 2, _ => 0 };
        return ReloadAsync();
    }

    public override void OnNavigatedFrom()
    {
        _active = false;
        base.OnNavigatedFrom();
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        await LoadUsersAsync(ct);
        LoadMatrix();
        if (CanViewAudit) await LoadAuditAsync(ct);
        State = ViewState.Loaded;
    }

    private async Task LoadUsersAsync(CancellationToken ct)
    {
        var status = StatusFilter switch { "Active" => UserStatus.Active, "Locked" => UserStatus.Locked, "Invited" => UserStatus.Invited, _ => (UserStatus?)null };
        var rows = await _users.GetUsersAsync(SearchText, SelectedRole.Value, status, ct);
        Counts = await _users.GetCountsAsync(ct);
        Users.Clear();
        foreach (var r in rows) Users.Add(r);
        Subtitle = $"{Counts.Active} đang hoạt động · {Counts.Invited} đã mời · {Counts.Locked} bị khóa";
    }

    private void LoadMatrix()
    {
        PermissionGroups.Clear();
        var rows = _users.GetPermissionMatrix()
            .Select(r => new PermissionRowViewModel(r, r.Cells.Select(c => new PermissionCellViewModel(this, r.Permission, c.Role, c.Granted, c.Locked)).ToList()));
        foreach (var g in rows.GroupBy(r => r.Group)) PermissionGroups.Add(new PermissionGroupViewModel(g.Key, g.ToList()));
    }

    private async Task LoadAuditAsync(CancellationToken ct)
    {
        if (!CanViewAudit) return;
        IsAuditLoading = true;
        try
        {
            var result = await _audit.QueryAsync(new AuditQuery(AuditSearch, SelectedKind.Value, null,
                AuditFrom is { } f ? DateOnly.FromDateTime(f) : null, AuditTo is { } t ? DateOnly.FromDateTime(t) : null, AuditPaging.PageIndex, AuditPaging.PageSize), ct);
            AuditItems.Clear();
            foreach (var a in result.Items) AuditItems.Add(a);
            AuditPaging.Update(result.TotalCount);
            if (AuditPaging.PageIndex != result.PageIndex) AuditPaging.PageIndex = result.PageIndex;
        }
        finally
        {
            IsAuditLoading = false;
        }
    }

    public void Receive(DataChangedMessage message)
    {
        if (_active && HasLoadedOnce && message.Affects(EntityKind.User)) _ = _debouncer.RunAsync(_ => LoadUsersAsync(CancellationToken.None));
    }

    internal async Task TogglePermissionAsync(PermissionCellViewModel cell, bool granted)
    {
        var result = await _users.SetPermissionAsync(cell.Role, cell.Permission, granted);
        if (!result.Success)
        {
            cell.Revert(!granted);
            _toast.Warning("Không đổi được quyền", result.Message ?? result.ErrorSummary);
            return;
        }
        if (result.Message != "Không có thay đổi.") _toast.Success(result.Message ?? "Đã cập nhật quyền", $"{StatusMapper.Map(cell.Role).Label} · {Labels.Of(cell.Permission)}");
        LoadMatrix();
    }

    [RelayCommand] private void SetStatusFilter(string? filter) => StatusFilter = filter ?? "all";

    [RelayCommand]
    private async Task InviteAsync()
    {
        var dialog = new UserEditorDialogViewModel(_users, _lookup, null, IsOwner);
        if (await _dialogs.ShowAsync<bool>(dialog))
        {
            _toast.Info("Đã tạo lời mời", dialog.ResultMessage);
            await LoadUsersAsync(CancellationToken.None);
        }
    }

    [RelayCommand]
    private async Task EditAsync(UserRow? row)
    {
        if (row is null || !CanManage) return;
        if (await _dialogs.ShowAsync<bool>(new UserEditorDialogViewModel(_users, _lookup, row, IsOwner)))
        {
            _toast.Success("Đã cập nhật nhân viên");
            await LoadUsersAsync(CancellationToken.None);
        }
    }

    [RelayCommand]
    private async Task LockAsync(UserRow? row)
    {
        if (row is null) return;
        var confirm = await _dialogs.ConfirmWithReasonAsync($"Khóa tài khoản {row.FullName}", "Nhân viên sẽ không đăng nhập được cho tới khi mở khóa. Dữ liệu và nhật ký giữ nguyên.",
            "Khóa tài khoản", DialogTone.Danger, null, "Ví dụ: nghỉ việc, nghi lộ mật khẩu");
        if (!confirm.Confirmed) return;
        await SetStatusAsync(row, UserStatus.Locked, confirm.Reason);
    }

    [RelayCommand]
    private async Task ActivateAsync(UserRow? row)
    {
        if (row is null) return;
        var invited = row.Status == UserStatus.Invited;
        if (!await _dialogs.ConfirmAsync(invited ? $"Kích hoạt {row.FullName}" : $"Mở khóa {row.FullName}",
                invited ? "Mô phỏng nhân viên đã chấp nhận lời mời — tài khoản đăng nhập được với vai trò đã gán." : "Tài khoản đăng nhập lại được với vai trò hiện tại.",
                invited ? "Kích hoạt" : "Mở khóa")) return;
        await SetStatusAsync(row, UserStatus.Active, null);
    }

    private async Task SetStatusAsync(UserRow row, UserStatus status, string? reason)
    {
        var result = await _users.SetStatusAsync(row.Id, status, reason);
        if (result.Success) _toast.Success(result.Message ?? "Đã cập nhật");
        else _toast.Error("Không thực hiện được", result.Message ?? result.ErrorSummary);
        await LoadUsersAsync(CancellationToken.None);
    }

    [RelayCommand]
    private async Task ResetPermissionsAsync()
    {
        if (!await _dialogs.ConfirmAsync("Khôi phục phân quyền mặc định", "Mọi thay đổi trên ma trận quyền sẽ bị thay bằng cấu hình mặc định của từng vai trò.", "Khôi phục",
                DialogTone.Warning)) return;
        var result = await _users.ResetPermissionsAsync();
        if (result.Success) _toast.Success(result.Message ?? "Đã khôi phục");
        else _toast.Error("Không khôi phục được", result.Message);
        LoadMatrix();
    }

    [RelayCommand]
    private void ClearAuditFilters()
    {
        _suppress = true;
        AuditSearch = string.Empty;
        SelectedKind = Kinds[0];
        AuditFrom = null;
        AuditTo = null;
        _suppress = false;
        AuditPaging.Reset();
        _ = LoadAuditAsync(CancellationToken.None);
    }

    [RelayCommand] private Task OpenAuditTargetAsync(ActivityItem? item) => item?.Target is { } target ? _navigation.NavigateAsync(target) : Task.CompletedTask;

    public override void Dispose()
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        _debouncer.Dispose();
        base.Dispose();
    }
}

public sealed partial class PropertyChoice(LookupItem item, bool selected) : ObservableObject
{
    public LookupItem Item { get; } = item;
    [ObservableProperty] public partial bool IsSelected { get; set; } = selected;
}

/// <summary>Mời / sửa nhân viên: vai trò, phạm vi cơ sở (Quản lý & Nhân viên bắt buộc gán cơ sở). Mời là mô phỏng — không gửi email.</summary>
public sealed partial class UserEditorDialogViewModel : DialogViewModel
{
    private readonly IUserAdminService _users;
    private readonly UserRow? _existing;

    public UserEditorDialogViewModel(IUserAdminService users, ILookupService lookup, UserRow? existing, bool currentIsOwner)
    {
        _users = users;
        _existing = existing;
        Title = existing is null ? "Mời nhân viên" : $"Sửa {existing.FullName}";
        Subtitle = existing is null ? "Mô phỏng — không gửi email mời thật; kích hoạt tài khoản thủ công khi nhân viên sẵn sàng." : existing.Email;
        var roles = existing?.Role == UserRole.Owner
            ? [new EnumOption<UserRole>(UserRole.Owner, StatusMapper.Map(UserRole.Owner).Label)]
            : EnumOptions.InvitableRoles.Where(r => currentIsOwner || r.Value != UserRole.Admin || existing?.Role == UserRole.Admin).ToList();
        RoleOptions = roles;
        foreach (var p in lookup.GetProperties()) Properties.Add(new PropertyChoice(p, existing?.AllowedPropertyIds.Contains(p.Id) == true));
        if (existing is not null)
        {
            FullName = existing.FullName;
            Email = existing.Email;
            Phone = existing.Phone;
            JobTitle = existing.Title;
            Role = RoleOptions.FirstOrDefault(r => r.Value == existing.Role) ?? RoleOptions[0];
            RoleLocked = existing.IsCurrentUser || existing.Role == UserRole.Owner;
        }
        else Role = RoleOptions.FirstOrDefault(r => r.Value == UserRole.Staff) ?? RoleOptions[0];
    }

    public override DialogSize Size => DialogSize.Large;
    public IReadOnlyList<EnumOption<UserRole>> RoleOptions { get; }
    public ObservableCollection<PropertyChoice> Properties { get; } = [];
    public bool RoleLocked { get; }
    public string? ResultMessage { get; private set; }
    public bool NeedsScope => Role?.Value is UserRole.Manager or UserRole.Staff or UserRole.Accountant;

    public string RoleHint => Role?.Value switch
    {
        UserRole.Admin => "Toàn quyền vận hành trừ kết nối website; xem mọi cơ sở.",
        UserRole.Manager => "Quản lý phòng, khách, hợp đồng, điện nước, ticket của cơ sở được gán.",
        UserRole.Accountant => "Tính tiền, hóa đơn, thu tiền, thu chi, báo cáo. Bỏ trống cơ sở = toàn bộ.",
        UserRole.Staff => "Nhập chỉ số, xử lý ticket, xem tài sản ở cơ sở được gán.",
        _ => "Chủ sở hữu có toàn quyền."
    };

    [ObservableProperty] public partial string FullName { get; set; } = string.Empty;
    [ObservableProperty] public partial string Email { get; set; } = string.Empty;
    [ObservableProperty] public partial string Phone { get; set; } = string.Empty;
    [ObservableProperty] public partial string JobTitle { get; set; } = string.Empty;
    [ObservableProperty] public partial EnumOption<UserRole>? Role { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }

    partial void OnRoleChanged(EnumOption<UserRole>? value)
    {
        OnPropertyChanged(nameof(NeedsScope));
        OnPropertyChanged(nameof(RoleHint));
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        SetError(nameof(FullName), Validators.Text(FullName, "họ tên", 80));
        SetError(nameof(Email), string.IsNullOrWhiteSpace(Email) ? "Vui lòng nhập email." : null);
        SetError(nameof(JobTitle), Validators.Text(JobTitle, "chức danh", 60));
        if (HasErrors) return;
        IsBusy = true;
        try
        {
            var scope = NeedsScope ? Properties.Where(p => p.IsSelected).Select(p => p.Item.Id).ToList() : [];
            var input = new UserInput(FullName, Email, Phone, JobTitle, Role!.Value, scope);
            OperationResult result;
            if (_existing is null)
            {
                var created = await _users.InviteAsync(input);
                result = created;
                ResultMessage = created.Message;
            }
            else result = await _users.UpdateAsync(_existing.Id, input);
            if (!result.Success)
            {
                string? general = null;
                foreach (var e in result.Errors)
                {
                    var field = e.Field switch { "Title" => nameof(JobTitle), "AllowedPropertyIds" => null, _ => e.Field };
                    if (string.IsNullOrEmpty(field)) general ??= e.Message; else SetError(field, e.Message);
                }
                GeneralError = general ?? (result.Errors.Count == 0 ? result.Message : null);
                return;
            }
            Close(true);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
