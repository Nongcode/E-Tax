using ClosedXML.Excel;
using System.Globalization;

namespace E_Tax
{
    internal enum AccountingSoftware
    {
        MisaBanRa,
        MisaMuaVao,
        FastBanRa,
        FastMuaVao,
        SmartPro
    }

    /// <summary>
    /// Xuất file Excel theo đúng cấu trúc sheet và cột thực tế của MISA, FAST và SmartPro
    /// (đối chiếu từ file mẫu Bán ra / Mua vào).
    /// </summary>
    internal static class AccountingTemplates
    {
        private const string NumberFormat = "#,##0.####";

        public static bool TryResolve(string profileName, bool isSold, out AccountingSoftware software)
        {
            switch (profileName.Trim().ToLowerInvariant())
            {
                case "misa":
                    software = isSold ? AccountingSoftware.MisaBanRa : AccountingSoftware.MisaMuaVao;
                    return true;
                case "misa-banra":
                    software = AccountingSoftware.MisaBanRa;
                    return true;
                case "misa-muavao":
                    software = AccountingSoftware.MisaMuaVao;
                    return true;
                case "fast":
                    software = isSold ? AccountingSoftware.FastBanRa : AccountingSoftware.FastMuaVao;
                    return true;
                case "fast-banra":
                    software = AccountingSoftware.FastBanRa;
                    return true;
                case "fast-muavao":
                    software = AccountingSoftware.FastMuaVao;
                    return true;
                case "smartpro":
                    software = AccountingSoftware.SmartPro;
                    return true;
                default:
                    software = default;
                    return false;
            }
        }

        public static void Export(AccountingSoftware software, IReadOnlyList<InvoiceDetailItem> items, string filePath)
        {
            items = TaxableInvoices.Select(items).Items;
            using var wb = new XLWorkbook();

            switch (software)
            {
                case AccountingSoftware.MisaBanRa:
                    WriteMisaBanRa(wb, items);
                    break;
                case AccountingSoftware.MisaMuaVao:
                    WriteMisaMuaVao(wb, items);
                    break;
                case AccountingSoftware.FastBanRa:
                    WriteFastBanRa(wb, items);
                    break;
                case AccountingSoftware.FastMuaVao:
                    WriteFastMuaVao(wb, items);
                    break;
                case AccountingSoftware.SmartPro:
                    WriteSmartPro(wb, items);
                    break;
            }

            wb.SaveAs(filePath);
        }

        /// <summary>
        /// Tự phân tách Bán ra / Mua vào thành sheet tương ứng trong cùng file (hoặc 1 sheet nếu chỉ có 1 loại).
        /// </summary>
        public static void ExportAuto(string profileName, IReadOnlyList<InvoiceDetailItem> items, string filePath)
        {
            items = TaxableInvoices.Select(items).Items;
            var key = profileName.Trim().ToLowerInvariant();
            if (key == "smartpro")
            {
                Export(AccountingSoftware.SmartPro, items, filePath);
                return;
            }

            var sold = items.Where(i => string.Equals(i.LoaiHoaDon, "Bán ra", StringComparison.OrdinalIgnoreCase)).ToList();
            var bought = items.Where(i => !string.Equals(i.LoaiHoaDon, "Bán ra", StringComparison.OrdinalIgnoreCase)).ToList();
            using var wb = new XLWorkbook();

            if (key == "misa")
            {
                if (sold.Count > 0 || bought.Count == 0) WriteMisaBanRa(wb, sold);
                if (bought.Count > 0) WriteMisaMuaVao(wb, bought);
            }
            else if (key == "fast")
            {
                if (sold.Count > 0 || bought.Count == 0) WriteFastBanRa(wb, sold);
                if (bought.Count > 0) WriteFastMuaVao(wb, bought);
            }
            else
            {
                throw new ArgumentException($"Mẫu không hỗ trợ: {profileName}", nameof(profileName));
            }

            wb.SaveAs(filePath);
        }

