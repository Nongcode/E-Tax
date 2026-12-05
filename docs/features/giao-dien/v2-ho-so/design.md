# Thiết kế — Giao diện v2: màn chào và hồ sơ

## Người dùng đã chốt (2026-12-04)

- Màn chào và chọn hồ sơ **gộp 1 màn**: trái là lời chào + khẩu hiệu, phải là danh sách hồ sơ + "Tạo hồ sơ mới".
- **Luôn hiện** khi mở app; hồ sơ dùng lần trước được chọn sẵn, Enter là vào.
- Mỗi hồ sơ gắn với tài khoản **vừa đồng bộ gần nhất**. Đăng nhập MST khác MST hồ sơ đang gắn → **hỏi trước khi đổi**.
- Khẩu hiệu: "Đồng bộ, tra cứu, kê khai hóa đơn — nhanh, gọn, chính xác."
- Menu góc phải: icon người dùng + tên hồ sơ. Nguồn dữ liệu (Tổng cục Thuế / VinInvoice) chuyển xuống góc dưới bên phải.

## Mô hình dữ liệu

`%AppData%\E-Tax\profiles.json`

```json
{
  "lastProfileId": "p_3f2a",
  "profiles": [
    {
      "id": "p_3f2a",
      "name": "Công ty A",
      "source": "gdt",
      "gdtTaxCode": "0109825288",
      "vinTaxCode": null,
      "lastSyncUtc": "2026-12-04T08:06:22Z"
    }
  ]
}
```

- Kho hóa đơn **không đổi**: vẫn `store\{MST}\...`. Hồ sơ chỉ trỏ tới MST → chuyển hồ sơ = nạp kho của MST đó. Hai hồ sơ cùng MST dùng chung dữ liệu.
- Hồ sơ mới chưa có MST: màn chính trống, bấm Đồng bộ → đăng nhập → MST vừa đăng nhập được gắn vào hồ sơ.
- **Phiên đăng nhập theo hồ sơ**: `%LocalAppData%\E-Tax\sessions\{profileId}.dat` (DPAPI, `SessionStore` hiện có, chỉ đổi đường dẫn). Không dùng `session.dat` chung với Form1 nữa → hết chuyện tự nhảy sang công ty khác.
- Mật khẩu: vẫn **chỉ trong bộ nhớ**, theo từng hồ sơ.

## Lần đầu mở (chuyển đổi)

Chưa có `profiles.json` mà kho đã có thư mục MST (hiện có 0109825288, 0110443702) → tự tạo mỗi MST một hồ sơ, tên = tên người bán trên hóa đơn bán ra của MST đó (không có thì dùng MST). Người dùng đổi tên được.

## Màn hình

1. **Màn chào** (`#welcome`): trái — logo E-Tax, khẩu hiệu, 3 gạch đầu dòng (Đồng bộ từ cổng · Lưu trên máy · Xuất Excel, PDF). Phải — thẻ hồ sơ (tên, MST · nguồn, lần đồng bộ gần nhất), menu ⋯ trên mỗi thẻ: Đổi tên / Xóa hồ sơ (chỉ xóa hồ sơ, dữ liệu trên máy giữ nguyên). Nút "+ Tạo hồ sơ mới" mở ô nhập tên.
2. **Màn chính**: như hiện tại. Menu góc phải: `[👤 Công ty A ▾]` → Đổi hồ sơ · Đăng xuất cổng thuế · Xóa dữ liệu cục bộ.
3. **Thanh trạng thái**: góc phải `[● Tổng cục Thuế ▾]` → chọn Tổng cục Thuế / VinInvoice (thay chỗ trong menu cũ).

## Đổi MST trong hồ sơ

Hộp đăng nhập: nếu MST gõ vào khác `gdtTaxCode` của hồ sơ (và hồ sơ đã có MST) → hỏi "Hồ sơ *Công ty A* đang gắn 0109825288. Chuyển sang 0110443702? Dữ liệu cũ vẫn giữ trên máy." Không đồng ý → không đăng nhập.

## Ràng buộc giữ nguyên

- Chỉ gọi cổng thuế để lấy hóa đơn; khôi phục phiên không gọi cổng.
- Không màu đỏ.

## Đã triển khai (2026-12-04)

- Ảnh chụp thật: `screenshots/01-man-chao.png`, `02-menu-ho-so.png` (Playwright), `03-app-that-man-chao.png`, `04-app-that-man-chinh.png` (app thật).
- Chữ viết tắt trên avatar: bỏ các tiền tố loại hình (Công ty, Cổ phần, TNHH, TM, DV…), lấy chữ đầu của từ đầu và từ cuối. Ví dụ "Công ty CP Công nghệ MITEK" → CM.
- Bản lưu trong phiên (tài khoản/mật khẩu chỉ ở bộ nhớ) tách theo từng hồ sơ + nguồn, nên đổi hồ sơ không điền nhầm tài khoản của hồ sơ khác.
- Hồ sơ chỉ gắn MST mới sau khi đồng bộ thành công, không gắn ngay lúc đăng nhập. Nếu đăng nhập rồi hủy, hồ sơ vẫn giữ MST cũ.
- Màu nhấn của VinInvoice là đỏ thương hiệu `#e53030` (người dùng chốt 2026-12-04). Quy tắc không dùng đỏ chỉ áp dụng cho nhãn trạng thái và thông báo lỗi.