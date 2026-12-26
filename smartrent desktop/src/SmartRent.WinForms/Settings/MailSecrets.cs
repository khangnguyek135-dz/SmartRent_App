using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace SmartRent.WinForms;

/// <summary>Mật khẩu gửi email, Windows mã hóa theo tài khoản đang dùng máy (DPAPI). Chép tệp sang máy khác không đọc được.</summary>
internal sealed class MailSecrets(string connection) : IMailSecrets
{
    private byte[] Key(string account)
    {
        var target = new SqlConnectionStringBuilder(connection);
        return SHA256.HashData(Encoding.UTF8.GetBytes($"{target.DataSource}|{target.InitialCatalog}|{account}".ToLowerInvariant()));
    }

    private static string PathOf(byte[] key) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SmartRent", $"mail-{Convert.ToHexString(key, 0, 12)}.bin");

    internal string FileOf(string account) => PathOf(Key(account));

    public string? Read(string account)
    {
        var key = Key(account);
        try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(PathOf(key)), key, DataProtectionScope.CurrentUser)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException) { return null; }
    }

    public void Write(string account, string password)
    {
        var key = Key(account);
        var path = PathOf(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, ProtectedData.Protect(Encoding.UTF8.GetBytes(password), key, DataProtectionScope.CurrentUser));
    }
}
