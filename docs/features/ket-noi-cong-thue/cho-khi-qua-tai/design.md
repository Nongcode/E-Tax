# Chờ khi cổng thuế trả 429 — thiết kế

- `E-Tax/RateLimitGate.cs`, một thể hiện dùng chung `RateLimitGate.Shared` cho tra cứu, chi tiết, tải ZIP.
- Mỗi request gọi `WaitAsync` trước khi gửi. Gặp 429: `PauseFor(thời gian chờ)` đẩy mốc "dừng tới" lên (không rút ngắn), nên 3 request chi tiết song song không tiếp tục bắn vào cổng đang quá tải.
- Thời gian chờ: header `Retry-After` (giây hoặc ngày giờ) nếu có, không thì bảng 5/15/30 giây (chi tiết HĐ: 2/5/15). Cắt ở 60 giây.
- Chỉ thử lại 429. Lỗi 401 / 5xx ở tra cứu và tải ZIP giữ cách xử lý cũ; chi tiết HĐ vẫn thử lại 5xx như trước.
- Hết lượt thử vẫn 429 thì trả lỗi như cũ (chuỗi "❌", trang lỗi được liệt kê để tìm lại).
- Lần chờ ghi vào log file (`⚠️ ... 429, chờ N giây rồi thử lại`). Thanh trạng thái vẫn hiện "Đang tìm ... Trang N" trong lúc chờ.
- Không đổi giới hạn cũ: 30 ngày/request, 50 bản ghi/trang, tối đa 3 request chi tiết song song.
