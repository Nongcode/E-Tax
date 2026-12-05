# Trạng thái — Giao diện v2: màn chào và hồ sơ

## Tóm tắt nhanh

🟢 DONE (2026-12-04) — Đã làm xong T1–T7. Đã kiểm thử bằng Playwright và trên app thật. Phần chưa thử: đăng nhập và đồng bộ thật với cổng thuế trong hồ sơ mới (việc gắn MST vào hồ sơ, hộp hỏi khi đổi MST). Người dùng sẽ tự kiểm tra.

## File chính

- `E-Tax/ProfileStore.cs`: lưu `profiles.json`. Test ở `E-Tax.Tests/ProfileStoreTests.cs` (18 test).
- `E-Tax/FormV2.cs`, vùng "Hồ sơ":
  - Hàm hỗ trợ: `StoreKey`, `SessionFor`, `SeedProfilesOnce`, `BindAccountAsync`.
  - Xử lý action: `HandleList/Create/Rename/Delete/OpenProfileAsync`.
  - Biến `_profileId`: hồ sơ đang mở. Biến `_gdtUser`: MST của token đang giữ.
  - Luồng v2 không còn đọc hay ghi `LastTaxCode` và `session.dat` dùng chung với Form1. Chỉ lúc tạo hồ sơ lần đầu mới đọc `LastTaxCode` để chọn sẵn hồ sơ.
- `E-Tax/wwwroot/index.html`:
  - `#welcome`: màn chào.
  - `#btn-h-menu` / `#h-menu`: menu hồ sơ.
  - `#src-wrap`: chip chọn nguồn.
- `E-Tax/wwwroot/js/app.js`, vùng "Hồ sơ" và "Nguồn dữ liệu":
  - `showWelcome`, `renderProfiles`, `profileOpened`, `applyModeUI`.
  - `credsKey`: tài khoản/mật khẩu nhớ trong phiên được tách theo hồ sơ + nguồn.
- `E-Tax/wwwroot/js/bridge.js`: dữ liệu giả cho hồ sơ, chỉ dùng khi chạy ngoài app.
- `E-Tax/wwwroot/css/layout.css`: các class `.wl-*`, `.h-user-ava`, `.src-*`.

## Dữ liệu

- `%AppData%\E-Tax\profiles.json`: danh sách hồ sơ và `LastProfileId`. Không chứa mật khẩu hay token.
- `%LocalAppData%\E-Tax\sessions\{profileId}.dat`: token đăng nhập, mã hóa DPAPI, tách riêng cho từng hồ sơ.
- Kho hóa đơn không đổi: `store\{MST}` cho cổng thuế, `store\VIN_{MST}` cho VinInvoice. Xóa hồ sơ thì chỉ xóa hồ sơ và phiên của nó, hóa đơn vẫn giữ.

## Nhật ký

| Thời điểm | Task | Kết quả |
|---|---|---|
| 2026-12-04 | Thiết kế | Người dùng chốt: gộp vào 1 màn, hỏi trước khi đổi MST, luôn hiện màn chào, khẩu hiệu "nhanh, gọn, chính xác" |
| 2026-12-04 | Mô phỏng | Playwright chụp `screenshots/mo-phong.png` |
| 2026-12-04 | T1 | Làm theo TDD: test fail trước (CS0246), sau đó `ProfileStoreTests` 18/18 pass |
| 2026-12-04 | T2 | Lần đầu mở app, tạo hồ sơ cho từng MST trong kho. Tên công ty lấy từ người bán của HĐ bán ra, không có thì lấy người mua của HĐ mua vào. Trên app thật đã tạo đúng 2 hồ sơ: MITEK và Quỳnh Hoa Craft. Không viết test riêng vì logic chính (`SeedFromCompanies`) đã được test trong T1 |
| 2026-12-04 | T3–T4 | Mở hồ sơ thì bỏ phiên của hồ sơ trước và nạp phiên đã lưu (không gọi cổng). Phiên của MST khác MST hồ sơ thì xóa. Đồng bộ thành công (cổng thuế hoặc VinInvoice) thì gắn MST, nguồn và giờ đồng bộ vào hồ sơ, rồi báo `profileUpdated` cho giao diện |
| 2026-12-04 | T5–T6 | Làm màn chào (↑ ↓ / Enter, ⋯ để đổi tên/xóa, tạo hồ sơ mới), menu 👤 hồ sơ và chip nguồn ở góc dưới phải. Nguồn VinInvoice dùng màu xanh ngọc, không dùng đỏ. Đăng nhập MST khác MST hồ sơ thì hỏi trước khi chuyển |
| 2026-12-04 | T7 | `dotnet test`: 930 pass, 8 fail. Cả 8 là test bố cục Form1 vẫn fail từ trước, không liên quan. Playwright: màn chào, phím ↑/Enter, đổi nguồn, đổi hồ sơ, tạo hồ sơ đều đạt (`screenshots/01`, `02`). App thật: màn chào → Enter → nạp 138 HĐ của MITEK (`screenshots/03`, `04`) |