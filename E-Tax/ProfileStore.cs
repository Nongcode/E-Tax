using System.Text.Encodings.Web;
using System.Text.Json;

namespace E_Tax
{
    internal sealed class Profile
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        /// <summary>"gdt", "viettel" hoặc "easyinvoice".</summary>
        public string Source { get; set; } = ProfileStore.SourceGdt;
        public string? GdtTaxCode { get; set; }
        public string? VinTaxCode { get; set; }
        public string? EasyTaxCode { get; set; }
        public string? EasyPortalUrl { get; set; }
        public DateTime? LastSyncUtc { get; set; }
    }

    /// <summary>
    /// Hồ sơ của giao diện v2 tại %AppData%\E-Tax\profiles.json. Mỗi hồ sơ trỏ tới tài khoản vừa đồng bộ gần nhất;
    /// dữ liệu hóa đơn vẫn nằm trong kho theo MST. Không chứa mật khẩu hay token.
    /// </summary>
    internal sealed class ProfileStore
    {
        public const string SourceGdt = "gdt";
        public const string SourceViettel = "viettel";
        public const string SourceEasy = "easyinvoice";
        public const int MaxNameLength = 80;

        public static string DefaultPath { get; } =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "E-Tax", "profiles.json");

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            WriteIndented = true,
        };

        private sealed class Data
        {
            public string? LastProfileId { get; set; }
            public List<Profile> Profiles { get; set; } = new();
        }

        private readonly string _path;
        private readonly Func<DateTime> _utcNow;
        private readonly Func<string> _newId;
        private readonly object _lock = new();

        public ProfileStore(string path, Func<DateTime>? utcNow = null, Func<string>? newId = null)
        {
            _path = path;
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
            _newId = newId ?? (() => "p_" + Guid.NewGuid().ToString("N")[..12]);
        }

        public bool Exists => File.Exists(_path);

        public string? LastProfileId { get { lock (_lock) return Load().LastProfileId; } }

        public IReadOnlyList<Profile> List() { lock (_lock) return Load().Profiles; }

        public Profile? Get(string id) { lock (_lock) return Load().Profiles.FirstOrDefault(p => p.Id == id); }

        public Profile Create(string name)
        {
            string clean = CleanName(name);
            lock (_lock)
            {
                var data = Load();
                var p = new Profile { Id = _newId(), Name = clean };
                data.Profiles.Add(p);
                Save(data);
                return p;
            }
        }

        public void Rename(string id, string name)
        {
            string clean = CleanName(name);
            Update(id, p => p.Name = clean);
        }

        public void Delete(string id)
        {
            lock (_lock)
            {
                var data = Load();
                if (data.Profiles.RemoveAll(p => p.Id == id) == 0) throw new KeyNotFoundException(id);
                if (data.LastProfileId == id) data.LastProfileId = null;
                Save(data);
            }
        }

        public void SetLast(string id)
        {
            lock (_lock)
            {
                var data = Load();
                if (!data.Profiles.Any(p => p.Id == id)) throw new KeyNotFoundException(id);
                data.LastProfileId = id;
                Save(data);
            }
        }

        /// <summary>Gắn tài khoản vừa đồng bộ thành công vào hồ sơ.</summary>
        public void BindAccount(string id, string source, string taxCode)
        {
            CheckSource(source);
            Update(id, p =>
            {
                if (source == SourceGdt) p.GdtTaxCode = taxCode;
                else if (source == SourceEasy) p.EasyTaxCode = taxCode;
                else p.VinTaxCode = taxCode;
                p.Source = source;
                p.LastSyncUtc = _utcNow();
            });
        }

        public void SetEasyPortalUrl(string id, string url) =>
            Update(id, p => p.EasyPortalUrl = url);

        public void SetSource(string id, string source)
        {
            CheckSource(source);
            Update(id, p => p.Source = source);
        }

        /// <summary>
        /// Lần đầu (chưa có file): mỗi MST đã có trong kho thành một hồ sơ, tên theo tên người bán (không có thì dùng MST).
        /// Luôn tạo file để chỉ chạy một lần. Trả về số hồ sơ đã tạo.
        /// </summary>
        public int SeedFromCompanies(IEnumerable<(string TaxCode, string? SellerName)> companies, string? lastTaxCode)
        {
            lock (_lock)
            {
                if (Exists) return 0;
                var data = new Data();
                foreach (var (taxCode, sellerName) in companies)
                {
                    var p = new Profile
                    {
                        Id = _newId(),
                        Name = string.IsNullOrWhiteSpace(sellerName) ? taxCode : CleanName(sellerName),
                        GdtTaxCode = taxCode,
                    };
                    data.Profiles.Add(p);
                    if (taxCode == lastTaxCode) data.LastProfileId = p.Id;
                }
                Save(data);
                return data.Profiles.Count;
            }
        }

        private void Update(string id, Action<Profile> change)
        {
            lock (_lock)
            {
                var data = Load();
                var p = data.Profiles.FirstOrDefault(x => x.Id == id) ?? throw new KeyNotFoundException(id);
                change(p);
                Save(data);
            }
        }

        private static string CleanName(string? name)
        {
            string s = (name ?? "").Trim();
            if (s.Length == 0) throw new ArgumentException("Tên hồ sơ không được để trống.", nameof(name));
            return s.Length > MaxNameLength ? s[..MaxNameLength] : s;
        }

        private static void CheckSource(string source)
        {
            if (source != SourceGdt && source != SourceViettel && source != SourceEasy)
                throw new ArgumentException("Nguồn dữ liệu không hợp lệ: " + source, nameof(source));
        }

        /// <summary>File hỏng: giữ bản sao .corrupt rồi coi như trống, không làm app không mở được.</summary>
        private Data Load()
        {
            if (!File.Exists(_path)) return new Data();
            try
            {
                var data = JsonSerializer.Deserialize<Data>(File.ReadAllText(_path), JsonOptions);
                if (data != null)
                {
                    data.Profiles.RemoveAll(p => string.IsNullOrEmpty(p.Id));
                    return data;
                }
            }
            catch (JsonException)
            {
            }
            string aside = $"{_path}.{_utcNow():yyyyMMdd_HHmmss}.corrupt";
            File.Move(_path, aside, overwrite: true);
            Logger.Write($"⚠️ profiles.json bị hỏng, đã giữ bản sao tại {aside}.");
            return new Data();
        }

        private void Save(Data data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            string tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(data, JsonOptions));
            File.Move(tmp, _path, overwrite: true);
        }
    }
}