        // ── MISA Bán ra: sheet "Chứng từ bán hàng", header dòng 1 ──
        private static readonly string[] MisaBanRaHeaders =
        {
            "Hiển thị trên sổ", "Hình thức bán hàng", "Phương thức thanh toán", "Kiêm phiếu xuất kho",
            "XK vào khu phi thuế quan và các TH được coi như XK", "Lập kèm hóa đơn", "Đã lập hóa đơn",
            "Ngày hạch toán (*)", "Ngày chứng từ (*)", "Số chứng từ (*)", "Số phiếu xuất", "Lý do xuất",
            "Mẫu số HĐ", "Ký hiệu HĐ", "Số hóa đơn", "Ngày hóa đơn", "Mã khách hàng", "Tên khách hàng",
            "Địa chỉ", "Mã số thuế", "Diễn giải", "Nộp vào TK", "NV bán hàng", "Loại tiền", "Tỷ giá",
            "Mã hàng (*)", "Tên hàng", "Hàng khuyến mại", "TK Tiền/Chi phí/Nợ (*)", "TK Doanh thu/Có (*)",
            "ĐVT", "Số lượng", "Đơn giá sau thuế", "Đơn giá", "Thành tiền", "Thành tiền quy đổi",
            "Tỷ lệ CK (%)", "Tiền chiết khấu", "Tiền chiết khấu quy đổi", "TK chiết khấu",
            "Giá tính thuế XK", "% thuế XK", "Tiền thuế XK", "TK thuế XK", "% thuế GTGT",
            "Tỷ lệ tính thuế (Thuế suất KHAC)", "Tiền thuế GTGT", "Tiền thuế GTGT quy đổi", "TK thuế GTGT",
            "HH không TH trên tờ khai thuế GTGT", "Kho", "TK giá vốn", "TK Kho", "Đơn giá vốn", "Tiền vốn",
            "Hàng hóa giữ hộ/bán hộ", "Kiểm tra (không nhập khẩu)", "Ghi chú HĐ (không nhập khẩu)"
        };

        private static void WriteMisaBanRa(XLWorkbook wb, IReadOnlyList<InvoiceDetailItem> items)
        {
            var ws = wb.Worksheets.Add("Chứng từ bán hàng");
            WriteHeaders(ws, 1, MisaBanRaHeaders);
            int r = 2;
            foreach (var it in items)
            {
                WriteRow(ws, r++, new object?[]
                {
                    null, null, "0", "0", null, "1", "1",
                    it.NgayHD, it.NgayHD, it.SoHD, null, null,
                    "1", it.KyHieuHD, it.SoHD, it.NgayHD, it.MSTNguoiMua, it.TenNguoiMua,
                    null, it.MSTNguoiMua, null, null, null, "VND", null,
                    null, it.TenSanPham, null, "131", null,
                    it.DonViTinh, it.SoLuong, null, it.DonGia, it.DoanhSoChuaThue ?? it.ThanhTien, null,
                    null, it.TienChietKhau, null, null,
                    null, null, null, null, CleanRate(it.ThueSuat),
                    null, it.TienThueGTGT, null, "33311",
                    null, null, null, null, null, null,
                    null, null, it.GhiChuSanPham
                });
            }
            ws.SheetView.FreezeRows(1);
        }

