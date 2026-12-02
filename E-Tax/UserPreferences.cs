using System.Text.Json;

namespace E_Tax
{
    /// <summary>Kiểu giao diện người dùng chọn (thanh trạng thái → "Giao diện").</summary>
    public enum LayoutKind { Ribbon, Classic, SideMenu, Compact }

    /// <summary>
    /// Tùy chọn người dùng tại %AppData%\E-Tax\preferences.json: tên đăng nhập gần nhất, kiểu giao diện, cột hiển thị
    /// từng bảng. Tuyệt đối không lưu mật khẩu, captcha hay JWT (phiên "Duy trì đăng nhập" nằm ở SessionStore, mã hóa riêng).
    /// </summary>
    internal sealed class UserPreferences
    {
        public static string DefaultPath { get; } =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "E-Tax", "preferences.json");

        private sealed class Data
        {
            public string? LastUsername { get; set; }
            public string? Layout { get; set; }
            public Dictionary<string, List<ColumnState>>? Columns { get; set; }
            public bool? SyncDetails { get; set; }
            public bool? SyncFiles { get; set; }
            public bool? SyncOnlyMissing { get; set; }
            public string? LastTaxCode { get; set; }
        }

        private readonly string _path;

        public UserPreferences(string path)
        {
            _path = path;
        }

        public string LastUsername { get; set; } = "";
        public LayoutKind Layout { get; set; } = LayoutKind.Ribbon;
        /// <summary>Cột hiển thị theo tên bảng (Name của DataGridView).</summary>
        public Dictionary<string, List<ColumnState>> Columns { get; private set; } = new();
        /// <summary>Tùy chọn hộp "Đồng bộ": lấy chi tiết dòng hàng hóa / file gốc; chỉ lấy HĐ chưa có trong máy.</summary>
        public bool SyncDetails { get; set; } = true;
        public bool SyncFiles { get; set; }
        public bool SyncOnlyMissing { get; set; } = true;
        /// <summary>MST doanh nghiệp đang xem lần trước.</summary>
        public string LastTaxCode { get; set; } = "";

        /// <summary>File thiếu hoặc hỏng thì về mặc định, không ném exception. Kiểu giao diện lạ → Ribbon.</summary>
        public void Load()
        {
            LastUsername = "";
            Layout = LayoutKind.Ribbon;
            Columns = new();
            ResetSync();
            try
            {
                if (!File.Exists(_path)) return;
                var data = JsonSerializer.Deserialize<Data>(File.ReadAllText(_path));
                LastUsername = data?.LastUsername ?? "";
                SyncDetails = data?.SyncDetails ?? true;
                SyncFiles = data?.SyncFiles ?? false;
                SyncOnlyMissing = data?.SyncOnlyMissing ?? true;
                LastTaxCode = data?.LastTaxCode ?? "";
                if (Enum.TryParse(data?.Layout, ignoreCase: false, out LayoutKind layout) && Enum.IsDefined(layout)) Layout = layout;
                if (data?.Columns != null)
                    foreach (var (grid, cols) in data.Columns)
                        if (!string.IsNullOrEmpty(grid) && cols != null)
                            Columns[grid] = cols.Where(c => c != null && !string.IsNullOrEmpty(c.Name)).ToList();
            }
            catch (Exception)
            {
                LastUsername = "";
                Layout = LayoutKind.Ribbon;
                Columns = new();
                ResetSync();
            }
        }

        private void ResetSync()
        {
            SyncDetails = true; // bảng kê/tờ khai cần chi tiết dòng hàng
            SyncFiles = false;
            SyncOnlyMissing = true;
            LastTaxCode = "";
        }

        /// <summary>Ghi nguyên tử (file tạm rồi thay thế); ném exception nếu lỗi để nơi gọi quyết định.</summary>
        public void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            string tmp = _path + ".tmp";
            var data = new Data { LastUsername = LastUsername, Layout = Layout.ToString(), Columns = Columns,
                SyncDetails = SyncDetails, SyncFiles = SyncFiles, SyncOnlyMissing = SyncOnlyMissing, LastTaxCode = LastTaxCode };
            File.WriteAllText(tmp, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, _path, overwrite: true);
        }
    }
}
