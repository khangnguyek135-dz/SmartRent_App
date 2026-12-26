namespace SmartRent.WinForms;

// Trang Nhân viên: chọn một tài khoản rồi gán chức vụ, hoặc tạo tài khoản mới có sẵn chức vụ.
public partial class FrmChinh
{
    private static readonly UserRole[] StaffRoleOrder = [UserRole.Admin, UserRole.Manager, UserRole.Accountant, UserRole.Staff];

    private static StatusTone RoleTone(UserRole role) => role switch
    {
        UserRole.Owner => StatusTone.Purple, UserRole.Admin => StatusTone.Danger, UserRole.Manager => StatusTone.Primary, UserRole.Accountant => StatusTone.Success, _ => StatusTone.Neutral
    };

    private static string RoleName(UserRole role) => Ui.Text(StatusMapper.Map(role).Label);

    // Mỗi chức vụ làm được gì, hiện ngay khi chọn để không gán nhầm.
    private static string RoleHint(UserRole role) => Ui.Text(role switch
    {
        UserRole.Admin => "Quản lý toàn bộ cơ sở, nhân viên và cài đặt.",
        UserRole.Manager => "Quản lý phòng, khách thuê, hợp đồng, điện nước, thu tiền và bảo trì ở các cơ sở được giao.",
        UserRole.Accountant => "Lập hóa đơn, thu tiền, thu chi và báo cáo. Để trống cơ sở nghĩa là phụ trách tất cả.",
        _ => "Ghi điện nước, xử lý bảo trì ở các cơ sở được giao."
    });

    private RowAction? StaffStep(UserRow user) => user.IsCurrentUser ? new("Đổi mật khẩu", () => { using var form = PasswordEditor(Ui.Text("Đổi mật khẩu")); return Task.FromResult(ShowEditor(form)); })
        : user.Role == UserRole.Owner ? null : new(user.Status == UserStatus.Invited ? "Duyệt" : "Gán chức vụ", () => AssignRoleAsync(user, null));

    private IReadOnlyList<RowAction?> StaffActions(UserRow user)
    {
        bool other = !user.IsCurrentUser && user.Role != UserRole.Owner;
        return
        [
            other ? new(user.Status == UserStatus.Invited ? "Duyệt và gán chức vụ" : "Gán chức vụ", () => AssignRoleAsync(user, null)) : null,
            new("Sửa thông tin", () => { using var form = new FrmNhanVien(Get<IUserAdminService>(), Get<ILookupService>(), user); return Task.FromResult(ShowEditor(form)); }),
            new(user.IsCurrentUser ? "Đổi mật khẩu" : "Đặt lại mật khẩu", () =>
            {
                using var form = user.IsCurrentUser ? PasswordEditor(Ui.Text("Đổi mật khẩu")) : StaffPasswordEditor(user);
                return Task.FromResult(ShowEditor(form));
            }),
            null,
            other && user.Status == UserStatus.Active ? new("Khóa tài khoản", () => WithReasonAsync("Khóa tài khoản", user.FullName,
                reason => Get<IUserAdminService>().SetStatusAsync(user.Id, UserStatus.Locked, reason), "Người này không đăng nhập được cho tới khi mở khóa.")) : null,
            other && user.Status == UserStatus.Locked ? new("Mở khóa tài khoản", async () => Report(await Get<IUserAdminService>().SetStatusAsync(user.Id, UserStatus.Active, "Mở khóa"))) : null
        ];
    }

    private IReadOnlyList<RowAction?> StaffRoles(UserRow user) => user.Role == UserRole.Owner ? [] :
        StaffRoleOrder.Select(role => (RowAction?)new RowAction(StatusMapper.Map(role).Label, () => AssignRoleAsync(user, role), true, RoleHint(role), role == user.Role && user.Status != UserStatus.Invited)).ToList();

    // Danh sách cơ sở phụ trách; không cần chọn khi là quản trị viên.
    private CheckedListBox PropertyChoices(EntryDialog dialog, SelectBox role, IReadOnlyList<int> selected)
    {
        var list = dialog.Checks("Cơ sở phụ trách", Get<ILookupService>().GetProperties(true), selected);
        var hint = dialog.Note(RoleHint(StaffRoleOrder[role.SelectedIndex]));
        void Refresh()
        {
            list.Enabled = StaffRoleOrder[role.SelectedIndex] != UserRole.Admin;
            hint.Text = RoleHint(StaffRoleOrder[role.SelectedIndex]);
        }
        role.SelectedIndexChanged += (_, _) => Refresh();
        Refresh();
        return list;
    }