        // ── MISA Mua vào: sheet "Chứng từ mua hàng nhập kho", header dòng 1 ──
        private static readonly string[] MisaMuaVaoHeaders =
        {
            "Hiển thị trên sổ", "Hình thức mua hàng", "Phương thức thanh toán", "Nhận kèm hóa đơn",
            "Ngày hạch toán (*)", "Ngày chứng từ (*)", "Số phiếu nhập (*)", "Số chứng từ thanh toán",
            "Mẫu số HĐ", "Ký hiệu HĐ", "Số hóa đơn", "Ngày hóa đơn", "Mã nhà cung cấp", "Tên nhà cung cấp",
            "Người giao hàng", "Diễn giải", "NV mua hàng", "Loại tiền", "Tỷ giá",
            "Mã hàng (*)", "Tên hàng", "Kho", "Hàng hóa giữ hộ/bán hộ", "TK kho (*)", "TK công nợ/TK tiền (*)",
            "ĐVT", "Số lượng", "Đơn giá", "Thành tiền", "Thành tiền quy đổi",
            "Tỷ lệ CK", "Tiền chiết khấu", "Tiền chiết khấu quy đổi", "Phí hàng về kho/Chi phí mua hàng",
            "% thuế GTGT", "Tỷ lệ tính thuế (Thuế suất KHAC)", "Tiền thuế GTGT", "Tiền thuế GTGT quy đổi",
            "TKĐƯ thuế GTGT", "TK thuế GTGT", "Nhóm HHDV mua vào", "Phí trước hải quan",
            "Giá tính thuế NK", "% thuế NK", "Tiền thuế NK", "TK thuế NK",
            "% thuế TTĐB", "Tiền thuế TTĐB", "TK thuế TTĐB",
            "Kiểm tra (không nhập khẩu)", "Ghi chú HĐ (không nhập khẩu)"
        };

        private static void WriteMisaMuaVao(XLWorkbook wb, IReadOnlyList<InvoiceDetailItem> items)
        {
            var ws = wb.Worksheets.Add("Chứng từ mua hàng nhập kho");
            WriteHeaders(ws, 1, MisaMuaVaoHeaders);
            int r = 2;
            foreach (var it in items)
            {
                WriteRow(ws, r++, new object?[]
                {
                    null, null, "1", "1",
                    it.NgayHD, it.NgayHD, it.SoHD, it.SoHD,
                    "1", it.KyHieuHD, it.SoHD, it.NgayHD, it.MSTNguoiBan, it.TenNguoiBan,
                    null, null, null, "VND", null,
                    null, it.TenSanPham, null, null, null, "1111",
                    it.DonViTinh, it.SoLuong, it.DonGia, it.DoanhSoChuaThue ?? it.ThanhTien, null,
                    null, it.TienChietKhau, null, null,
                    CleanRate(it.ThueSuat), null, it.TienThueGTGT, null,
                    null, "1331", null, null,
                    null, null, null, null,
                    null, null, null,
                    null, it.GhiChuSanPham
                });
            }
            ws.SheetView.FreezeRows(1);
        }

        // ── FAST Bán ra: sheet "HĐ Bán Hàng", header dòng 5 ──
        private static readonly string[] FastBanRaHeaders =
        {
            "* Mã khách", "Tên khách hàng", "* Ngày", "* Số hóa đơn", "* Ký hiệu", "Diễn giải",
            "Nhân viên bán", "Tên nhân viên bán", "* Mã hàng", "Tên mặt hàng", "Đvt", "* Mã kho",
            "Số lượng", "Giá bán", "Tiền hàng", "Tỷ lệ chiết khấu (%)", "Chiết khấu", "Mã nt", "Tỷ giá",
            "* Mã thuế", "* Tk nợ", "* Tk doanh thu", "* Tk giá vốn", "* Tk thuế có", "* Cục thuế",
            "Mã thanh toán", "Vụ việc", "Bộ phận", "Lsx", "Sản phẩm", "Hợp đồng", "Phí", "Khế ước"
        };

