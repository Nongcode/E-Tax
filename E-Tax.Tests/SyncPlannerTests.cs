using E_Tax;

namespace E_Tax.Tests
{
    public class SyncPlannerTests
    {
        private static SearchResult Inv(int so, string loai = "Bán ra") => new()
        {
            Id = "id-" + so, Ma_so_thue = "0101234567", Ky_hieu_ma_so = 1, Ky_hieu_hoa_don = "C26TAA", So_hoa_don = so, Loai_hoa_don = loai
        };

        private static DateTime D(int m, int d) => new DateTime(2026, m, d);
        private static DateTime Utc(int d, int h) => new DateTime(2026, 11, d, h, 0, 0, DateTimeKind.Utc);

        private static SyncCoverage Full(DateTime utc) => new(Array.Empty<(DateTime, DateTime)>(), utc);

        [Fact]
        public void Split_KeepsOrder_AndSeparatesByPredicate()
        {
            var list = new[] { Inv(1), Inv(2), Inv(3), Inv(4) };
            var (have, missing) = SyncPlanner.Split(list, i => i.So_hoa_don % 2 == 0);
            Assert.Equal(new int?[] { 2, 4 }, have.Select(i => i.So_hoa_don));
            Assert.Equal(new int?[] { 1, 3 }, missing.Select(i => i.So_hoa_don));
        }

        [Fact]
        public void Split_SkipsNullItems()
        {
            var (have, missing) = SyncPlanner.Split(new SearchResult?[] { null, Inv(1) }!, _ => false);
            Assert.Empty(have);
            Assert.Single(missing);
        }

        // "Tất cả": cùng HĐ ở cả Bán ra và Mua vào chỉ lấy chi tiết một lần; HĐ thiếu khóa tra cứu bị bỏ
        [Fact]
        public void DistinctByLookupKey_KeepsFirst_DropsNoKey()
        {
            var sold = Inv(1, "Bán ra");
            var bought = Inv(1, "Mua vào");
            var list = new[] { sold, bought, Inv(2), new SearchResult { Id = "x" } };
            var distinct = SyncPlanner.DistinctByLookupKey(list);
            Assert.Equal(new[] { sold, list[2] }, distinct);
        }

        [Fact]
        public void TypeLabels_FollowScope()
        {
            Assert.Equal(new[] { "Bán ra" }, SyncPlanner.TypeLabels(new SearchScope(Bought: false, Sold: true)));
            Assert.Equal(new[] { "Mua vào" }, SyncPlanner.TypeLabels(new SearchScope(Bought: true, Sold: false)));
            Assert.Equal(new[] { "Bán ra", "Mua vào" }, SyncPlanner.TypeLabels(new SearchScope(Bought: true, Sold: true)));
        }

        [Theory]
        [InlineData(true, true, "01/10/2026 → 31/10/2026 · Tất cả")]
        [InlineData(false, true, "01/10/2026 → 31/10/2026 · Bán ra")]
        [InlineData(true, false, "01/10/2026 → 31/10/2026 · Mua vào")]
        public void RangeText_ShowsDatesAndKind(bool bought, bool sold, string expected)
        {
            Assert.Equal(expected, SyncPlanner.RangeText(D(10, 1), D(10, 31), new SearchScope(bought, sold)));
        }

        [Fact]
        public void DescribeCoverage_AllCovered_ShowsOldestTime()
        {
            var (text, complete) = SyncPlanner.DescribeCoverage(new[]
            {
                ("Bán ra", Full(Utc(20, 3))),
                ("Mua vào", Full(Utc(25, 8)))
            });
            Assert.True(complete);
            Assert.Equal("Đồng bộ lúc " + Utc(20, 3).ToLocalTime().ToString("HH:mm dd/MM"), text);
        }

        [Fact]
        public void DescribeCoverage_PartlyMissing_ListsMissingRanges_AndAsksToSync()
        {
            var partial = new SyncCoverage(new[] { (D(10, 16), D(10, 31)) }, Utc(20, 3));
            var none = new SyncCoverage(new[] { (D(10, 5), D(10, 5)) }, null);
            var (text, complete) = SyncPlanner.DescribeCoverage(new[] { ("Bán ra", partial), ("Mua vào", none) });
            Assert.False(complete);
            Assert.Contains("chưa đồng bộ đủ", text);
            Assert.Contains("Bán ra 16/10/2026 → 31/10/2026", text);
            Assert.Contains("Mua vào 05/10/2026", text);
            Assert.Contains("bấm Đồng bộ để lấy từ cổng thuế", text);
        }

        [Fact]
        public void DescribeCoverage_OneTypeCovered_OtherMissing_IsIncomplete()
        {
            var (text, complete) = SyncPlanner.DescribeCoverage(new[]
            {
                ("Bán ra", Full(Utc(20, 3))),
                ("Mua vào", new SyncCoverage(new[] { (D(10, 1), D(10, 31)) }, null))
            });
            Assert.False(complete);
            Assert.DoesNotContain("Bán ra", text);
            Assert.Contains("Mua vào 01/10/2026 → 31/10/2026", text);
        }

        // Bảng kê/tờ khai lọc cảnh báo theo tiền tố "Bán ra"/"Mua vào": mỗi loại thiếu một dòng, loại đủ không có dòng
        [Fact]
        public void CoverageWarnings_OnePerIncompleteType_PrefixedWithLabel()
        {
            var warnings = SyncPlanner.CoverageWarnings(new[]
            {
                ("Bán ra", Full(Utc(20, 3))),
                ("Mua vào", new SyncCoverage(new[] { (D(10, 1), D(10, 3)), (D(10, 9), D(10, 9)) }, null))
            });
            var single = Assert.Single(warnings);
            Assert.StartsWith("Mua vào: ", single);
            Assert.Contains("01/10/2026 → 03/10/2026", single);
            Assert.Contains("09/10/2026", single);
        }

        [Fact]
        public void MissingDetailsNotice_CountsInvoices()
        {
            Assert.Equal("3 HĐ chưa có chi tiết dòng hàng (chưa đồng bộ chi tiết).", SyncPlanner.MissingDetailsNotice(3));
        }

        [Fact]
        public void FetchQuestion_NamesPartAndCount()
        {
            Assert.Equal("Chưa đồng bộ file gốc của 2 HĐ. Lấy từ cổng thuế bây giờ?", SyncPlanner.FetchQuestion("file gốc", 2));
        }

        [Theory]
        [InlineData(0, 0, false, false, true)]
        [InlineData(1, 0, false, false, false)]
        [InlineData(0, 1, false, false, false)]
        [InlineData(0, 0, true, false, false)]
        [InlineData(0, 0, false, true, false)]
        public void CanRecord_OnlyWhenListComplete(int failed, int warnings, bool cancelled, bool rejected, bool expected)
        {
            Assert.Equal(expected, SyncPlanner.CanRecord(failed, warnings, cancelled, rejected));
        }

        [Fact]
        public void ListInvoices_ShowsSymbolAndNumber_Truncates()
        {
            var many = Enumerable.Range(1, 25).Select(i => Inv(i)).ToList();
            string text = SyncPlanner.ListInvoices(many, max: 20);
            Assert.StartsWith("C26TAA-1", text);
            Assert.Contains("C26TAA-20", text);
            Assert.DoesNotContain("C26TAA-21", text);
            Assert.EndsWith("… và 5 HĐ khác", text);
        }
    }
}
