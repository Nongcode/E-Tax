# Đồng bộ hóa đơn về máy — trạng thái

| Mục | Giá trị |
|---|---|
| Trạng thái | 🟡 IN_PROGRESS |
| Yêu cầu đang làm | CR-001 — Tìm kiếm đọc từ máy, Đồng bộ mới gọi cổng, đăng nhập cổng thành popup (2026-11-27, "làm đi") |
| **Bước tiếp theo** | Người dùng thử Đồng bộ / Tìm kiếm offline trên cổng thật → commit |

## File chính
- `E-Tax/DetailStore.cs`, `E-Tax/SyncLedger.cs` (mới); `E-Tax/InvoiceDetailService.cs`, `E-Tax/DetailGridManager.cs`, `E-Tax/LocalInvoiceStore.cs` (2 thành viên private → internal), `E-Tax/SyncDialog.cs`, `E-Tax/GdtLoginDialog.cs` (mới), `E-Tax/UserPreferences.cs`

### CR-001 · 🟡 · 2026-11-27

| ID | Task | Trạng thái | Test | Ghi chú |
|---|---|---|---|---|
| T-001 | DetailStore | ✅ DONE | 13 test | Test viết sau code (subagent khai, lệch TDD). File chi tiết hỏng: chưa cách ly được (QuarantineCorruptFile chỉ nhận file tháng) |
| T-002 | Chi tiết: máy trước, cổng sau | ✅ DONE | 7 test | Chi tiết chỉ ghi đĩa sau khi lấy từ cổng; đọc đĩa lỗi → ⚠️ rồi lấy cổng nếu được phép |
| T-003 | SyncLedger | ✅ DONE | 15 test | |
| T-004 | Lựa chọn đồng bộ + SyncDialog | ✅ DONE | 8 test, thấy RED (CS0246) | |
| T-005 | GdtLoginDialog | ✅ DONE | 7 test, thấy RED | Chưa xem trên màn hình (gắn ở T-006) |
| T-006 | Form1: luồng mới | ✅ DONE | SyncPlanner, UnauthorizedWatchHandler, layout tests (2 test bố cục 1280px, thấy RED trên bố cục cũ) | Rớt dòng ở 1280px đã sửa: Chuẩn rút gọn "Kho HĐ"/"Tờ khai"; Gọn đưa Đồng bộ lên đầu thanh nút, gộp "Bảng kê ▾". Ảnh `T-006-*.png`. 401 bắt qua DelegatingHandler; Tìm kiếm đưa đoạn thiếu vào cảnh báo Bảng kê/Tờ khai |
| T-007 | Dùng dữ liệu máy trước | ✅ DONE | SyncPlannerTests | Bảng chi tiết sau Tìm kiếm chỉ báo "N HĐ chưa có chi tiết", không hỏi lấy. Xem HĐ mở PDF đã lưu (trước ưu tiên HTML trong ZIP). Đồng bộ bỏ tích "chỉ lấy HĐ chưa có" vẫn đọc chi tiết trên đĩa trước (chưa có ép lấy lại) |
| T-008 | Kiểm tra cuối | 🟡 | Review độc lập: 8 lỗi, đã sửa hết; repo thật 920/920 | Chờ người dùng thử cổng thật |

## Quyết định
- Chạy bằng subagent theo nhóm task (T-001..T-003, T-004..T-005, T-006..T-007), review toàn bộ một lần cuối thay vì review từng task — để tiết kiệm; ghi nhận lệch quy trình.

## Kết quả test gần nhất

| Thời điểm | Lệnh | Kết quả | Ghi chú |
|---|---|---|---|
| 2026-11-27 | `dotnet test` (bản sao) sau T-001..T-003 | ✅ 870/870 | |
| 2026-11-27 | `dotnet test` (bản sao) sau T-004..T-005 | ✅ 885/885 | |
| 2026-11-27 | `dotnet test` (bản sao) sau T-006..T-007 | ✅ 911/911, 40 warning (= trước, bản sao) | Ảnh demo 4 kiểu |
| 2026-11-27 | `dotnet test` (bản sao) sau sửa bố cục | ✅ 913/913, 40 warning (= trước) | |
| 2026-11-27 | Review toàn bộ (subagent opus) | 8 phát hiện | (1) Bảng kê/Tờ khai bị chặn khi chưa có chi tiết → hỏi lấy, mặc định tích Chi tiết; (2) thêm ép lấy lại chi tiết; (3) file chi tiết hỏng → đổi tên .corrupt, báo 1 lần; (4) MST chủ sở hữu truyền tường minh; (5) Xem HĐ mở HTML đã lưu, không cần Chromium; (6) ghi chi tiết theo lô; (7) Tải HĐ gốc dừng khi 401; (8) loại trùng HĐ khi lấy chi tiết |
| 2026-11-27 | `dotnet test` (bản sao) sau sửa review | ✅ 920/920, 40 warning (= trước) | Chưa test: giảm đọc lại cache (6), dừng 401 của Tải HĐ gốc (7). HTML lưu offline có thể thiếu ảnh/CSS ngoài |
| 2026-11-28 | `verify.ps1 -KillApp` repo thật | ✅ 920/920, 0 lỗi, 38 warning (mốc 40, không tăng) | 24 warning nằm trong file đã sửa (Form1.cs…) là warning cũ; app đã mở lại |
