# Thiết kế — Giao diện v2: thao tác trên hóa đơn

## Luồng

JS gửi `{ id }` (một HĐ) hoặc `{ ids }` (nhiều HĐ). C# tra trong `_shown` — danh sách HĐ vừa gửi sang JS (cập nhật mỗi lần `searchResult`).

**CR-002 (2026-12-04): file gốc tải lúc đồng bộ, các nút chỉ dùng dữ liệu trên máy.**

- Đồng bộ (`HandleSearchAsync`): lưu danh sách → `SyncOriginalFilesAsync` tải ZIP `query/invoices/export-xml` cho HĐ **chưa có** file gốc (qua `RateLimitGate.Shared`), giải nén, `AttachFile` HTML/PDF/XML vào `store\{mst}\files\...`. Tiến trình "Tải file gốc x/y". Hết phiên (401) thì dừng, báo số HĐ thiếu.
- Các nút: `LocalOriginalAsync` chỉ đọc kho; thiếu file → báo "Bấm Đồng bộ để tải về". **Không nút nào gọi cổng thuế.**
- Chỉ chế độ GDT; kho = `LastTaxCode`.

| Action | Sau khi có file |
|---|---|
| `viewInvoice` | Mở HTML (ưu tiên) hoặc PDF bằng ứng dụng mặc định |
| `printInvoice` | Có PDF → mở; không có → `HtmlToPdfAsync` (controller WebView2 ẩn, `PrintToPdfAsync`), lưu PDF vào kho rồi mở |
| `downloadInvoice` | Mở Explorer chọn file |
| `exportExcel` | Không chọn dòng → toàn bộ danh sách đang lọc; `SaveFileDialog` → `ExcelExporter.ExportSearchResults` |
| `exportAll` | Bắt buộc chọn dòng; `FolderBrowserDialog`; chép file có sẵn trên máy, báo số HĐ chưa có |

`_fileBusy` chặn bấm chồng; lỗi bất ngờ báo qua toast thay vì làm sập app.

**CR-003 (2026-12-04): duy trì đăng nhập.**

- Mở app: JS gửi `restoreSession` → `SessionStore.Load()` (DPAPI, `%LocalAppData%\E-Tax\session.dat`, **dùng chung với Form1**). Còn ≥ 5 phút theo `exp` → nạp `_jwtToken`, báo `sessionRestored`. **Không gọi cổng thuế.** Phiên thuộc MST khác MST đang xem → đổi `LastTaxCode` và nạp lại kho của MST đó.
- Đăng nhập: ô "Duy trì đăng nhập" (mặc định bật) → `SessionStore.Save`; bỏ tick → `Clear`.
- Mật khẩu: chỉ `sessionCreds` trong bộ nhớ JS (người dùng chọn), không bao giờ xuống đĩa. Sau khi mở lại app chỉ MST được điền sẵn.
- Đồng bộ: `state.auth[mode]` còn → bỏ qua hộp đăng nhập. C# kiểm `exp` trước khi gọi; 401 trong lúc lấy danh sách / file gốc → `ExpireSessionAsync` (xóa token + file phiên, JS `sessionExpired`).
- Menu "Đăng xuất cổng thuế": chỉ xóa phiên trên máy, không gọi `security-taxpayer/logout`.
- Không có refresh token; không tự làm mới phiên.

## Quyết định

- Kiểm tra NCC: tạm khóa theo yêu cầu người dùng — bản cũ gửi MST lên `license.metaecom.net`, vi phạm ràng buộc "chỉ lấy hóa đơn".
- In PDF dùng WebView2 có sẵn thay cho PuppeteerSharp của Form1 → không phải tải Chromium.
- Không dùng màu đỏ (yêu cầu người dùng): toast lỗi màu hổ phách.
- `fmtDate`: chuỗi ISO có múi giờ → cộng 7 giờ trước khi lấy ngày, khớp `InvoiceDate.ToVietnamDate` bên C#.
