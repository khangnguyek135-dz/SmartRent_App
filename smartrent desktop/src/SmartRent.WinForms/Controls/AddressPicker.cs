namespace SmartRent.WinForms;

/// <summary>
/// Nối ba ô địa chỉ với danh mục hành chính hai cấp: chọn tỉnh thì ô phường chỉ còn phường, xã của tỉnh đó.
/// Địa chỉ cũ không khớp danh mục được giữ nguyên ở ô số nhà, đường và chỉ bắt chọn lại khi người dùng sửa địa chỉ.
/// </summary>
internal sealed class AddressPicker
{
    private readonly AddressDirectory directory;
    private readonly AntdUI.Input street;
    private readonly SearchBox ward, province;
    private AddressParts original = new("", "", ""), start = new("", "", "");

    internal AddressPicker(AddressDirectory directory, AntdUI.Input street, SearchBox ward, SearchBox province)
    {
        this.directory = directory;
        this.street = street;
        this.ward = ward;
        this.province = province;
        province.PlaceholderText = Ui.Text("Gõ để tìm tỉnh, thành phố");
        street.PlaceholderText = Ui.Text("Ví dụ: 12 Nguyễn Trãi");
        province.Fill(directory.Provinces.Select(p => p.Name).ToList());
        province.SelectedChanged += (_, _) => FillWards();
        FillWards();
        // Danh mục mới tải xong trong lúc form đang mở thì nạp lại ngay.
        Action refresh = () => { if (province.IsHandleCreated) province.BeginInvoke(() => { province.Fill(directory.Provinces.Select(p => p.Name).ToList()); FillWards(); }); };
        directory.Changed += refresh;
        province.Disposed += (_, _) => directory.Changed -= refresh;
    }

    internal AntdUI.Input Street => street;
    internal SearchBox Ward => ward;
    internal SearchBox Province => province;

    private Province? Chosen => directory.Provinces.FirstOrDefault(p => p.Name == province.Selected);

    private void FillWards()
    {
        ward.Fill(Chosen?.Wards.Select(w => w.Name).ToList() ?? []);
        ward.Enabled = Chosen != null;
        ward.PlaceholderText = Ui.Text(Chosen == null ? "Chọn tỉnh, thành phố trước" : "Gõ để tìm phường, xã");
    }

    internal void Set(string? address) => Show(directory.Split(address), new(address?.Trim() ?? "", "", ""));

    /// <summary>Địa chỉ đã lưu thành ba phần. Phần không có trong danh mục mới được dồn về ô số nhà, đường.</summary>
    internal void Set(string? line, string? oldWard, string? oldProvince)
    {
        var now = directory.FindProvince(oldProvince);
        var place = AddressDirectory.FindWard(now, oldWard);
        var kept = string.Join(", ", new[] { line, place == null ? oldWard : null, now == null ? oldProvince : null }.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()));
        Show(new(kept, place?.Name ?? "", now?.Name ?? ""), new(line?.Trim() ?? "", oldWard?.Trim() ?? "", oldProvince?.Trim() ?? ""));
    }

    private void Show(AddressParts parts, AddressParts saved)
    {
        original = saved;
        province.Selected = parts.Province.Length == 0 ? null : parts.Province;
        FillWards();
        ward.Selected = parts.Ward.Length == 0 ? null : parts.Ward;
        street.Text = parts.Street;
        start = Shown;
    }

    private AddressParts Shown => new(street.Text.Trim(), ward.Selected ?? ward.Text.Trim(), province.Selected ?? province.Text.Trim());

    /// <summary>Địa chỉ để lưu. Không sửa gì thì trả lại đúng địa chỉ cũ.</summary>
    internal AddressParts Value => Shown == start ? original : Shown;

    /// <summary>Lý do chưa lưu được, null nếu địa chỉ hợp lệ, để trống hoặc không bị sửa.</summary>
    internal string? Problem
    {
        get
        {
            if (Shown == start && original.ToString().Length > 0) return null;
            if (province.Unknown) return $"“{province.Text}” {Ui.Text("không có trong danh sách tỉnh, thành phố. Hãy chọn một mục trong danh sách.")}";
            if (ward.Unknown) return $"“{ward.Text}” {Ui.Text("không có trong danh sách phường, xã. Hãy chọn một mục trong danh sách.")}";
            if (province.Selected == null) return Shown.ToString().Length == 0 ? null : Ui.Text("Hãy chọn tỉnh hoặc thành phố của địa chỉ.");
            return ward.Selected == null ? Ui.Text("Hãy chọn phường hoặc xã của địa chỉ.") : null;
        }
    }

    /// <summary>Báo lỗi bằng ngoại lệ để form giữ nguyên dữ liệu đang nhập.</summary>
    internal AddressParts Checked() => Problem is { } problem ? throw new InvalidOperationException(problem) : Value;
}
