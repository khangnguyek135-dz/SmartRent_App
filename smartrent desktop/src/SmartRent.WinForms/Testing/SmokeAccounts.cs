namespace SmartRent.WinForms;

// Kiểm tra đăng ký, duyệt và đăng nhập bằng tài khoản mới; gọi khi đang đăng nhập Chủ sở hữu.
public partial class FrmChinh
{
    private async Task CheckAccountsAsync(Action<Form, string> capture, TextWriter log)
    {
        var auth = Get<IAuthService>();
        using (var register = Prepare(new FrmDangKy(auth))) { capture(register, "DangKy"); register.Close(); }
        using (var forgot = Prepare(new FrmQuenMatKhau(auth))) { capture(forgot, "QuenMatKhau"); forgot.Close(); }

        const string email = "nhanvien.moi@smartrent.test", first = "MatKhau2026", second = "MatKhauMoi2027";
        var owner = Get<IUserContext>().CurrentUser!.Email;
        var created = await auth.RegisterAsync("Nhân Viên Mới", email, "0901234567", UserRole.Staff, "", first, first);
        Check(created.Success, "Register " + created.ErrorSummary);
        Check(!(await auth.LoginAsync(email, first)).Success, "Unapproved account signed in");

        await OpenAsync(dgvNhanVien);
        var row = dgvNhanVien.Rows.Cast<DataGridViewRow>().Single(r => r.Tag is UserRow u && u.Email == email);
        dgvNhanVien.CurrentCell = row.Cells[0];
        using (var editor = Prepare((FrmNhanVien)(await EditorAsync(false))!))
        {
            var approve = (AntdUI.Button)editor.Controls["btnDuyet"]!;
            Check(approve.Visible, "Approve button hidden");
            ((CheckedListBox)editor.Controls["clbCoSo"]!).SetItemChecked(0, true);
            capture(editor, "DuyetTaiKhoan");
            approve.PerformClick();
            while (!approve.Enabled) await Task.Delay(20);
            Check(editor.DialogResult == DialogResult.OK, "Approve account");
            editor.Close();
        }
        Check((await auth.LoginAsync(email, first)).Success, "Approved account cannot sign in");
        Check(Get<IUserContext>().ScopedPropertyIds?.Count == 1, "New account property scope");

        var code = await auth.RequestPasswordResetAsync(email);
        Check(code.Success && (await auth.ResetPasswordAsync(email, code.Value!, second, second)).Success, "Reset password");
        Check(!(await auth.LoginAsync(email, first)).Success && (await auth.LoginAsync(email, second)).Success, "Password not replaced");
        Check((await auth.LoginAsync(owner, DemoSeeder.DemoPassword)).Success, "Owner sign in");
        log.WriteLine("Register, approve, scope, reset password OK");

        await OpenAsync(dgvNhatKy);
        var values = Fields(dgvNhatKy.Rows[0]).Select((v, i) => (DataColumns.ElementAt(i).HeaderText, v)).ToList();
        using var detail = Prepare(new FrmChiTiet(lblTieuDe.Text, values));
        capture(detail, "ChiTiet");
        detail.Close();
    }
}