    private static IReadOnlyList<int> Checked(CheckedListBox list) => list.CheckedItems.Cast<LookupItem>().Select(p => p.Id).ToList();

    /// <summary>Chọn tài khoản, chọn chức vụ, chọn cơ sở. Mở từ một dòng thì tài khoản đó được chọn sẵn.</summary>
    private async Task<bool> AssignRoleAsync(UserRow? user, UserRole? role)
    {
        using var dialog = await RoleEditorAsync(user, role);
        return ShowEditor(dialog);
    }

    private async Task<EntryDialog> RoleEditorAsync(UserRow? user, UserRole? role)
    {
        var service = Get<IUserAdminService>();
        var users = (await service.GetUsersAsync(null, null, null)).Where(u => !u.IsCurrentUser && u.Role != UserRole.Owner)
            .OrderByDescending(u => u.Status == UserStatus.Invited).ThenBy(u => u.FullName).ToList();
        if (users.Count == 0) throw new InvalidOperationException(Ui.Text("Chưa có tài khoản nhân viên nào. Hãy tạo tài khoản mới."));
        var dialog = new EntryDialog(Ui.Text("Gán chức vụ"));
        int start = Math.Max(0, users.FindIndex(u => u.Id == user?.Id));
        var person = dialog.Options("Tài khoản", users.Select(u => $"{u.FullName}  •  {u.Email}" + (u.Status == UserStatus.Invited ? $"  •  {Ui.Text("chờ duyệt")}" : "")).ToArray(), start);
        var roles = dialog.Options("Chức vụ", StaffRoleOrder.Select(RoleName).ToArray(), Math.Max(0, Array.IndexOf(StaffRoleOrder, role ?? users[start].Role)));
        var places = PropertyChoices(dialog, roles, users[start].AllowedPropertyIds);
        person.SelectedIndexChanged += (_, _) =>
        {
            var now = users[person.SelectedIndex];
            roles.SelectedIndex = Math.Max(0, Array.IndexOf(StaffRoleOrder, now.Role));
            for (int i = 0; i < places.Items.Count; i++) places.SetItemChecked(i, now.AllowedPropertyIds.Contains(((LookupItem)places.Items[i]!).Id));
        };
        dialog.SaveAsync = async () => Quiet(await service.AssignRoleAsync(users[person.SelectedIndex].Id, StaffRoleOrder[roles.SelectedIndex], Checked(places)));
        return dialog;
    }

    /// <summary>Tạo tài khoản đăng nhập được ngay, có sẵn chức vụ và cơ sở phụ trách.</summary>
    private EntryDialog AccountEditor()
    {
        var service = Get<IUserAdminService>();
        var dialog = new EntryDialog(Ui.Text("Tạo tài khoản nhân viên"), "Tạo tài khoản");
        var name = dialog.Input("Họ tên");
        var email = dialog.Input("Email đăng nhập");
        var phone = dialog.Input("Điện thoại");
        var password = dialog.Secret("Mật khẩu");
        var confirm = dialog.Secret("Nhập lại mật khẩu");
        dialog.Note(PasswordRule);
        var roles = dialog.Options("Chức vụ", StaffRoleOrder.Select(RoleName).ToArray(), StaffRoleOrder.Length - 1);
        var places = PropertyChoices(dialog, roles, []);
        dialog.SaveAsync = async () =>
        {
            var role = StaffRoleOrder[roles.SelectedIndex];
            return await service.CreateAsync(new(name.Text, email.Text, phone.Text, StatusMapper.Map(role).Label, role, role == UserRole.Admin ? [] : Checked(places)), password.Text, confirm.Text);
        };
        return dialog;
    }

    // Lưu xong bảng tải lại là thấy ngay, không cần thêm một hộp thông báo.
    private static OperationResult Quiet(OperationResult result) => result.Success ? OperationResult.Ok() : result;
}
