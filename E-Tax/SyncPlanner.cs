using System.Globalization;

namespace E_Tax
{
    /// <summary>
    /// Logic thuần của luồng Đồng bộ / Tìm kiếm trong máy: tách HĐ đã có và còn thiếu dữ liệu, dựng câu thông báo mốc đồng bộ,
    /// quyết định có ghi mốc hay không. Không đụng giao diện, kho hay mạng.
    /// </summary>
    internal static class SyncPlanner
    {
        public const string SoldLabel = "Bán ra";
        public const string BoughtLabel = "Mua vào";

        /// <summary>Tách danh sách theo <paramref name="has"/> (giữ thứ tự); phần tử null bị bỏ.</summary>
        public static (List<SearchResult> Have, List<SearchResult> Missing) Split(IEnumerable<SearchResult> invoices, Func<SearchResult, bool> has)
        {
            var have = new List<SearchResult>();
            var missing = new List<SearchResult>();
            foreach (var invoice in invoices)
            {
                if (invoice == null) continue;
                (has(invoice) ? have : missing).Add(invoice);
            }
            return (have, missing);
        }

        /// <summary>
        /// Mỗi HĐ thật một lần theo khóa tra cứu (MST người bán, ký hiệu mẫu số, ký hiệu, số), giữ phần tử đầu; HĐ thiếu khóa bị bỏ.
        /// Dùng trước khi lấy chi tiết: "Tất cả" có thể chứa cùng HĐ ở cả Bán ra và Mua vào.
        /// </summary>
        public static List<SearchResult> DistinctByLookupKey(IEnumerable<SearchResult> invoices)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var result = new List<SearchResult>();
            foreach (var invoice in invoices)
            {
                if (invoice == null || !invoice.HasLookupKeys()) continue;
                if (seen.Add($"{invoice.Ma_so_thue}|{invoice.Ky_hieu_ma_so}|{invoice.Ky_hieu_hoa_don}|{invoice.So_hoa_don}")) result.Add(invoice);
            }
            return result;
        }

        /// <summary>Nhãn loại HĐ (như trong kho và sổ mốc) theo chiều đang chọn: Bán ra trước, Mua vào sau.</summary>
        public static IReadOnlyList<string> TypeLabels(SearchScope scope)
        {
            var labels = new List<string>();
            if (scope.Sold) labels.Add(SoldLabel);
            if (scope.Bought) labels.Add(BoughtLabel);
            return labels;
        }

        /// <summary>"01/10/2026 → 31/10/2026 · Tất cả" cho tiêu đề hộp Đồng bộ.</summary>
        public static string RangeText(DateTime from, DateTime to, SearchScope scope)
        {
            string kind = scope.Sold && scope.Bought ? "Tất cả" : scope.Sold ? SoldLabel : BoughtLabel;
            return $"{Day(from)} → {Day(to)} · {kind}";
        }

        /// <summary>
        /// Câu báo mốc đồng bộ của khoảng đang tìm. Phủ đủ mọi loại: "Đồng bộ lúc HH:mm dd/MM" (mốc cũ nhất, giờ máy).
        /// Thiếu: liệt kê các đoạn thiếu theo loại và nhắc bấm Đồng bộ. Complete = false khi còn đoạn thiếu hoặc không có loại nào.
        /// </summary>
        public static (string Text, bool Complete) DescribeCoverage(IReadOnlyList<(string Label, SyncCoverage Coverage)> items)
        {
            var gaps = new List<string>();
            DateTime? oldest = null;
            foreach (var (label, coverage) in items)
            {
                foreach (var (from, to) in coverage.Missing)
                    gaps.Add($"{label} {Range(from, to)}");
                if (coverage.OldestUtc is DateTime utc && (oldest == null || utc < oldest)) oldest = utc;
            }
            if (gaps.Count > 0)
                return ($"Khoảng ngày này chưa đồng bộ đủ ({string.Join("; ", gaps)}), bấm Đồng bộ để lấy từ cổng thuế.", false);
            if (oldest == null) return ("", false);
            var local = DateTime.SpecifyKind(oldest.Value, DateTimeKind.Utc).ToLocalTime();
            return ("Đồng bộ lúc " + local.ToString("HH:mm dd/MM", CultureInfo.InvariantCulture), true);
        }

        /// <summary>
        /// Cảnh báo cho bảng kê/tờ khai (tiền tố là nhãn loại HĐ như cảnh báo thiếu của tìm kiếm trên cổng): mỗi loại còn đoạn chưa đồng bộ một dòng.
        /// </summary>
        public static IReadOnlyList<string> CoverageWarnings(IReadOnlyList<(string Label, SyncCoverage Coverage)> items) =>
            items.Where(i => i.Coverage.Missing.Count > 0)
                .Select(i => $"{i.Label}: chưa đồng bộ đủ ({string.Join("; ", i.Coverage.Missing.Select(m => Range(m.From, m.To)))}). Số liệu có thể bị thiếu, hãy bấm Đồng bộ.")
                .ToList();

        private static string Range(DateTime from, DateTime to) => from.Date == to.Date ? Day(from) : $"{Day(from)} → {Day(to)}";

        public static string MissingDetailsNotice(int count) => $"{count} HĐ chưa có chi tiết dòng hàng (chưa đồng bộ chi tiết).";

        public static string FetchQuestion(string part, int count) => $"Chưa đồng bộ {part} của {count} HĐ. Lấy từ cổng thuế bây giờ?";

        /// <summary>Chỉ ghi mốc khi danh sách khoảng đó lấy đủ: không trang lỗi, không cảnh báo thiếu, không hủy, không bị từ chối phiên.</summary>
        public static bool CanRecord(int failedChunks, int completenessWarnings, bool cancelled, bool sessionRejected) =>
            failedChunks == 0 && completenessWarnings == 0 && !cancelled && !sessionRejected;

        /// <summary>"KH-số" của từng HĐ, tối đa <paramref name="max"/> dòng, phần còn lại gộp thành "… và N HĐ khác".</summary>
        public static string ListInvoices(IReadOnlyCollection<SearchResult> invoices, int max = 20)
        {
            var lines = invoices.Take(max).Select(i => $"{i.Ky_hieu_hoa_don}-{i.So_hoa_don}").ToList();
            if (invoices.Count > max) lines.Add($"… và {invoices.Count - max} HĐ khác");
            return string.Join("\n", lines);
        }

        private static string Day(DateTime d) => d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    }
}
