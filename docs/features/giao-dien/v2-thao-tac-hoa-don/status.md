# Trạng thái — Giao diện v2: thao tác trên hóa đơn

## Tóm tắt nhanh

🟡 IN_PROGRESS — CR-001…CR-003 code xong (2026-12-04). Đồng bộ tải file gốc; các nút chỉ dùng kho trên máy. Chờ người dùng đồng bộ lại và thử.

## File chính

- `E-Tax/FormV2.cs` — `SyncOriginalFilesAsync`, `DownloadOriginalAsync`, `LocalOriginalAsync`, `Handle{View,Download,Print}InvoiceAsync`, `HtmlToPdfAsync`, `HandleExportExcelAsync`, `HandleExportAllAsync`, `_shown`/`Remember`.
- `E-Tax/wwwroot/index.html` — nút Kiểm tra NCC khóa (`.soon-wrap`).
- `E-Tax/wwwroot/js/app.js` — `doExportExcel`, `doExportAll`, `fmtDate` (giờ VN).
- `E-Tax/wwwroot/css/layout.css` — `.soon-wrap`, `.dp-action-btn:disabled`, toast lỗi màu hổ phách.

## Nhật ký

| Thời điểm | Task | Kết quả |
|---|---|---|
| 2026-12-04 | T1–T5 | Code xong, `dotnet build` 0 lỗi |
| 2026-12-04 | T6 | `dotnet test`: 912 pass, 8 fail — đều là test bố cục Form1 (fail sẵn do thay đổi chưa commit ở Form1, không liên quan) |
| 2026-12-04 | T6 | Chụp app: `screenshots/01-mo-app.png`, `02-ngay-gio-vn.png` — dữ liệu còn sau khi mở lại, nhãn trạng thái đúng |
| 2026-12-04 | T7 | Ngày 30/11 → 01/12 đúng giờ VN |
| 2026-12-04 | T8–T9 | Build 0 lỗi; chờ thử đồng bộ thật |
| 2026-12-04 | T10–T12 | Build 0 lỗi, test 912/8 (8 = Form1 có sẵn). Mở app khôi phục phiên Form1 (MST 0110443702, hạn 17:41) → nạp đúng kho MST đó: `screenshots/03-khoi-phuc-phien.png` |
| 2026-12-04 | CR-004 | Thanh trên chỉ còn Tìm kiếm + Đồng bộ: bỏ "Xuất Excel" (trùng "Xuất danh sách"), chuyển "Tải HĐ gốc" xuống thanh dưới — `screenshots/04-thanh-cong-cu.png` |

Playwright: không chạy cho app thật (WinForms + WebView2, không có URL dev); kiểm tra bằng ảnh chụp cửa sổ. Các nút tải/xem/in cần đăng nhập cổng thật nên chưa tự kiểm tra được.

## Còn lại

- Người dùng thử: đăng nhập có/không tick Duy trì, mở lại app, Đăng xuất; Xem HĐ, In PDF, Tải HĐ gốc (panel + header), Xuất Excel.
- Ngoài phạm vi: "Xuất chi tiết", "Lọc kết quả" chưa có handler.