        private static void WriteFastBanRa(XLWorkbook wb, IReadOnlyList<InvoiceDetailItem> items)
        {
            var ws = wb.Worksheets.Add("HĐ Bán Hàng");
            ws.Cell(3, FastBanRaHeaders.Length).Value = "* Tên trường bắt buộc nhập";
            WriteHeaders(ws, 5, FastBanRaHeaders);
            int r = 6;
            foreach (var it in items)
            {
                WriteRow(ws, r++, new object?[]
                {
                    it.MSTNguoiMua, it.TenNguoiMua, it.NgayHD, it.SoHD, it.KyHieuHD, null,
                    null, null, null, it.TenSanPham, it.DonViTinh, null,
                    it.SoLuong, it.DonGia, it.DoanhSoChuaThue ?? it.ThanhTien, null, it.TienChietKhau, "VND", 0,
                    FastTaxCode(it.ThueSuat), "131", null, null, "33311", null,
                    null, null, null, null, null, null, null, null
                });
            }
            ws.SheetView.FreezeRows(5);
        }

        // ── FAST Mua vào: sheet "HĐ Mua Hàng", header dòng 5 ──
        private static readonly string[] FastMuaVaoHeaders =
        {
            "* Mã ncc", "Tên nhà cung cấp", "Người giao hàng", "* Ngày chứng từ", "* Số chứng từ",
            "Ngày hóa đơn", "Số hóa đơn", "Ký hiệu", "Diễn giải", "* Mã hàng", "Tên mặt hàng", "Đvt",
            "* Mã kho", "Số lượng", "Giá", "Tiền hàng", "Mã nt", "Tỷ giá", "* Tài khoản có", "Tài khoản nợ",
            "Mã thanh toán", "* Mẫu báo cáo", "* Mã tính chất", "Mẫu hóa đơn", "* Số hóa đơn", "Ký hiệu",
            "* Ngày hóa đơn", "Mã nhà cung cấp (Trong phần thuế)", "Tên nhà cung cấp (Trong phần thuế)",
            "Địa chỉ", "Mã số thuế", "Tên hàng hóa - dịch vụ", "Tiền hàng", "* Mã thuế", "* Tk thuế",
            "Thuế", "* Cục thuế", "Ghi chú", "Vụ việc", "Bộ phận", "Lsx", "Sản phẩm", "Hợp đồng", "Phí", "Khế ước"
        };

        private static void WriteFastMuaVao(XLWorkbook wb, IReadOnlyList<InvoiceDetailItem> items)
        {
            var ws = wb.Worksheets.Add("HĐ Mua Hàng");
            ws.Cell(3, FastMuaVaoHeaders.Length).Value = "* Tên trường bắt buộc nhập";
            WriteHeaders(ws, 5, FastMuaVaoHeaders);
            int r = 6;
            foreach (var it in items)
            {
                decimal? amount = it.DoanhSoChuaThue ?? it.ThanhTien;
                WriteRow(ws, r++, new object?[]
                {
                    it.MSTNguoiBan, it.TenNguoiBan, it.TenNguoiBan, it.NgayHD, it.SoHD,
                    it.NgayHD, it.SoHD, it.KyHieuHD, null, null, it.TenSanPham, it.DonViTinh,
                    null, it.SoLuong, it.DonGia, amount, "VND", 0, "1111", null,
                    null, null, null, "1", it.SoHD, it.KyHieuHD,
                    it.NgayHD, it.MSTNguoiBan, it.TenNguoiBan,
                    null, it.MSTNguoiBan, it.TenSanPham, amount, FastTaxCode(it.ThueSuat), "1331",
                    it.TienThueGTGT, null, it.GhiChuSanPham, null, null, null, null, null, null, null
                });
            }
            ws.SheetView.FreezeRows(5);
        }

