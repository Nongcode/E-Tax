using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace E_Tax
{
    /// <summary>
    /// Chờ khi cổng thuế trả 429 (gửi quá nhiều yêu cầu): tôn trọng Retry-After nếu có, không thì chờ theo bảng tăng dần.
    /// Một request bị 429 thì mọi request khác dùng chung cổng cũng tạm dừng tới hết thời gian chờ.
    /// </summary>
    internal sealed class RateLimitGate
    {
        /// <summary>Dùng chung cho tra cứu, chi tiết và tải ZIP trong app.</summary>
        public static readonly RateLimitGate Shared = new RateLimitGate();

        /// <summary>Chờ trước lần thử lại thứ 1, 2, 3 khi cổng không gửi Retry-After.</summary>
        public static readonly TimeSpan[] DefaultDelays = { TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(30) };

        /// <summary>Retry-After lớn hơn mức này bị cắt bớt để app không treo quá lâu.</summary>
        public static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(60);

        private long _pauseUntilTicks; // UTC

        public static TimeSpan DelayFor(int attempt, HttpResponseMessage response, TimeSpan[] delays, DateTime utcNow)
        {
            TimeSpan? retryAfter = null;
            var header = response.Headers.RetryAfter;
            if (header?.Delta is TimeSpan delta) retryAfter = delta;
            else if (header?.Date is DateTimeOffset date) retryAfter = date.UtcDateTime - utcNow;

            TimeSpan wait = retryAfter ?? delays[Math.Min(attempt, delays.Length - 1)];
            if (wait < TimeSpan.Zero) wait = TimeSpan.Zero;
            return wait > MaxWait ? MaxWait : wait;
        }

        /// <summary>Kéo dài thời gian tạm dừng (không rút ngắn nếu đang dừng lâu hơn).</summary>
        public void PauseFor(TimeSpan duration)
        {
            long until = DateTime.UtcNow.Add(duration).Ticks;
            long seen;
            while (until > (seen = Interlocked.Read(ref _pauseUntilTicks)) &&
                   Interlocked.CompareExchange(ref _pauseUntilTicks, until, seen) != seen) { }
        }

        public async Task WaitAsync(CancellationToken ct)
        {
            while (true)
            {
                TimeSpan remaining = new DateTime(Interlocked.Read(ref _pauseUntilTicks), DateTimeKind.Utc) - DateTime.UtcNow;
                if (remaining <= TimeSpan.Zero) return;
                await Task.Delay(remaining, ct).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Gửi request, gặp 429 thì chờ rồi thử lại tối đa delays.Length lần. Lỗi khác trả về ngay cho nơi gọi xử lý.
        /// makeRequest tạo request mới mỗi lần (HttpRequestMessage không gửi lại được).
        /// </summary>
        public async Task<HttpResponseMessage> SendAsync(HttpClient client, Func<HttpRequestMessage> makeRequest,
            HttpCompletionOption option, Action<string> log, string label, TimeSpan[] delays, CancellationToken ct)
        {
            for (int attempt = 0; ; attempt++)
            {
                await WaitAsync(ct).ConfigureAwait(false);
                using var req = makeRequest();
                var response = await client.SendAsync(req, option, ct).ConfigureAwait(false);
                if (response.StatusCode != HttpStatusCode.TooManyRequests || attempt >= delays.Length) return response;

                TimeSpan wait = DelayFor(attempt, response, delays, DateTime.UtcNow);
                response.Dispose();
                PauseFor(wait);
                log($"⚠️ {label}: cổng thuế báo gửi quá nhiều yêu cầu (429), chờ {Math.Ceiling(wait.TotalSeconds)} giây rồi thử lại (lần {attempt + 1}/{delays.Length})...");
            }
        }
    }
}
