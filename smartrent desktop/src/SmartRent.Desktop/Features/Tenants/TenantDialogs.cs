using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Forms;
using SmartRent.Desktop.Services;

namespace SmartRent.Desktop.Features.Tenants;

/// <summary>Thêm người ở cùng vào đợt lưu trú hiện tại (giới hạn theo sức chứa phòng; ảnh hưởng phí tính theo đầu người từ kỳ sau).</summary>
public sealed partial class CoResidentDialogViewModel : DialogViewModel
{
    private readonly ITenantService _tenants;
    private readonly int _tenantId;

    public CoResidentDialogViewModel(ITenantService tenants, int tenantId, OccupancyInfo stay, int capacity, DateOnly today)
    {
        _tenants = tenants;
        _tenantId = tenantId;
        Today = today;
        Title = "Thêm người ở cùng";
        Subtitle = $"Phòng {stay.RoomCode} · đang có {stay.OccupantCount}/{capacity} người";
        CheckInDate = stay.CheckInDate;
        FromDate = today.ToDateTime(TimeOnly.MinValue);
    }

    public DateOnly Today { get; }
    public DateOnly CheckInDate { get; }
    public override DialogSize Size => DialogSize.Medium;
    public IReadOnlyList<string> Relationships { get; } = ["Vợ/chồng", "Con", "Bố/mẹ", "Anh/chị/em", "Người thân", "Bạn cùng phòng"];

    [ObservableProperty] public partial string FullName { get; set; } = string.Empty;
    [ObservableProperty] public partial string? Phone { get; set; }
    [ObservableProperty] public partial string? IdNumber { get; set; }
    [ObservableProperty] public partial string? Relationship { get; set; }
    [ObservableProperty] public partial DateTime? FromDate { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        SetError(nameof(FullName), Validators.Text(FullName, "họ tên", 120));
        SetError(nameof(Phone), Validators.Phone(Phone, required: false));
        SetError(nameof(Relationship), Validators.Text(Relationship, "quan hệ với khách chính", 60));
        SetError(nameof(FromDate), FromDate is null ? "Vui lòng chọn ngày bắt đầu ở."
            : DateOnly.FromDateTime(FromDate.Value) < CheckInDate ? $"Không được trước ngày nhận phòng ({DateFormats.Date(CheckInDate)})." : null);
        if (HasErrors) return;

        IsBusy = true;
        try
        {
            var result = await _tenants.AddCoResidentAsync(_tenantId, new CoResidentInput(FullName.Trim(), Phone?.Trim(), IdNumber?.Trim(), Relationship!.Trim(),
                DateOnly.FromDateTime(FromDate!.Value)));
            if (!result.Success)
            {
                GeneralError = ApplyErrors(result) ?? FirstError;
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

/// <summary>Cập nhật trạng thái xác minh hồ sơ (đối chiếu giấy tờ). Từ chối bắt buộc ghi lý do.</summary>
public sealed partial class VerificationDialogViewModel : DialogViewModel
{
    private readonly ITenantService _tenants;
    private readonly int _tenantId;

    public VerificationDialogViewModel(ITenantService tenants, int tenantId, string tenantName, VerificationStatus current)
    {
        _tenants = tenants;
        _tenantId = tenantId;
        Title = "Xác minh hồ sơ khách thuê";
        Subtitle = $"{tenantName} · hiện tại: {StatusMapper.Map(current).Label}";
        Options = Enum.GetValues<VerificationStatus>().Where(v => v != current && v != VerificationStatus.Unverified)
            .Select(v => new EnumOption<VerificationStatus>(v, StatusMapper.Map(v).Label)).ToList();
        Selected = Options.FirstOrDefault(o => o.Value == VerificationStatus.Verified) ?? Options.FirstOrDefault();
    }

    public override DialogSize Size => DialogSize.Small;
    public IReadOnlyList<EnumOption<VerificationStatus>> Options { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoteRequired))]
    public partial EnumOption<VerificationStatus>? Selected { get; set; }

    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }

    public bool NoteRequired => Selected?.Value == VerificationStatus.Rejected;

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        if (Selected is null) return;
        if (NoteRequired) SetError(nameof(Note), Validators.Text(Note, "lý do từ chối", 300));
        if (HasErrors) return;
        IsBusy = true;
        try
        {
            var result = await _tenants.SetVerificationAsync(_tenantId, Selected.Value, Note?.Trim());
            if (!result.Success)
            {
                GeneralError = ApplyErrors(result) ?? FirstError;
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