        // ── SmartPro: sheet "Smart_KTSC_OK", header dòng 1 ──
        private static readonly string[] SmartProHeaders =
        {
            "NIBOT_GHICHU", "LCTG", "SR_HD", "SOCT", "NGAY_KY", "NGAYCT", "SO_HD", "NGAY_HD",
            "DIENGIAI", "HTTT", "TKNO", "MADTPNNO", "TKCO", "MADTPNCO", "MADMNO", "MADMCO",
            "TENDM", "MATHANG", "LUONG_CTU", "DONVI_CTU", "DONVI", "LUONG",
            "DGUSD", "TTUSD", "TYGIA", "DGVND", "TTVND", "PT_CK", "CHIETKHAU",
            "HDVAT", "TKTHUE", "TS_GTGT", "THUEUSD", "THUEVND", "TTUSD_TT", "TTVND_TT",
            "MAKH", "TENKH", "KHACHHANG", "DIACHI_NGD", "MS_DN", "DIACHI",
            "TK_XUATKHO", "ID_NGHIEPVU", "GHICHU", "GUID"
        };

        private static void WriteSmartPro(XLWorkbook wb, IReadOnlyList<InvoiceDetailItem> items)
        {
            var ws = wb.Worksheets.Add("Smart_KTSC_OK");
            WriteHeaders(ws, 1, SmartProHeaders);
            int r = 2;
            foreach (var it in items)
            {
                bool isSold = string.Equals(it.LoaiHoaDon, "Bán ra", StringComparison.OrdinalIgnoreCase);
                string? partnerTax = isSold ? it.MSTNguoiMua : it.MSTNguoiBan;
                string? partnerName = isSold ? it.TenNguoiMua : it.TenNguoiBan;
                WriteRow(ws, r++, new object?[]
                {
                    null, null, it.KyHieuHD, it.SoHD, it.NgayHD, it.NgayHD, it.SoHD, it.NgayHD,
                    null, null, isSold ? "131" : null, isSold ? partnerTax : null,
                    isSold ? null : "1111", isSold ? null : partnerTax, null, null,
                    it.TenSanPham, it.TenSanPham, 0, null, it.DonViTinh, it.SoLuong ?? 0m,
                    0, 0, 0, it.DonGia ?? 0m, it.DoanhSoChuaThue ?? it.ThanhTien ?? 0m, 0, it.TienChietKhau ?? 0m,
                    "V", isSold ? "33311" : "1331", CleanRate(it.ThueSuat), 0, it.TienThueGTGT ?? 0m, 0, it.TongTienThanhToan_HD ?? 0m,
                    partnerTax, partnerName, partnerName, null, partnerTax, null,
                    null, "TIENHANG", it.GhiChuSanPham, Guid.NewGuid().ToString()
                });
            }
            ws.SheetView.FreezeRows(1);
        }

        private static void WriteHeaders(IXLWorksheet ws, int row, string[] headers)
        {
            for (int c = 0; c < headers.Length; c++)
            {
                var cell = ws.Cell(row, c + 1);
                cell.Value = headers[c];
                cell.Style.Font.Bold = true;
            }
        }

        private static void WriteRow(IXLWorksheet ws, int row, object?[] values)
        {
            for (int c = 0; c < values.Length; c++)
            {
                if (values[c] is { } v) WriteCell(ws.Cell(row, c + 1), v);
            }
        }

        private static void WriteCell(IXLCell cell, object value)
        {
            switch (value)
            {
                case decimal d: cell.SetValue(d); cell.Style.NumberFormat.Format = NumberFormat; break;
                case int i: cell.SetValue(i); break;
                case long l: cell.SetValue(l); break;
                case double db: cell.SetValue(db); break;
                default:
                    var s = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
                    cell.SetValue(s);
                    if (s.Length > 0 && (s[0] == '=' || s[0] == '+' || s[0] == '-' || s[0] == '@'))
                        cell.Style.IncludeQuotePrefix = true;
                    break;
            }
        }

        private static string CleanRate(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var s = raw.Trim().TrimEnd('%');
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var num) && num > 0 && num < 1)
                return ((int)Math.Round(num * 100m)).ToString(CultureInfo.InvariantCulture);
            return s;
        }

        private static string FastTaxCode(string? raw)
        {
            var r = CleanRate(raw);
            return r.Length == 1 && char.IsDigit(r[0]) ? "0" + r : r;
        }
    }
}
