using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace E_Tax
{
    /// <summary>
    /// Kho chi tiết HĐ cục bộ: {root}\{mst}\details\{yyyy-MM}.json (hoặc unknown-date.json).
    /// Mỗi file là bản đồ khóa HĐ → các trang JSON chi tiết (chỉ lưu khi đã lấy đủ mọi trang).
    /// </summary>
    public sealed class DetailStore
    {
        private const string UnknownDate = "unknown-date";
        private const string DetailsDirName = "details";

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            WriteIndented = false
        };

        private sealed record CacheEntry(DateTime WriteUtc, long Length, Dictionary<string, List<string>> Data);

        private readonly string _root;
        private readonly object _lock = new();
        // Cache theo đường dẫn file, hết hạn khi file đổi (giờ ghi hoặc kích thước) để không đọc lại đĩa cho từng HĐ
        private readonly Dictionary<string, CacheEntry> _cache = new(StringComparer.OrdinalIgnoreCase);
        // File hỏng đã gặp (theo giờ ghi + kích thước): không đọc/parse lại, chỉ báo một lần cho mỗi bản file
        private readonly Dictionary<string, (DateTime WriteUtc, long Length)> _corrupt = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _problems = new();

        public DetailStore(string rootPath)
        {
            if (string.IsNullOrWhiteSpace(rootPath)) throw new ArgumentException("Thư mục gốc không hợp lệ.", nameof(rootPath));
            _root = Path.GetFullPath(rootPath);
        }

        public bool TryGet(string ownTaxCode, SearchResult invoice, out IReadOnlyList<string> pages)
        {
            pages = Array.Empty<string>();
            string dir = DetailsDir(ownTaxCode);
            string? key = KeyOf(invoice);
            if (key == null) return false;
            lock (_lock)
            {
                var data = Load(FilePath(dir, invoice));
                if (data.TryGetValue(key, out var list) && list.Count > 0)
                {
                    pages = list.ToList();
                    return true;
                }
                return false;
            }
        }

        public bool Has(string ownTaxCode, SearchResult invoice) => TryGet(ownTaxCode, invoice, out _);

        public void Save(string ownTaxCode, SearchResult invoice, IReadOnlyList<string> pages) =>
            SaveMany(ownTaxCode, new[] { (invoice, pages) });

        /// <summary>
        /// Lưu chi tiết của nhiều HĐ: mỗi file tháng chỉ đọc và ghi một lần cho cả lô. HĐ thiếu khóa hoặc không có trang bị bỏ qua.
        /// File tháng hỏng được cách ly (đổi tên .corrupt, không xóa) rồi ghi file mới; việc cách ly được báo qua <see cref="TakeProblems"/>.
        /// </summary>
        public void SaveMany(string ownTaxCode, IEnumerable<(SearchResult Invoice, IReadOnlyList<string> Pages)> items)
        {
            string dir = DetailsDir(ownTaxCode);
            var groups = items
                .Select(i => (i.Invoice, i.Pages, Key: KeyOf(i.Invoice)))
                .Where(i => i.Key != null && i.Pages != null && i.Pages.Count > 0)
                .GroupBy(i => FilePath(dir, i.Invoice), StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (groups.Count == 0) return;
            lock (_lock)
            {
                Directory.CreateDirectory(dir);
                foreach (var group in groups)
                {
                    string path = group.Key;
                    Dictionary<string, List<string>> data;
                    try
                    {
                        data = Load(path);
                    }
                    catch (InvalidDataException)
                    {
                        Quarantine(path);
                        data = new Dictionary<string, List<string>>(StringComparer.Ordinal);
                    }
                    var copy = new Dictionary<string, List<string>>(data, StringComparer.Ordinal);
                    foreach (var item in group) copy[item.Key!] = item.Pages.ToList();
                    LocalInvoiceStore.WriteAtomic(path, JsonSerializer.Serialize(copy, JsonOptions));
                    // Giữ bản đã parse theo giờ ghi/kích thước mới: lần lưu sau không phải đọc lại cả tháng
                    var info = new FileInfo(path);
                    _cache[path] = new CacheEntry(info.LastWriteTimeUtc, info.Length, copy);
                }
            }
        }

        /// <summary>Các vấn đề về file chi tiết (hỏng, đã cách ly) chưa báo người dùng; gọi xong thì xóa danh sách.</summary>
        public IReadOnlyList<string> TakeProblems()
        {
            lock (_lock)
            {
                var list = _problems.ToList();
                _problems.Clear();
                return list;
            }
        }

        // Gọi trong lock: đổi tên file hỏng thành .corrupt (không đè bản cách ly trước) để ghi được file mới.
        private void Quarantine(string path)
        {
            string target = path + ".corrupt";
            if (File.Exists(target)) target = path + "." + Guid.NewGuid().ToString("N") + ".corrupt";
            File.Move(path, target);
            _corrupt.Remove(path);
            _cache.Remove(path);
            _problems.Add($"File chi tiết hóa đơn bị hỏng {Describe(path)} đã đổi tên thành {Path.GetFileName(target)}; chi tiết cũ trong file đó cần đồng bộ lại.");
        }

        private static string Describe(string path) =>
            $"{DetailsDirName}\\{Path.GetFileName(path)} (MST {Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(path)) ?? "")})";

        private string DetailsDir(string ownTaxCode)
        {
            if (!LocalInvoiceStore.IsValidTaxCode(ownTaxCode))
                throw new ArgumentException("Mã số thuế doanh nghiệp không hợp lệ.", nameof(ownTaxCode));
            return Path.Combine(_root, ownTaxCode, DetailsDirName);
        }

        private static string FilePath(string dir, SearchResult invoice)
        {
            string month = InvoiceDate.ToVietnamDate(invoice.Ngay_lap) is DateTime d
                ? d.ToString("yyyy-MM", CultureInfo.InvariantCulture)
                : UnknownDate;
            return Path.Combine(dir, month + ".json");
        }

        private static string? KeyOf(SearchResult? invoice)
        {
            if (invoice == null || !invoice.HasLookupKeys()) return null;
            return string.Join("|", invoice.Ma_so_thue, invoice.Ky_hieu_ma_so, invoice.Ky_hieu_hoa_don, invoice.So_hoa_don);
        }

        // Gọi trong lock. File không có thì trả bản đồ rỗng; file hỏng thì ném InvalidDataException.
        private Dictionary<string, List<string>> Load(string path)
        {
            var info = new FileInfo(path);
            if (!info.Exists) return new Dictionary<string, List<string>>(StringComparer.Ordinal);
            if (_cache.TryGetValue(path, out var hit) && hit.WriteUtc == info.LastWriteTimeUtc && hit.Length == info.Length)
                return hit.Data;
            if (_corrupt.TryGetValue(path, out var bad) && bad.WriteUtc == info.LastWriteTimeUtc && bad.Length == info.Length)
                throw CorruptFile(path, null); // đã biết hỏng: không parse lại

            Dictionary<string, List<string>>? data;
            try
            {
                data = JsonSerializer.Deserialize<Dictionary<string, List<string>>>(File.ReadAllText(path, Encoding.UTF8), JsonOptions);
            }
            catch (JsonException ex)
            {
                throw MarkCorrupt(path, info, ex);
            }
            if (data == null || data.Values.Any(v => v == null || v.Any(p => p == null)))
                throw MarkCorrupt(path, info, null);

            data = new Dictionary<string, List<string>>(data, StringComparer.Ordinal);
            _cache[path] = new CacheEntry(info.LastWriteTimeUtc, info.Length, data);
            return data;
        }

        private InvalidDataException MarkCorrupt(string path, FileInfo info, Exception? inner)
        {
            _corrupt[path] = (info.LastWriteTimeUtc, info.Length);
            _cache.Remove(path);
            _problems.Add($"File chi tiết hóa đơn bị hỏng {Describe(path)}: chi tiết trong file này không đọc được. Bấm Đồng bộ (tick \"Chi tiết dòng hàng hóa\") để lấy lại; file hỏng sẽ được đổi tên.");
            return CorruptFile(path, inner);
        }

        private static InvalidDataException CorruptFile(string path, Exception? inner)
        {
            string name = Path.GetFileName(path);
            string company = Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(path)) ?? "");
            var ex = new InvalidDataException($"File chi tiết hóa đơn bị hỏng: {DetailsDirName}\\{name} (MST {company})", inner);
            // Tên kèm thư mục con để không nhầm với file tháng cùng tên của kho HĐ
            ex.Data[LocalInvoiceStore.CorruptFileKey] = DetailsDirName + "\\" + name;
            return ex;
        }
    }
}
