using E_Tax;

namespace E_Tax.Tests
{
    public sealed class EasyInvoiceClientTests
    {
        [Theory]
        [InlineData("0109825288.easyinvoice.com.vn", "https://0109825288.easyinvoice.com.vn")]
        [InlineData("https://0109825288.easyinvoice.com.vn/Account/LogOn?ReturnUrl=%2f", "https://0109825288.easyinvoice.com.vn")]
        [InlineData("https://0109825288.softdreams.vn/", "https://0109825288.softdreams.vn")]
        [InlineData("0109825288", "https://0109825288.easyinvoice.com.vn")]
        [InlineData(" 0109825288-001 ", "https://0109825288-001.easyinvoice.com.vn")]
        public void NormalizeBaseUrl_StripsPathAndEnsuresScheme(string raw, string expected) =>
            Assert.Equal(expected, EasyInvoiceClient.NormalizeBaseUrl(raw));

        [Theory]
        [InlineData("Đã phát hành", "Hợp lệ", "easy:1", 1)]
        [InlineData("Đã phát hành", "Không hợp lệ", "easy:khl", null)]
        [InlineData("Đã phát hành (TT)", "Hợp lệ", "easy:tt", 2)]
        [InlineData("Đã phát hành (ĐC)", "Hợp lệ", "easy:dc", 3)]
        [InlineData("Bị thay thế", "Hợp lệ", "easy:btt", 4)]
        [InlineData("Bị thay thế (TT)", "Hợp lệ", "easy:btt", 4)]
        [InlineData("Bị điều chỉnh", "Hợp lệ", "easy:bdc", 5)]
        [InlineData("Đã hủy", "Hợp lệ", "easy:huy", 6)]
        public void MapStatus_HandlesAllRealEasyInvoiceStatuses(string statusText, string cqt, string expectedCode, int? expectedCommon)
        {
            var (code, common) = EasyInvoiceClient.MapStatus(statusText, cqt);
            Assert.Equal(expectedCode, code);
            Assert.Equal(expectedCommon, common);
        }

        [Fact]
        public void ParsePatterns_And_SelectPatternsForRange()
        {
            string html = """
                <select name="Pattern">
                  <option value="1C26TMT">1C26TMT</option>
                  <option value="1C25TMT">1C25TMT</option>
                  <option value="1C24TMT">1C24TMT</option>
                </select>
                """;
            var patterns = EasyInvoiceClient.ParsePatterns(html);
            Assert.Equal(new[] { "1C26TMT", "1C25TMT", "1C24TMT" }, patterns);

            var for2026 = EasyInvoiceClient.SelectPatternsForRange(patterns, new DateTime(2026, 7, 1), new DateTime(2026, 9, 30));
            Assert.Equal(new[] { "1C26TMT" }, for2026);
        }

        [Fact]
        public void ParseInvoiceRows_SkipsDraftsAndParsesNegativeAdjustments()
        {
            string html = """
                <tbody>
                  <tr>
                    <td>1</td><td></td><td>Khách nháp</td><td></td><td></td><td>03/10/2026</td><td>100.000</td>
                    <td>Mới tạo lập</td><td>admin</td><td></td><td></td><td></td>
                  </tr>
                  <tr>
                    <td>2</td><td>491</td><td>Công ty ABC</td><td></td><td></td><td>15/09/2026</td><td>-2.998.080</td>
                    <td>Đã phát hành (ĐC)</td><td>admin</td><td>003CF</td><td>Hợp lệ</td>
                    <td><a onclick="ajxPreview(16463686,'1C26TMT')">Xem</a></td>
                  </tr>
                  <tr>
                    <td>3</td><td>717</td><td>Công ty XYZ</td><td></td><td></td><td>05/10/2026</td><td>5.797.440</td>
                    <td>Đã phát hành</td><td>admin</td><td></td><td>Không hợp lệ</td>
                    <td><input type="checkbox" value="16463999" /></td>
                  </tr>
                </tbody>
                """;

            var rows = EasyInvoiceClient.ParseInvoiceRows(html, "1C26TMT", "0109825288", "MITEK");
            Assert.Equal(2, rows.Count);

            var r1 = EasyInvoiceClient.ToSearchResult(rows[0]);
            Assert.Equal("EASY-16463686", r1.Id);
            Assert.Equal(1, r1.Ky_hieu_ma_so);
            Assert.Equal("C26TMT", r1.Ky_hieu_hoa_don);
            Assert.Equal(491, r1.So_hoa_don);
            Assert.Equal(-2998080m, r1.Tong_tien_thanh_toan);
            Assert.Equal(3, r1.Trang_thai_hoa_don);
            Assert.Equal("easy:dc", r1.Ma_dieu_chinh_nguon);

            var r2 = EasyInvoiceClient.ToSearchResult(rows[1]);
            Assert.Equal("EASY-16463999", r2.Id);
            Assert.Null(r2.Trang_thai_hoa_don);
            Assert.Equal("easy:khl", r2.Ma_dieu_chinh_nguon);
        }

        [Fact]
        public void ParseInvoiceRows_HandlesNestedTables_UnclosedTags_AndThCells()
        {
            string html = """
                <table>
                  <thead>
                    <tr>
                      <th>Stt</th><th>Số</th><th>Tên khách hàng</th><th>Mã KH</th><th>KH xem</th>
                      <th>Ngày tạo</th><th>Tổng tiền</th><th>Trạng thái</th><th>Người PH</th><th>Mã CQT</th><th>KQ CQT</th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr>
                      <th>1</th>
                      <td>699
                      <td><table><tr><td>CÔNG TY MIỀN BẮC</td></tr></table></td>
                      <td></td><td>✓</td><td>30/09/2026</td><td>3.720.600</td>
                      <td>Đã phát hành</td><td>admin</td><td>00DF51</td><td>Hợp lệ</td>
                      <td><a data-id="16468888">Xem</a></td>
                  </tbody>
                </table>
                """;

            var rows = EasyInvoiceClient.ParseInvoiceRows(html, "1C26TMT", "0109825288", "MITEK", out string diag);
            Assert.True(rows.Count == 1, $"count={rows.Count}; diag={diag}");
            Assert.Equal(16468888, rows[0].InvId);
            Assert.Equal(699, rows[0].InvoiceNumber);
            Assert.Equal("CÔNG TY MIỀN BẮC", rows[0].BuyerName);
            Assert.Equal(3720600m, rows[0].TotalAmount);
            Assert.Contains("hdr=True", diag);
        }

        [Fact]
        public void EnrichFromXml_PopulatesBuyerTaxAndVatAmounts()
        {
            string xml = """
                <HDon><DLHDon><NDHDon>
                  <NBan><Ten>CÔNG TY MITEK</Ten></NBan>
                  <NMua><MST>0101234567</MST></NMua>
                  <TToan><TgTCThue>1000000</TgTCThue><TgTThue>80000</TgTThue><TgTTTBSo>1080000</TgTTTBSo></TToan>
                </NDHDon></DLHDon></HDon>
                """;
            var inv = new SearchResult { Id = "EASY-1" };
            EasyInvoiceClient.EnrichFromXml(inv, System.Text.Encoding.UTF8.GetBytes(xml));
            Assert.Equal("0101234567", inv.Ma_so_thue_nguoi_mua);
            Assert.Equal(1000000m, inv.Tong_tien_chua_thue);
            Assert.Equal(80000m, inv.Tong_tien_thue);
            Assert.Equal(1080000m, inv.Tong_tien_thanh_toan);
        }
    }
}