| 2026-12-04 | Lỗi đồng bộ | Tháng 11 bán ra chỉ lấy được 50/101 HĐ: cổng bỏ qua `page` và trả lại trang đầu, nên vòng lặp tưởng đã hết. Sửa: trang sau gửi con trỏ `state` lấy từ phản hồi trước (`GdtApi.BuildSearchQuery(..., state)`, `InvoiceSearchResults.ParseState`), dừng khi đủ `total`. Nếu lấy thiếu so với `total` thì ghi log và báo người dùng. Test `GdtApiSearchQueryTests` +6, 30/30 pass. Chưa thử với cổng thật |
| 2026-12-04 | Lỗi mua vào trang 2 | Cổng trả HTTP 200, có `datas`, nhưng app không đọc được vì có trường sai kiểu so với model. Đã sửa: `InvoiceJson.Options` đọc được số viết dạng chuỗi; các trường chuỗi của `SearchResult` dùng `FlexibleStringConverter`; `thttlphi` dùng `FeeListConverter` (chấp nhận số, chuỗi số hoặc object có `tphi`); `time` đổi sang `long`. Log giờ ghi thêm lý do lỗi kèm đường dẫn trường JSON (`InvoiceSearchResults.ParseError`). Test +2 |
| 2026-12-04 | Tiến trình + kết quả đồng bộ | C# gửi báo cáo có cấu trúc (`SyncReport`): `syncProgress` cho từng bước Bán ra › Mua vào › File gốc, mỗi bước có số đã lấy/tổng, và `syncDone` báo đúng một kết quả thành công hoặc thất bại kèm cảnh báo. Lỗi file gốc hay lấy thiếu so với `total` giờ thành cảnh báo trong kết quả, không còn là toast rời rạc. Banner: thành công nền xanh lá, tự ẩn sau 15 giây; lỗi hoặc cảnh báo nền hổ phách, có nút Đồng bộ lại và ✕. VinInvoice dùng chung cơ chế này. Playwright: `screenshots/05-tien-trinh-dong-bo.png`, `06-ket-qua-dong-bo-loi.png`. Test: 938 đạt, 8 lỗi bố cục Form1 có từ trước |
| 2026-12-04 | Lưu theo từng loại + báo thay đổi | Lấy xong loại nào thì lưu ngay loại đó (`SyncTypeAsync`), nên mua vào lỗi thì bán ra đã lấy vẫn được giữ; trước đây mất cả hai. `SyncDiff.Compare` (mới, 12 test) so với bản trên máy trước khi lưu và đếm: số mới / đổi trạng thái / cập nhật khác / không đổi. Banner kết quả ghi tóm tắt và bảng HĐ đổi trạng thái (cũ → mới, tối đa 20 dòng); có HĐ đổi trạng thái thì banner không tự ẩn. Khi lỗi, banner ghi rõ loại nào đã lưu. Playwright: `screenshots/07-thay-doi-sau-dong-bo.png` |
| 2026-12-04 | VinInvoice không lưu được | Kho chặn khóa `VIN_{MST}` vì không phải MST hợp lệ. Trước đây lỗi bị `catch {}` nuốt im lặng, nên hóa đơn VinInvoice chưa từng được lưu xuống máy. Sửa: VinInvoice dùng kho riêng `store\vin\{MST}` (`FormV2.StoreOf`), không nới lỏng kiểm tra MST. Xóa dữ liệu cục bộ chỉ xóa thư mục có tên là MST hợp lệ. Màu nhấn của VinInvoice trở lại đỏ `#e53030` theo yêu cầu người dùng |
| 2026-12-04 | File gốc VinInvoice | Dùng Playwright ghi lại request của trang SInvoice (người dùng tự đăng nhập; chỉ mở xem 1 HĐ, bấm Tải ZIP/XML). API: `GET {cluster}/services/einvoicequery/api/invoice/download/invoice-zip/{id}`, trả ZIP gồm XML + PDF, xác thực bằng cookie. Cluster của tài khoản đọc từ `services/einvoiceuaa/api/account` (trường `invoiceCluster`, chỉ nhận dạng `clusterN`; trước đây ghi cứng cluster7). Đồng bộ VinInvoice giờ tải file gốc cho HĐ còn thiếu, lưu vào `store\vin\{MST}\files`. Các nút Xem/In/Tải HĐ gốc dùng được cho VinInvoice. `VinInvoiceClientTests`: 11 test. Đã xóa các file tải thử và phản hồi tạm |
| 2026-12-04 | SInvoice: tên + cột | Đổi chữ hiển thị VinInvoice thành **SInvoice**. Bộ cột riêng cho SInvoice theo đúng trang Hóa đơn đã phát hành: Mẫu hóa đơn · Ký hiệu · Số hóa đơn · Ngày lập · Tên người mua · MST người mua · Tổng trước thuế · Tiền thuế · Tổng tiền · Loại tiền · Trạng thái · Số HĐ gốc; ẩn sẵn MST/tên người bán, ngày ký, chiết khấu, KQ kiểm tra, loại. Trạng thái lấy từ `adjustmentType`, bảng mã đọc từ mã trang SInvoice (1 Đã phát hành, 3 thay thế, 5 điều chỉnh thông tin, 7 xóa bỏ, 8 điều chỉnh nhiều yếu tố, 9 điều chỉnh tiền, 11 sai sót), rồi quy về mã trạng thái chung để phần so sánh và KPI vẫn chạy. Trường mới của `SearchResult`: `Mau_hoa_don`, `Ma_dieu_chinh_nguon`. Mỗi nguồn nhớ thứ tự/ẩn/độ rộng cột riêng trong phiên. Test VinInvoiceClient: +8. Playwright: `screenshots/08-cot-sinvoice.png` |
| 2026-12-04 | SInvoice HTTP 500 | Log 23:46 cho thấy tìm hóa đơn SInvoice trả 500 bốn lần liền (đăng nhập lúc ~19:45, khoảng ngày có thể là cả quý). Sửa: (1) khi SInvoice trả 401/403/5xx thì gọi `einvoiceuaa/api/account` (request trang web vẫn gọi) để xem phiên còn không; hết phiên thì đăng nhập lại bằng tài khoản giữ trong bộ nhớ (không ghi đĩa/log) và thử lại một lần; không đăng nhập lại được thì báo người dùng đăng nhập lại (`vinLoggedOut`). (2) Phiên còn mà vẫn lỗi thì ghi log + hiển thị lời báo của máy chủ (message/title, tối đa 200 ký tự, bỏ qua HTML). (3) Tìm theo từng tháng dương lịch như trên web. Tải ZIP gốc dùng chung cơ chế này. Test: +10 (máy chủ giả). Chưa kiểm chứng với SInvoice thật. |
| 2026-12-05 | Thanh KPI | Bán ra/Mua vào: tổng thanh toán to + đậm (20px/800), dưới là số HĐ + tiền thuế. Thuế GTGT = thuế bán ra - thuế mua vào (âm thì ghi "còn được khấu trừ"), dưới ghi Ra - Vào. Tiền/thuế chỉ tính HĐ được tính thuế như `TaxableInvoices.IsIncluded` (bỏ bị thay thế, đã hủy, không rõ). Thẻ Thanh toán thay bằng **Cần chú ý**: HĐ bị thay thế/bị điều chỉnh/đã hủy/sai sót/không rõ trạng thái + HĐ mua vào từ 5 triệu (cộng gộp cùng người bán, cùng ngày như `NonCashPaymentRule`); bấm để chỉ xem các HĐ này, bấm lại để bỏ lọc; màu hổ phách, không dùng đỏ. Playwright: `screenshots/09-kpi-can-chu-y.png` (dữ liệu mẫu: thuế 3tr - 0,7tr = 2,3tr, cần chú ý 4). |
