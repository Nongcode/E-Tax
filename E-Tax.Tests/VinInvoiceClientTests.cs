using E_Tax;

namespace E_Tax.Tests
{
    /// <summary>Phần thuần của client VinInvoice: đọc cluster của tài khoản và id hóa đơn để tải file gốc.</summary>
    public sealed class VinInvoiceClientTests
    {
        [Theory]
        [InlineData("{\"id\":1,\"invoiceCluster\":\"cluster8\"}", "cluster8")]
        [InlineData("{\"data\":{\"user\":{\"invoiceCluster\":\"cluster12\"}}}", "cluster12")]
        [InlineData("{\"invoiceCluster\":\"../../evil\"}", null)]
        [InlineData("{\"invoiceCluster\":null}", null)]
        [InlineData("{}", null)]
        [InlineData("khong phai json", null)]
        public void FindCluster(string json, string? expected) =>
            Assert.Equal(expected, VinInvoiceClient.FindCluster(json));

        // adjustmentType của SInvoice (lấy từ mã trang web, 2026-12-04) → nhãn trên web và mã trạng thái chung của app
        [Theory]
        [InlineData("1", "Đã phát hành", 1)]
        [InlineData("3", "Hóa đơn thay thế", 2)]
        [InlineData("5", "Hóa đơn điều chỉnh thông tin", 3)]
        [InlineData("8", "Hóa đơn điều chỉnh nhiều yếu tố", 3)]
        [InlineData("9", "Hóa đơn điều chỉnh tiền", 3)]
        [InlineData("7", "Hóa đơn xóa bỏ", 6)]
        [InlineData(null, "Đã phát hành", 1)]
        public void AdjustmentType_MapsToWebLabelAndCommonStatus(string? code, string label, int status)
        {
            var item = Item(code);
            var r = VinInvoiceClient.ToSearchResult(item);
            Assert.Equal(label, VinInvoiceClient.AdjustmentLabel(code));
            Assert.Equal(status, r.Trang_thai_hoa_don);
            Assert.Equal(code ?? "1", r.Ma_dieu_chinh_nguon);
        }

        // Hóa đơn gốc bị điều chỉnh/thay thế trên SInvoice vẫn trả adjustmentType="1", phân biệt bằng adjustedStatus (1/2/3)
        [Theory]
        [InlineData("1", 1, "adj:1", "Bị điều chỉnh thông tin", 5)]
        [InlineData("1", 2, "adj:2", "Bị điều chỉnh tiền", 5)]
        [InlineData("1", 3, "adj:3", "Bị thay thế", 4)]
        [InlineData("1", 0, "1", "Đã phát hành", 1)]
        public void AdjustedStatus_OverridesAdjustmentTypeForOriginalInvoice(
            string adjType, int adjustedStatus, string expectedCode, string expectedLabel, int expectedStatus)
        {
            var item = Item(adjType) with { AdjustedStatus = adjustedStatus };
            var r = VinInvoiceClient.ToSearchResult(item);
            Assert.Equal(expectedCode, r.Ma_dieu_chinh_nguon);
            Assert.Equal(expectedLabel, VinInvoiceClient.AdjustmentLabel(r.Ma_dieu_chinh_nguon));
            Assert.Equal(expectedStatus, r.Trang_thai_hoa_don);
        }

        [Fact]
        public void ToSearchResult_KeepsTemplateAndOriginalInvoice()
        {
            var r = VinInvoiceClient.ToSearchResult(Item("9") with { TemplateCode = "1/001", OriginalInvoiceNo = "C26TMK196" });
            Assert.Equal("1/001", r.Mau_hoa_don);
            Assert.Equal(1, r.Ky_hieu_ma_so);
            Assert.Equal("C26TMK196", r.Hoa_don_lien_quan);
        }

        private static VinInvoiceItem Item(string? adjustmentType) => new(
            Id: 1, InvoiceSeri: "C26TMK", InvoiceNumber: 206, InvoiceNo: "C26TMK206", IssueDate: "2026-12-04T07:34:05Z",
            TemplateCode: "1/001", BuyerTaxCode: null, BuyerUnitName: "A", TotalAmountWithoutVAT: 1, TotalVATAmount: 0,
            TotalAmountWithVAT: 1, TenantTaxCode: "0109825288", InvoiceStatus: 1, CurrencyCode: "VND")
            { AdjustmentType = adjustmentType };

        // ── Hết phiên: tự đăng nhập lại ──

        private const string LoginUser = "{\"data\":{\"tenantBranchId\":5,\"tenantTaxCode\":\"0109825288\",\"name\":\"A\"}}";
        private const string OnePage = "{\"data\":{\"content\":[{\"id\":9,\"invoiceSeri\":\"C26TMK\",\"invoiceNumber\":1}],\"totalPages\":1,\"totalElements\":1}}";

        /// <summary>Máy chủ giả: định tuyến theo đường dẫn, đếm số lần gọi.</summary>
        private sealed class FakeServer : HttpMessageHandler
        {
            public Func<string, (int, string)> Route = _ => (404, "");
            public List<string> Calls { get; } = [];
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
            {
                string path = req.RequestUri!.AbsolutePath;
                Calls.Add(path);
                var (code, body) = Route(path);
                return Task.FromResult(new HttpResponseMessage((System.Net.HttpStatusCode)code) { Content = new StringContent(body) });
            }
        }

