# Giao diện v2 (WebView2) — thao tác trên hóa đơn

Người dùng duyệt: "Làm luôn" (2026-12-04).

## Yêu cầu

CR-001 (2026-12-04): các nút trong panel chi tiết HĐ của FormV2 chưa hoạt động (C# chỉ có `Task.CompletedTask`). Ghép nốt:

| Nút | Hành vi |
|---|---|
| Xem HĐ | Có file gốc trong kho → mở HTML (hoặc PDF). Chưa có → tải từ cổng rồi mở. |
| In PDF | Có PDF trong kho → mở. Chưa có → lấy HTML gốc, in ra PDF bằng WebView2 ẩn (`PrintToPdfAsync`), lưu kho, mở. |
| Tải HĐ gốc (panel) | Đảm bảo file gốc có trong kho rồi mở thư mục chứa file. |
| Kiểm tra NCC | **Tạm khóa**, hover hiện "Sắp ra mắt". Không gọi máy chủ ngoài (license.metaecom.net). |
| Xuất Excel / Xuất danh sách | HĐ đang chọn (không chọn thì toàn bộ danh sách đang lọc) → hộp lưu file → `ExcelExporter.ExportSearchResults`. |
| Tải HĐ gốc (header) | HĐ đang chọn → tải file gốc về kho, rồi chép vào thư mục người dùng chọn. |

Ràng buộc: chỉ gọi cổng thuế để lấy hóa đơn (`query/invoices/export-xml`). Chế độ VinInvoice chưa hỗ trợ file gốc → báo rõ.

## Task

- [x] T1. C#: giữ danh sách HĐ đang hiển thị theo id để tra khi JS gửi `id`.
- [x] T2. C#: `EnsureOriginalFilesAsync` — tìm trong kho, thiếu thì tải ZIP `export-xml`, giải nén, `AttachFile` HTML/PDF/XML.
- [x] T3. C#: `viewInvoice`, `downloadInvoice`, `printInvoice` (PrintToPdf bằng controller WebView2 ẩn).
- [x] T4. C#: `exportExcel` (SaveFileDialog), `exportAll` (FolderBrowserDialog).
- [x] T5. HTML/JS: khóa nút Kiểm tra NCC + tooltip "Sắp ra mắt"; JS gửi danh sách id cho export; chặn bấm chồng.
- [~] T6. Build, test, chụp app — xong; kiểm tra tay các nút với cổng thật: chờ người dùng.
- [x] T7 (phát sinh). Ngày lập/ký hiển thị lệch 1 ngày (UTC) → đổi sang giờ VN trong `fmtDate`.

CR-002 (2026-12-04): người dùng muốn file gốc được tải về lúc **đồng bộ**, các nút chỉ dùng dữ liệu local.

- [x] T8. Đồng bộ tải file gốc cho HĐ chưa có (`SyncOriginalFilesAsync`).
- [x] T9. Các nút + tải hàng loạt chỉ đọc kho, thiếu thì nhắc Đồng bộ.

CR-003 (2026-12-04): "Duy trì đăng nhập" cho giao diện v2. Người dùng chọn: **token** lưu xuống máy (DPAPI, `SessionStore` dùng chung với Form1, sống tới `exp` ≈ 24h, không làm mới); **mật khẩu chỉ trong phiên** (bộ nhớ, tắt app là mất).

- [x] T10. C#: `restoreSession` khi mở app (nạp token còn hạn, không gọi cổng); login lưu/xóa phiên theo ô "Duy trì"; `logout` xóa phiên cục bộ.
- [x] T11. C#: phát hiện hết phiên (401 hoặc `exp` đã qua) lúc đồng bộ / tải file gốc → xóa phiên, báo JS `sessionExpired`.
- [x] T12. JS/HTML: ô "Duy trì đăng nhập"; Đồng bộ khi còn phiên thì bỏ qua hộp đăng nhập; điền sẵn MST từ phiên/lần trước; menu "Đăng xuất cổng thuế".

Ngoài phạm vi: "Xuất chi tiết", "Lọc kết quả" (chưa có handler, làm ở CR sau).
