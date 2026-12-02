# Đồng bộ hóa đơn về máy — thiết kế

CR-001 (2026-11-27). Người dùng: "lấy xong sẽ phải lưu lại, lần sau không phải gọi lại CQT, chỉ khi bấm đồng bộ mới gọi lại"; "để trường hợp hoadondientu lỗi vẫn vào app tra cứu được"; "2 nút tìm kiếm và đồng bộ"; "cho chọn option những phần nào sẽ đồng bộ"; "đăng nhập phục vụ kết nối hoadon gov mở popup đăng nhập riêng".

## Mục tiêu

- Cổng `hoadondientu` lỗi hoặc chậm vẫn mở app và tra cứu được hóa đơn đã đồng bộ.
- Giảm số request tới cổng (đang bị 429): dữ liệu đã có thì không gọi lại.

## Không làm (CR này)

- Tài khoản riêng của app (đăng nhập app). Làm ở CR sau, cần quyết lưu ở máy hay server bán bản quyền.
- Kết nối phần mềm kế toán, thuedientu.
- Tự đồng bộ theo lịch.

## Không được xảy ra

- Tìm kiếm âm thầm gọi cổng.
- Kỳ đồng bộ dở (lỗi trang, 429 hết lượt, hủy) bị coi là "đã đồng bộ đủ".
- Chi tiết HĐ thiếu trang được lưu (giữ quy tắc cũ: chỉ lưu kết quả đầy đủ).
- Đồng bộ lại làm mất HĐ, ghi chú hay file đã lưu.

## Hành vi (người dùng đã duyệt)

### Hai nút

- **Tìm kiếm**: chỉ đọc từ máy (`LocalInvoiceStore` + kho chi tiết). Không cần đăng nhập cổng. Kỳ chưa đồng bộ → bảng trống + dòng nhắc "Khoảng ngày này chưa đồng bộ đủ, bấm Đồng bộ để lấy từ cổng thuế" (không tự gọi cổng).
- **Đồng bộ**: mở hộp tùy chọn → (cần thì) popup đăng nhập cổng → lấy từ cổng, lưu vào máy → hiển thị kết quả như Tìm kiếm.

### Hộp Đồng bộ

```
Đồng bộ từ hoadondientu  —  01/10/2026 → 31/10/2026 · Tất cả
 ☑ Danh sách hóa đơn            (luôn lấy, không bỏ được)
 ☐ Chi tiết dòng hàng hóa
 ☐ File gốc XML/PDF
 ☐ Chỉ lấy HĐ chưa có trong máy (bỏ qua HĐ đã đủ dữ liệu)
                                   [Bắt đầu]  [Hủy]
```

- Khoảng ngày và loại HĐ lấy từ màn chính. Lựa chọn được nhớ (preferences.json).
- "Chỉ lấy HĐ chưa có trong máy" chỉ áp dụng cho chi tiết và file gốc (danh sách luôn lấy lại để cập nhật trạng thái hủy/thay thế).
- Tiến độ: "Danh sách: trang N" → "Chi tiết N/M HĐ" → "File gốc N/M HĐ". Hủy giữ phần đã lấy được.

### Đăng nhập cổng thành popup

- Mở app vào thẳng màn chính (trừ khi hết hạn dùng thử/chưa kích hoạt: vẫn hiện khối kích hoạt như cũ).
- Popup "Đăng nhập hoadondientu" (MST, mật khẩu, captcha, "Duy trì đăng nhập") chỉ hiện khi cần gọi cổng mà chưa có phiên hoặc phiên bị từ chối (401). Hủy popup = hủy thao tác gọi cổng, app vẫn dùng bình thường.
- Phiên "Duy trì đăng nhập" còn hạn thì không hỏi lại.
- Thanh trạng thái: "Cổng thuế: <MST> · Đăng xuất" khi có phiên, "Cổng thuế: chưa đăng nhập" khi không. Đăng xuất chỉ bỏ phiên cổng, không về màn đăng nhập.

### Doanh nghiệp đang xem (MST)

- Trước đây MST = tên đăng nhập cổng. Giờ có ô chọn doanh nghiệp: danh sách MST đã có trong kho (`LocalInvoiceStore.Companies()`), mặc định MST dùng lần trước (lưu preferences).
- Đăng nhập cổng bằng MST khác → chuyển sang MST đó (dữ liệu đồng bộ luôn ghi vào MST của phiên cổng, không ghi nhầm sang MST đang xem).

### Thiếu dữ liệu khi dùng

- Xem HĐ / In PDF / Gộp PDF / Excel chi tiết / bảng chi tiết: dùng dữ liệu trong máy trước. Thiếu thì hỏi "Chưa đồng bộ <phần> của N HĐ. Lấy từ cổng thuế bây giờ?" — Có: (popup đăng nhập nếu cần) lấy, lưu, dùng; Không: làm với phần đã có, báo HĐ thiếu.

### Mốc đồng bộ

- Ghi theo MST + loại (Bán ra/Mua vào) + khoảng ngày + giờ đồng bộ, chỉ khi danh sách khoảng đó lấy đủ (không trang lỗi, không cảnh báo thiếu, không hủy).
- Tìm kiếm báo "Đồng bộ lúc HH:mm dd/MM" (mốc cũ nhất trong các đoạn phủ khoảng đang tìm), hoặc "chưa đồng bộ đủ: <các đoạn thiếu>".

## Cách làm (quyết định của Claude, người dùng có thể sửa)

- Giữ WinForms .NET 8, file JSON trong `%AppData%\E-Tax\store` như kho hiện có. Không thêm thư viện.
- `DetailStore`: `{store}\{mst}\details\{yyyy-MM}.json` — map khóa HĐ → các trang JSON chi tiết. Ghi atomic như `LocalInvoiceStore.WriteAtomic`. Sao lưu/khôi phục không cần sửa: `BackupService.Create` lấy mọi file trong thư mục MST, `Restore` chép file không phải file tháng như file đính kèm (không đè khi overwrite=false).
- `SyncLedger`: `{store}\{mst}\sync.json` — danh sách đoạn (loại, từ ngày, đến ngày, giờ UTC). Hàm `Coverage(loại, from, to)` trả đoạn thiếu và mốc cũ nhất.
- `InvoiceDetailService` nhận `DetailStore` tùy chọn và chế độ `DetailSource.LocalOnly | LocalThenPortal`.
- File gốc: dùng `LocalInvoiceStore.AttachFile/FilesFor` có sẵn.
- `GdtLoginDialog`: form mới, nhận delegate tải captcha và đăng nhập từ Form1 (logic HTTP đăng nhập giữ nguyên trong Form1).
- Các giới hạn cổng giữ nguyên: 30 ngày/request, 50 bản ghi/trang, ≤3 request chi tiết song song, `RateLimitGate` khi 429.
