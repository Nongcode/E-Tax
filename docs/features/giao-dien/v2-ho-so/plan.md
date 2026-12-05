# Kế hoạch — Giao diện v2: màn chào và hồ sơ

Thiết kế: [design.md](design.md). Mô phỏng: [index.html](index.html).
Trạng thái: **chờ người dùng duyệt**.

## Task

- [x] T1. C# `ProfileStore` (TDD): đọc/ghi `profiles.json` ghi an toàn (tmp → move), tạo/đổi tên/xóa, `lastProfileId`, gắn MST. Test: `ProfileStoreTests`.
- [x] T2. C# chuyển đổi lần đầu: tạo hồ sơ từ các thư mục MST trong kho, đặt tên theo tên người bán (TDD).
- [x] T3. C# `FormV2`: action `listProfiles`, `createProfile`, `renameProfile`, `deleteProfile`, `openProfile`. `openProfile` → đặt hồ sơ hiện tại, nạp phiên `sessions\{id}.dat`, nạp kho theo MST hồ sơ. Bỏ `LastTaxCode` toàn cục khỏi luồng v2.
- [x] T4. C# đăng nhập/đồng bộ: lưu phiên theo hồ sơ; sau đồng bộ thành công cập nhật `gdtTaxCode`/`vinTaxCode`, `source`, `lastSyncUtc`.
- [x] T5. HTML/CSS/JS màn chào: bố cục 2 cột, thẻ hồ sơ, chọn sẵn hồ sơ cũ (Enter để vào), tạo/đổi tên/xóa.
- [x] T6. JS màn chính: menu `👤 tên hồ sơ` (Đổi hồ sơ · Đăng xuất · Xóa dữ liệu); chip nguồn dữ liệu ở thanh trạng thái; hỏi trước khi đăng nhập MST khác hồ sơ.
- [x] T7. Kiểm thử: `dotnet test`, Playwright trên `wwwroot` (màn chào, tạo hồ sơ, đổi hồ sơ), ảnh chụp app thật vào `screenshots/`.

## Ngoài phạm vi

- Mật khẩu xuống đĩa (người dùng đã chọn chỉ trong phiên).
- Form1 (giao diện cũ) không đổi; vẫn dùng `session.dat` của nó.
