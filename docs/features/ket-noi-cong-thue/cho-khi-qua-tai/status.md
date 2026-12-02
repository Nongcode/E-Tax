# Chờ khi cổng thuế trả 429 — trạng thái

| Mục | Giá trị |
|---|---|
| Trạng thái | 🟡 IN_PROGRESS |
| Yêu cầu đang làm | CR-001 — chờ khi 429 (2026-11-26) |
| **Bước tiếp theo** | Người dùng thử lại trên cổng thật (mình không gọi cổng thật) → commit |

## File chính
- `E-Tax/RateLimitGate.cs` (mới), `E-Tax/Form1.cs` (`GetInvoiceListAsync`, `DownloadSingleInvoiceZipAsync`), `E-Tax/InvoiceDetailService.cs`
- Test: `E-Tax.Tests/RateLimitGateTests.cs`, `E-Tax.Tests/InvoiceDetailServiceTests.cs`

### CR-001 · 🟡 · 2026-11-26

| ID | Task | Trạng thái | Test | Ghi chú |
|---|---|---|---|---|
| T-001.1 | RateLimitGate | ✅ DONE | 9 test, thấy RED (lỗi biên dịch: chưa có lớp) trước khi viết | |
| T-001.2 | Tra cứu + tải ZIP | ✅ DONE | build + test toàn bộ | Không có test UI cho Form1; cần thử tay |
| T-001.3 | Chi tiết HĐ | ✅ DONE | 1 test mới | Test viết sau code (lệch TDD) |

## Kết quả test gần nhất

| Thời điểm | Lệnh | Kết quả | Ghi chú |
|---|---|---|---|
| 2026-11-26 | `dotnet test` (bản sao, app thật đang mở) | ✅ 835/835 | Playwright bỏ qua: không đổi giao diện, chỉ đổi cách gọi cổng |
| 2026-11-27 | `verify.ps1 -KillApp` repo thật | ✅ 835/835, 0 lỗi, warning trong mốc 40 | Warning ở Form1.cs là dòng cũ (954/955 chỉ dịch dòng); app đã mở lại |
| | Cổng thật | ⏳ chưa thử | Phải hỏi người dùng trước mỗi request tới cổng thật |
