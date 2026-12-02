# Đồng bộ hóa đơn về máy — kế hoạch

**Mục tiêu:** Tìm kiếm chỉ đọc dữ liệu trong máy. Chỉ nút Đồng bộ (hoặc khi người dùng đồng ý lấy phần còn thiếu) mới gọi `hoadondientu`. Đăng nhập cổng chuyển thành popup.

**Spec:** `design.md` cùng thư mục.

**Cách chạy:** người dùng nói "làm đi" (2026-11-27). Giao subagent theo từng nhóm task, cuối cùng một lượt review toàn bộ.

## Ràng buộc chung

- Không bao giờ gửi request tới cổng thật khi làm hay test. Test dùng `FakeHttpHandler`.
- Không chạy `dotnet build`/`dotnet test` trong `D:\E-Tax`, vì target taskkill sẽ đóng app của người dùng. Build và test trong bản sao: `sh "$S/sync.sh"` rồi `cd "$S/wt" && dotnet test E-Tax.Tests`.
- Giữ encoding/BOM và CRLF của từng file `.cs`. Không chạy `dotnet format`.
- Lỗi helper API vẫn trả chuỗi `"❌..."`. Giữ tên thuộc tính kiểu `Ma_so_thue`.
- Chi tiết HĐ chỉ lưu khi đủ mọi trang. HĐ lỗi trả `null`, không trả dữ liệu một phần.
- Giữ giới hạn cổng: 30 ngày/request, 50 bản ghi/trang, tối đa 3 request chi tiết song song, `RateLimitGate`.
- Không log URL có token, không log mật khẩu. Không commit.

## Điểm cần soi khi review

1. Tìm kiếm trên kỳ chỉ đồng bộ một phần: phải báo thiếu đoạn nào, không im lặng coi là đủ.
2. Đồng bộ bị hủy hoặc lỗi trang giữa chừng: không ghi mốc đồng bộ. HĐ đã lấy được vẫn lưu.
3. Đăng nhập cổng bằng MST khác MST đang xem: dữ liệu ghi vào MST của phiên cổng.
4. Phiên cổng bị 401 giữa lúc đồng bộ: dừng lại, xóa phiên, lần sau hiện popup. App không quay về màn đăng nhập.
5. File JSON trong kho bị hỏng (details, sync.json): báo lỗi, không làm sập Tìm kiếm.

## Task

| ID | Việc | File | Test |
|---|---|---|---|
| T-001 | `DetailStore`: lưu và đọc trang JSON chi tiết theo HĐ, file `{root}\{mst}\details\{yyyy-MM}.json` (`unknown-date.json`), ghi atomic | Tạo `E-Tax/DetailStore.cs`, `E-Tax.Tests/DetailStoreTests.cs` | Lưu rồi đọc lại; MST khác không thấy; danh sách trang rỗng hoặc null không lưu; file hỏng ném `InvalidDataException` có `CorruptFileOf`; `LocalInvoiceStore.Query` bỏ qua thư mục `details` và file `sync.json` |
| T-002 | `InvoiceDetailService` đọc theo thứ tự RAM → đĩa → cổng (chỉ khi `allowPortal`), lấy đủ thì lưu đĩa. Thêm `CountMissing`. `DetailGridManager.PopulateDetailGridAsync` nhận `allowPortal` | Sửa `InvoiceDetailService.cs`, `DetailGridManager.cs` | `allowPortal:false` không gửi request nào; có trên đĩa thì không gọi cổng; lấy đủ thì lưu, thiếu trang thì không lưu |
| T-003 | `SyncLedger`: `{root}\{mst}\sync.json`. `Record(mst, loại, from, to, utc)`, `Coverage(mst, loại, from, to)` trả về `SyncCoverage(Missing, OldestUtc)` | Tạo `E-Tax/SyncLedger.cs`, `E-Tax.Tests/SyncLedgerTests.cs` | Phủ đủ; thiếu giữa khoảng; nhiều đoạn chồng nhau lấy giờ mới nhất của từng ngày rồi lấy giờ cũ nhất; loại khác không tính; file hỏng |
| T-004 | Lưu lựa chọn đồng bộ trong `UserPreferences` (`SyncDetails`, `SyncFiles`, `SyncOnlyMissing`, `LastTaxCode`). Thêm `SyncDialog` (dựng bằng code, theo `UiTheme`) | Sửa `UserPreferences.cs`; tạo `E-Tax/SyncDialog.cs`, `E-Tax.Tests/SyncDialogTests.cs` | Lưu rồi đọc lại; ô "Danh sách" luôn tích và khóa; trả đúng lựa chọn; "Chỉ lấy HĐ chưa có" bị khóa khi bỏ cả chi tiết và file |
| T-005 | `GdtLoginDialog`: MST, mật khẩu, captcha, "Duy trì đăng nhập", tải lại captcha. Delegate `loadCaptcha` và `login` do Form1 truyền vào. Đăng nhập lỗi thì tải captcha mới và xóa ô captcha | Tạo `E-Tax/GdtLoginDialog.cs`, `E-Tax.Tests/GdtLoginDialogTests.cs` | Nút đăng nhập khóa khi thiếu ô; login lỗi gọi lại captcha; login đúng thì `DialogResult.OK` kèm username và keepLogin; delegate do test giả lập |
| T-006 | Form1: mở app vào thẳng màn chính (khối kích hoạt giữ như cũ); chọn doanh nghiệp trên thanh trạng thái; `EnsurePortalSessionAsync()`; Tìm kiếm đọc từ máy và báo mốc đồng bộ hoặc đoạn thiếu; Đồng bộ chạy dialog → đăng nhập → danh sách → lưu → ghi mốc → chi tiết/file (tùy chọn) → hiển thị; Đăng xuất chỉ bỏ phiên cổng; 401 thì xóa phiên | Sửa `Form1.cs`, `Form1.Login.cs`, `Form1.Designer.cs` (chỉ khi cần), `Form1.Layouts.cs`, `Form1.Ribbon.cs` | Test logic tách ra được: lớp thuần `SyncPlanner` (danh sách HĐ cần lấy chi tiết/file khi bật "chỉ lấy HĐ chưa có"), thông điệp coverage. Test layout: `btnDongBo` thấy được ở cả 4 kiểu |
| T-007 | Dùng dữ liệu trong máy trước khi Xem HĐ, In PDF, Gộp PDF, Excel chi tiết. Thiếu thì hỏi rồi mới gọi cổng | Sửa `Form1.cs` | Test `SyncPlanner`/helper: tách HĐ đã có file/chi tiết và HĐ thiếu |
| T-008 | Kiểm tra cuối: ảnh demo 4 kiểu, chạy toàn bộ test, cập nhật `PROJECT_OVERVIEW.md` | Tài liệu | `verify.ps1` (hỏi người dùng trước khi dùng `-KillApp`) |