        private static async Task<(VinInvoiceClient, FakeServer)> LoggedIn(Func<string, int, (int, string)?> search)
        {
            var srv = new FakeServer();
            bool expired = false;
            int searches = 0;
            srv.Route = path =>
            {
                if (path.EndsWith("/auth/login")) { expired = false; return (200, "{}"); }
                if (path.EndsWith("/einvoiceuaa/api/account")) return expired ? (401, "") : (200, "{\"invoiceCluster\":\"cluster8\"}");
                if (path.EndsWith("/get-login-user")) return (200, LoginUser);
                if (path.EndsWith("/invoice/search"))
                {
                    var r = search(path, searches++);
                    if (r is { } x) { if (x.Item1 == 401 || x.Item1 == 500 && x.Item2 == "expire") expired = true; return x.Item2 == "expire" ? (x.Item1, "") : x; }
                    return (200, OnePage);
                }
                return (404, "");
            };
            var c = new VinInvoiceClient(srv);
            Assert.True(await c.LoginAsync("u", "p"));
            srv.Calls.Clear();
            return (c, srv);
        }

        [Fact]
        public async Task Search_SessionExpired500_RelogsInAndRetries()
        {
            var logs = new List<string>();
            var (c, srv) = await LoggedIn((_, n) => n == 0 ? (500, "expire") : null);
            c.Log = logs.Add;
            var items = await c.GetSoldInvoicesAsync(new DateTime(2026, 12, 1), new DateTime(2026, 12, 31, 23, 59, 59));
            Assert.Single(items);
            Assert.Equal(1, srv.Calls.Count(p => p.EndsWith("/auth/login")));
            Assert.Contains(logs, l => l.Contains("hết hạn"));
            Assert.DoesNotContain(logs, l => l.Contains("\"p\"") || l.Contains(" p "));
        }

        [Fact]
        public async Task Search_500WhileSessionAlive_ReportsServerMessage_NoRelogin()
        {
            var (c, srv) = await LoggedIn((_, _) => (500, "{\"title\":\"Internal Server Error\",\"message\":\"error.http.500\"}"));
            var ex = await Assert.ThrowsAsync<VinInvoiceException>(() =>
                c.GetSoldInvoicesAsync(new DateTime(2026, 12, 1), new DateTime(2026, 12, 31)));
            Assert.False(ex.SessionExpired);
            Assert.Contains("error.http.500", ex.Message);
            Assert.DoesNotContain(srv.Calls, p => p.EndsWith("/auth/login"));
        }

        [Fact]
        public async Task Search_ReloginFails_ThrowsSessionExpired()
        {
            var (c, srv) = await LoggedIn((_, _) => (401, ""));
            var route = srv.Route;
            srv.Route = p => p.EndsWith("/auth/login") ? (401, "") : route(p);
            var ex = await Assert.ThrowsAsync<VinInvoiceException>(() =>
                c.GetSoldInvoicesAsync(new DateTime(2026, 12, 1), new DateTime(2026, 12, 31)));
            Assert.True(ex.SessionExpired);
            Assert.False(c.IsLoggedIn);
        }

        [Fact]
        public async Task Search_QuarterRange_OneRequestPerMonth()
        {
            var (c, srv) = await LoggedIn((_, _) => null);
            var items = await c.GetSoldInvoicesAsync(new DateTime(2026, 7, 1), new DateTime(2026, 9, 30, 23, 59, 59));
            Assert.Equal(3, srv.Calls.Count(p => p.EndsWith("/invoice/search")));
            Assert.Equal(3, items.Count);
        }

        // Tìm tháng 11 từng ra HĐ ngày 01/12: phải gửi mốc giờ VN đổi sang UTC như trang SInvoice
        [Fact]
        public void ToPortalUtc_ConvertsVietnamTimeToUtc()
        {
            Assert.Equal("2026-10-31T17:00:00.000Z", VinInvoiceClient.ToPortalUtc(new DateTime(2026, 11, 1)));
            Assert.Equal("2026-11-30T16:59:59.000Z", VinInvoiceClient.ToPortalUtc(new DateTime(2026, 11, 30, 23, 59, 59)));
            Assert.Equal("2026-11-30T16:59:59.999Z", VinInvoiceClient.ToPortalUtc(new DateTime(2026, 12, 1).AddTicks(-1)));
        }

        [Fact]
        public void SplitByMonth_CoversRangeWithoutGaps()
        {
            var parts = VinInvoiceClient.SplitByMonth(new DateTime(2026, 7, 15), new DateTime(2026, 9, 10, 23, 59, 59));
            Assert.Equal(3, parts.Count);
            Assert.Equal(new DateTime(2026, 7, 15), parts[0].From);
            Assert.Equal(new DateTime(2026, 8, 1), parts[1].From);
            Assert.Equal(new DateTime(2026, 8, 1).AddTicks(-1), parts[0].To);
            Assert.Equal(new DateTime(2026, 9, 10, 23, 59, 59), parts[2].To);
        }

        [Theory]
        [InlineData("{\"message\":\"  Phiên   hết hạn \"}", "Phiên hết hạn")]
        [InlineData("{\"title\":\"Bad\",\"detail\":\"x\"}", "Bad")]
        [InlineData("<html>lỗi</html>", "")]
        [InlineData("", "")]
        public void ServerMessage(string body, string expected) =>
            Assert.Equal(expected, VinInvoiceClient.ServerMessage(body));

        [Theory]
        [InlineData("VIN-819438985", 819438985L)]
        [InlineData("819438985", null)]
        [InlineData("VIN-", null)]
        [InlineData("VIN-abc", null)]
        [InlineData(null, null)]
        public void ParseInvoiceId(string? id, long? expected) =>
            Assert.Equal(expected, VinInvoiceClient.ParseInvoiceId(id));
    }
}
