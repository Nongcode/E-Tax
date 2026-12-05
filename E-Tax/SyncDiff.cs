using System.Text.Json;

namespace E_Tax
{
    internal sealed record StatusChange(string Type, string Invoice, string Seller, string From, string To);

    internal sealed record SyncDiffResult(int Added, int OtherChanged, int Unchanged, IReadOnlyList<StatusChange> StatusChanges);

    /// <summary>
    /// So hóa đơn vừa lấy từ cổng với bản đã có trên máy (trước khi lưu) để báo người dùng phần thay đổi.
    /// Nội dung hóa đơn không sửa được sau khi ký; thay đổi thường gặp là trạng thái (bị thay thế / điều chỉnh / hủy).
    /// </summary>
    internal static class SyncDiff
    {
        public static string StatusLabel(int? code) => code switch
        {
            1 => "Hợp lệ",
            2 => "Thay thế",
            3 => "Điều chỉnh",
            4 => "Bị thay thế",
            5 => "Bị điều chỉnh",
            6 => "Đã hủy",
            _ => "Không rõ",
        };

        private static string Key(SearchResult i) => (i.Loai_hoa_don ?? "") + "|" + InvoiceSearchResults.KeyOf(i);

        public static SyncDiffResult Compare(IEnumerable<SearchResult> existing, IEnumerable<SearchResult> fetched)
        {
            var old = new Dictionary<string, SearchResult>(StringComparer.Ordinal);
            foreach (var i in existing) old[Key(i)] = i;

            int added = 0, other = 0, unchanged = 0;
            var changes = new List<StatusChange>();
            foreach (var now in fetched)
            {
                if (!old.TryGetValue(Key(now), out var before))
                {
                    added++;
                    continue;
                }
                if (before.Trang_thai_hoa_don != now.Trang_thai_hoa_don)
                {
                    changes.Add(new StatusChange(
                        now.Loai_hoa_don ?? "",
                        $"{now.Ky_hieu_hoa_don}-{now.So_hoa_don}",
                        (now.Loai_hoa_don == "Mua vào" ? now.Thong_tin_hoa_don : now.Ten_nguoi_mua) ?? "",
                        StatusLabel(before.Trang_thai_hoa_don),
                        StatusLabel(now.Trang_thai_hoa_don)));
                }
                else if (JsonSerializer.Serialize(before) != JsonSerializer.Serialize(now))
                {
                    other++;
                }
                else
                {
                    unchanged++;
                }
            }
            return new SyncDiffResult(added, other, unchanged, changes);
        }
    }
}
