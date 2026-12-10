using ClosedXML.Excel;
using E_Tax;

namespace E_Tax.Tests
{
    public class AccountingTemplatesTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "etax-tpl-" + Guid.NewGuid());

        public AccountingTemplatesTests() => Directory.CreateDirectory(_dir);

        public void Dispose()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private string FilePath(string name) => Path.Combine(_dir, name);

        private static InvoiceDetailItem SampleItem(string loai = "Bán ra") => new()
        {
            STT = 1,
            LoaiHoaDon = loai,
            KyHieuHD = "C26TQH",
            SoHD = 2,
            NgayHD = "29/01/2026",
            MSTNguoiBan = "0110443702",
            TenNguoiBan = "Công ty Bán",
            MSTNguoiMua = "0102392885-002",
            TenNguoiMua = "Công ty Mua",
            TenSanPham = "Móc khóa con rùa",
            DonViTinh = "Chiếc",
            SoLuong = 2m,
            DonGia = 37037m,
            ThanhTien = 74074m,
            DoanhSoChuaThue = 74074m,
            ThueSuat = "8%",
            TienThueGTGT = 5926m,
            TongTienThanhToan_HD = 80000m,
            TrangThaiHD = 1
        };

        [Fact]
        public void MisaBanRa_MatchesRealSheetAndHeaders()
        {
            var path = FilePath("misa_banra.xlsx");
            AccountingTemplates.Export(AccountingSoftware.MisaBanRa, new[] { SampleItem("Bán ra") }, path);

            using var wb = new XLWorkbook(path);
            Assert.True(wb.TryGetWorksheet("Chứng từ bán hàng", out var ws));
            Assert.Equal("Hiển thị trên sổ", ws.Cell(1, 1).GetString());
            Assert.Equal("Ngày hạch toán (*)", ws.Cell(1, 8).GetString());
            Assert.Equal("Ghi chú HĐ (không nhập khẩu)", ws.Cell(1, 58).GetString());
            Assert.Equal("0102392885-002", ws.Cell(2, 17).GetString());
            Assert.Equal("8", ws.Cell(2, 45).GetString());
            Assert.Equal("33311", ws.Cell(2, 49).GetString());
        }

        [Fact]
        public void MisaMuaVao_MatchesRealSheetAndHeaders()
        {
            var path = FilePath("misa_muavao.xlsx");
            AccountingTemplates.Export(AccountingSoftware.MisaMuaVao, new[] { SampleItem("Mua vào") }, path);

            using var wb = new XLWorkbook(path);
            Assert.True(wb.TryGetWorksheet("Chứng từ mua hàng nhập kho", out var ws));
            Assert.Equal("Ngày hạch toán (*)", ws.Cell(1, 5).GetString());
            Assert.Equal("Số phiếu nhập (*)", ws.Cell(1, 7).GetString());
            Assert.Equal("0110443702", ws.Cell(2, 13).GetString());
            Assert.Equal("1331", ws.Cell(2, 40).GetString());
        }

        [Fact]
        public void FastBanRa_And_MuaVao_HeadersStartAtRow5()
        {
            var banPath = FilePath("fast_banra.xlsx");
            AccountingTemplates.Export(AccountingSoftware.FastBanRa, new[] { SampleItem("Bán ra") }, banPath);
            using (var wb = new XLWorkbook(banPath))
            {
                Assert.True(wb.TryGetWorksheet("HĐ Bán Hàng", out var ws));
                Assert.Equal("* Mã khách", ws.Cell(5, 1).GetString());
                Assert.Equal("08", ws.Cell(6, 20).GetString());
                Assert.Equal("33311", ws.Cell(6, 24).GetString());
            }

            var muaPath = FilePath("fast_muavao.xlsx");
            AccountingTemplates.Export(AccountingSoftware.FastMuaVao, new[] { SampleItem("Mua vào") }, muaPath);
            using (var wb = new XLWorkbook(muaPath))
            {
                Assert.True(wb.TryGetWorksheet("HĐ Mua Hàng", out var ws));
                Assert.Equal("* Mã ncc", ws.Cell(5, 1).GetString());
                Assert.Equal("08", ws.Cell(6, 34).GetString());
                Assert.Equal("1331", ws.Cell(6, 35).GetString());
            }
        }

        [Fact]
        public void SmartPro_MatchesSmartKtscOkSheet()
        {
            var path = FilePath("smartpro.xlsx");
            AccountingTemplates.Export(AccountingSoftware.SmartPro, new[] { SampleItem("Bán ra"), SampleItem("Mua vào") }, path);

            using var wb = new XLWorkbook(path);
            Assert.True(wb.TryGetWorksheet("Smart_KTSC_OK", out var ws));
            Assert.Equal("NIBOT_GHICHU", ws.Cell(1, 1).GetString());
            Assert.Equal("GUID", ws.Cell(1, 46).GetString());
            Assert.Equal("33311", ws.Cell(2, 31).GetString());
            Assert.Equal("1331", ws.Cell(3, 31).GetString());
        }

        [Fact]
        public void ExportAuto_MixedSoldAndBought_SplitsIntoBothSheetsForMisaAndFast()
        {
            var mixed = new[] { SampleItem("Bán ra"), SampleItem("Mua vào") };

            var misaPath = FilePath("misa_auto.xlsx");
            AccountingTemplates.ExportAuto("MISA", mixed, misaPath);
            using (var wb = new XLWorkbook(misaPath))
            {
                Assert.True(wb.TryGetWorksheet("Chứng từ bán hàng", out _));
                Assert.True(wb.TryGetWorksheet("Chứng từ mua hàng nhập kho", out _));
            }

            var fastPath = FilePath("fast_auto.xlsx");
            AccountingTemplates.ExportAuto("FAST", mixed, fastPath);
            using (var wb = new XLWorkbook(fastPath))
            {
                Assert.True(wb.TryGetWorksheet("HĐ Bán Hàng", out _));
                Assert.True(wb.TryGetWorksheet("HĐ Mua Hàng", out _));
            }
        }
    }
}
