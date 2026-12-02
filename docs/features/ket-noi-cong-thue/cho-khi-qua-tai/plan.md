# Chờ khi cổng thuế trả 429 — kế hoạch

CR-001 (2026-11-26, người dùng: "đang bị 429 vì gọi nhiều request quá, hãy cho time wait", làm luôn)

| ID | Việc | Kiểm chứng |
|---|---|---|
| T-001.1 | `RateLimitGate`: chờ theo Retry-After (tối đa 60 giây) hoặc 5/15/30 giây, một request bị 429 thì cả cổng dừng chờ | `RateLimitGateTests` (9 test) |
| T-001.2 | Gắn vào tra cứu danh sách và tải ZIP gốc (trước đây gặp 429 là báo lỗi ngay) | build + test toàn bộ |
| T-001.3 | Chi tiết HĐ: thử lại 2/5/15 giây (cũ 1/2 giây), 429 dùng Retry-After và dừng các request song song | `On429_HonoursRetryAfter_AndPausesSharedGate` |
