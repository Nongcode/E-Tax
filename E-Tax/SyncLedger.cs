using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace E_Tax
{
    /// <summary>Phần khoảng ngày chưa được đồng bộ đủ, và mốc đồng bộ cũ nhất trong phần đã phủ.</summary>
    public sealed record SyncCoverage(IReadOnlyList<(DateTime From, DateTime To)> Missing, DateTime? OldestUtc);

    /// <summary>
    /// Sổ mốc đồng bộ: {root}\{mst}\sync.json. Mỗi dòng là một đoạn ngày (theo loại HĐ) đã lấy đủ danh sách từ cổng thuế.
    /// </summary>
    public sealed class SyncLedger
    {
        private const string FileName = "sync.json";

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            WriteIndented = false
        };

        private sealed class Entry
        {
            [JsonPropertyName("loai")]
            public string Loai { get; set; } = "";

            [JsonPropertyName("tu")]
            public string Tu { get; set; } = "";

            [JsonPropertyName("den")]
            public string Den { get; set; } = "";

            [JsonPropertyName("utc")]
            public DateTime Utc { get; set; }
        }

        private readonly string _root;
        private readonly object _lock = new();

        public SyncLedger(string rootPath)
        {
            if (string.IsNullOrWhiteSpace(rootPath)) throw new ArgumentException("Thư mục gốc không hợp lệ.", nameof(rootPath));
            _root = Path.GetFullPath(rootPath);
        }

        public void Record(string ownTaxCode, string invoiceTypeLabel, DateTime from, DateTime to, DateTime syncedUtc)
        {
            string path = FilePath(ownTaxCode);
            if (to.Date < from.Date) throw new ArgumentException("Khoảng ngày không hợp lệ: đến ngày nhỏ hơn từ ngày.");
            lock (_lock)
            {
                var entries = Load(path);
                entries.Add(new Entry
                {
                    Loai = invoiceTypeLabel ?? "",
                    Tu = from.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Den = to.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Utc = DateTime.SpecifyKind(syncedUtc, DateTimeKind.Utc)
                });
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                LocalInvoiceStore.WriteAtomic(path, JsonSerializer.Serialize(entries, JsonOptions));
            }
        }

        public SyncCoverage Coverage(string ownTaxCode, string invoiceTypeLabel, DateTime from, DateTime to)
        {
            string path = FilePath(ownTaxCode);
            DateTime start = from.Date, end = to.Date;
            if (end < start) return new SyncCoverage(Array.Empty<(DateTime, DateTime)>(), null);

            List<(DateTime From, DateTime To, DateTime Utc)> segments;
            lock (_lock)
            {
                segments = Load(path)
                    .Where(e => string.Equals(e.Loai, invoiceTypeLabel ?? "", StringComparison.Ordinal))
                    .Select(e => (From: ParseDay(e.Tu, path), To: ParseDay(e.Den, path), e.Utc))
                    .ToList();
            }

            var missing = new List<(DateTime From, DateTime To)>();
            DateTime? oldest = null;
            DateTime? runStart = null;
            for (DateTime day = start; day <= end; day = day.AddDays(1))
            {
                // Mỗi ngày lấy lần đồng bộ mới nhất phủ ngày đó
                DateTime? newest = null;
                foreach (var s in segments)
                    if (s.From <= day && day <= s.To && (newest == null || s.Utc > newest)) newest = s.Utc;

                if (newest == null)
                {
                    runStart ??= day;
                    continue;
                }
                if (runStart != null)
                {
                    missing.Add((runStart.Value, day.AddDays(-1)));
                    runStart = null;
                }
                if (oldest == null || newest < oldest) oldest = newest;
            }
            if (runStart != null) missing.Add((runStart.Value, end));
            return new SyncCoverage(missing, oldest);
        }

        private string FilePath(string ownTaxCode)
        {
            if (!LocalInvoiceStore.IsValidTaxCode(ownTaxCode))
                throw new ArgumentException("Mã số thuế doanh nghiệp không hợp lệ.", nameof(ownTaxCode));
            return Path.Combine(_root, ownTaxCode, FileName);
        }

        private static DateTime ParseDay(string text, string path)
        {
            if (DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return d;
            throw CorruptFile(path, null);
        }

        private static bool IsDay(string? text) =>
            DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

        private static List<Entry> Load(string path)
        {
            if (!File.Exists(path)) return new List<Entry>();
            List<Entry>? list;
            try
            {
                list = JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(path, Encoding.UTF8), JsonOptions);
            }
            catch (JsonException ex)
            {
                throw CorruptFile(path, ex);
            }
            if (list == null || list.Any(e => e == null || !IsDay(e.Tu) || !IsDay(e.Den))) throw CorruptFile(path, null);
            return list;
        }

        private static InvalidDataException CorruptFile(string path, Exception? inner)
        {
            string name = Path.GetFileName(path);
            string company = Path.GetFileName(Path.GetDirectoryName(path) ?? "");
            var ex = new InvalidDataException($"File mốc đồng bộ bị hỏng: {name} (MST {company})", inner);
            ex.Data[LocalInvoiceStore.CorruptFileKey] = name;
            return ex;
        }
    }
}
