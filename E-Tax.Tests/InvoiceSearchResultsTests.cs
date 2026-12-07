using System.Linq;
using E_Tax;
using Xunit;

namespace E_Tax.Tests
{
    public class InvoiceSearchResultsTests
    {
        private static SearchResult Inv(string? id, string loai, int so, string mst = "0101234567", string kh = "C26TAA") =>
            new SearchResult { Id = id!, Loai_hoa_don = loai, So_hoa_don = so, Ma_so_thue = mst, Ky_hieu_hoa_don = kh, Ky_hieu_ma_so = 1, Ngay_lap = "2026-05-01" };

        [Fact]
        public void LoadFailureMessage_ListsFailedPages_AndNeverSaysNotFound()
        {
            string? msg = InvoiceSearchResults.LoadFailureMessage(new[] { "Mua vào [01/05 - 30/05], Trang 1", "Bán ra [01/05 - 30/05], Trang 1" });
            Assert.NotNull(msg);
            Assert.Contains("Mua vào [01/05 - 30/05], Trang 1", msg);
            Assert.Contains("Bán ra [01/05 - 30/05], Trang 1", msg);
            Assert.DoesNotContain("không tìm thấy", msg!, System.StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void LoadFailureMessage_NoFailure_IsNull() =>
            Assert.Null(InvoiceSearchResults.LoadFailureMessage(System.Array.Empty<string>()));

        [Fact]
        public void Deduplicate_TwoInvoicesWithoutId_StaySeparate()
        {
            var r = InvoiceSearchResults.Deduplicate(new[] { Inv(null, "Mua vào", 1), Inv("", "Mua vào", 2) });
            Assert.Equal(2, r.Count);
        }

        [Fact]
        public void Deduplicate_SameIdInBothTypes_StaysAsTwo()
        {
            var r = InvoiceSearchResults.Deduplicate(new[] { Inv("X", "Bán ra", 1), Inv("X", "Mua vào", 1) });
            Assert.Equal(2, r.Count);
            Assert.Contains(r, x => x.Loai_hoa_don == "Mua vào");
        }

        [Fact]
        public void Deduplicate_TrueDuplicate_IsRemoved()
        {
            var r = InvoiceSearchResults.Deduplicate(new[] { Inv("X", "Mua vào", 1), Inv("X", "Mua vào", 1), Inv(null, "Bán ra", 5), Inv(null, "Bán ra", 5) });
            Assert.Equal(2, r.Count);
        }

        [Theory]
        [InlineData("<html>502 Bad Gateway</html>")]
        [InlineData("")]
        [InlineData("{\"datas\":null,\"total\":null}")]
        [InlineData("{\"datas\":\"x\"}")]
        [InlineData("{\"message\":\"x\"}")]
        public void ParsePage_BadBody_IsFailedNotThrown(string json)
        {
            var (items, isEnd, failed) = InvoiceSearchResults.ParsePage(json);
            Assert.True(failed);
            Assert.False(isEnd);
            Assert.Null(items);
        }

        [Theory]
        [InlineData("{\"datas\":[],\"total\":0}")]
        [InlineData("{\"datas\":null,\"total\":0}")]
        public void ParsePage_EmptyPage_IsEnd(string json)
        {
            var (items, isEnd, failed) = InvoiceSearchResults.ParsePage(json);
            Assert.True(isEnd);
            Assert.False(failed);
            Assert.Null(items);
        }

        [Fact]
        public void ParsePage_WithItems_ReturnsItems()
        {
            var (items, isEnd, failed) = InvoiceSearchResults.ParsePage("{\"datas\":[{\"id\":\"a\"},{\"id\":\"b\"}],\"total\":2}");
            Assert.False(failed);
            Assert.False(isEnd);
            Assert.Equal(2, items!.Count);
        }

        [Fact]
        public void KeyOf_NoId_DiffersByKyHieuMaSo()
        {
            var a = new SearchResult { Ma_so_thue = "0101234567", Ky_hieu_ma_so = 1, Ky_hieu_hoa_don = "C26TAA", So_hoa_don = 1 };
            var b2 = new SearchResult { Ma_so_thue = "0101234567", Ky_hieu_ma_so = 2, Ky_hieu_hoa_don = "C26TAA", So_hoa_don = 1 };
            Assert.NotEqual(InvoiceSearchResults.KeyOf(a), InvoiceSearchResults.KeyOf(b2));
            Assert.Equal(2, InvoiceSearchResults.Deduplicate(new[] { a, b2 }).Count);
        }

        [Theory]
        [InlineData("{\"datas\":[]}", true)]
        [InlineData("{\"datas\":null,\"total\":0}", true)]
        [InlineData("{\"message\":\"x\"}", false)]
        [InlineData("null", false)]
        [InlineData("{\"datas\":null}", false)]
        [InlineData("{\"datas\":null,\"total\":5}", false)]
        [InlineData("not json", false)]
        public void IsEndOfResults(string json, bool expected) =>
            Assert.Equal(expected, InvoiceSearchResults.IsEndOfResults(json));

        // Trang 2 mua vào 11/2026 bị coi là lỗi dù HTTP 200 và có "datas": dữ liệu cổng lệch kiểu so với model
        [Fact]
        public void ParsePage_ToleratesMismatchedFieldTypes()
        {
            const string json = """
                {"datas":[{"id":123,"nbmst":101526991,"khmshdon":"1","khhdon":"C26TRD","shdon":"69245",
                  "tdlap":"2026-11-05T17:00:00Z","nbten":"A","tgtcthue":"1000","tgtthue":100.5,
                  "thttlphi":[{"tlphi":"Phí","tphi":5}],"tgtttbso":1100,"dvtte":"VND","tthai":"1",
                  "kqcht":0,"nmdchi":{"x":1},"ttcktmai":null}],
                 "total":101,"state":"abc","time":12345678901}
                """;

            var (items, isEnd, failed) = InvoiceSearchResults.ParsePage(json);

            Assert.False(failed);
            Assert.False(isEnd);
            var inv = Assert.Single(items!);
            Assert.Equal("123", inv.Id);
            Assert.Equal("101526991", inv.Ma_so_thue);
            Assert.Equal(1, inv.Ky_hieu_ma_so);
            Assert.Equal(69245, inv.So_hoa_don);
            Assert.Equal(1000m, inv.Tong_tien_chua_thue);
            Assert.Equal(1, inv.Trang_thai_hoa_don);
            Assert.Equal("0", inv.Ket_qua_kiem_tra_hoa_don);
            Assert.Null(inv.Thong_tin_lien_quan);
            Assert.Equal(new decimal?[] { 5m }, inv.Tong_tien_phi);
        }

        [Fact]
        public void ParseError_ReportsJsonPath()
        {
            string? err = InvoiceSearchResults.ParseError("{\"datas\":[{\"shdon\":{\"a\":1}}]}");
            Assert.NotNull(err);
            Assert.Contains("shdon", err);
            Assert.Null(InvoiceSearchResults.ParseError("{\"datas\":[]}"));
        }

        // Phản hồi HTTP 500 thật của cổng (log máy khách 2026-12-07)
        private const string DbTimeout = "{\"timestamp\":\"07/12/2026 16:41:20\",\"message\":\"Row retrieval response timeout of 10000, missing responses from nodes: [10.64.159.26]\",\"details\":\"\",\"path\":\"uri=/invoices/sold\",\"requestId\":\"d781d1cf\"}";

        [Fact]
        public void ServerMessage_ReadsPortalMessage()
        {
            Assert.StartsWith("Row retrieval response timeout", InvoiceSearchResults.ServerMessage(DbTimeout));
            Assert.Null(InvoiceSearchResults.ServerMessage("<html>500</html>"));
            Assert.Null(InvoiceSearchResults.ServerMessage(""));
            Assert.Null(InvoiceSearchResults.ServerMessage("{\"datas\":[]}"));
        }

        [Fact]
        public void ExplainServerError_TimeoutIsPortalOverload()
        {
            Assert.Contains("quá tải", InvoiceSearchResults.ExplainServerError(DbTimeout));
            Assert.Contains("cổng thuế báo: Lỗi lạ", InvoiceSearchResults.ExplainServerError("{\"message\":\"Lỗi lạ\"}"));
            Assert.Contains("phía cổng thuế", InvoiceSearchResults.ExplainServerError("<html>"));
        }
    }
}
