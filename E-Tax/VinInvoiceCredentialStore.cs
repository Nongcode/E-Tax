using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace E_Tax
{
    /// <summary>
    /// Lưu username + password VinInvoice mã hóa DPAPI (CurrentUser) tại %LocalAppData%\E-Tax\vinvoice-cred.dat.
    /// Chỉ giải mã được bởi cùng tài khoản Windows đã mã hóa.
    /// </summary>
    internal sealed class VinInvoiceCredentialStore
    {
        public static string DefaultPath { get; } =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                         "E-Tax", "vinvoice-cred.dat");

        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("E-Tax.vinvoice.v1");

        private sealed class Data
        {
            public string? Username { get; set; }
            public string? Password { get; set; }
        }

        private readonly string _path;

        public VinInvoiceCredentialStore(string path) => _path = path;

        public void Save(string username, string password)
        {
            byte[] plain = JsonSerializer.SerializeToUtf8Bytes(new Data { Username = username, Password = password });
            byte[] cipher = ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            string tmp = _path + ".tmp";
            File.WriteAllBytes(tmp, cipher);
            File.Move(tmp, _path, overwrite: true);
        }

        /// <summary>null nếu chưa có hoặc giải mã lỗi.</summary>
        public (string username, string password)? Load()
        {
            try
            {
                if (!File.Exists(_path)) return null;
                byte[] plain = ProtectedData.Unprotect(File.ReadAllBytes(_path), Entropy, DataProtectionScope.CurrentUser);
                var data = JsonSerializer.Deserialize<Data>(plain);
                if (!string.IsNullOrEmpty(data?.Username) && !string.IsNullOrEmpty(data?.Password))
                    return (data.Username!, data.Password!);
            }
            catch (Exception ex) when (ex is CryptographicException or JsonException or IOException or UnauthorizedAccessException) { }
            return null;
        }

        public void Clear()
        {
            try { File.Delete(_path); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}
