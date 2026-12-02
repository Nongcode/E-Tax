using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using E_Tax;

namespace E_Tax.Tests
{
    public class RateLimitGateTests
    {
        private static readonly TimeSpan[] NoDelay = { TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero };
        private static readonly DateTime Now = new DateTime(2026, 11, 26, 10, 0, 0, DateTimeKind.Utc);

        private static HttpClient Client(FakeHttpHandler h) => new HttpClient(h) { BaseAddress = new Uri(GdtApi.BaseUrl) };

        private static Task<HttpResponseMessage> Send(RateLimitGate gate, HttpClient client, List<string>? log = null) =>
            gate.SendAsync(client, () => new HttpRequestMessage(HttpMethod.Get, "query/invoices/sold"),
                HttpCompletionOption.ResponseContentRead, m => log?.Add(m), "Tra cứu", NoDelay, CancellationToken.None);

        [Fact]
        public async Task SendAsync_429ThenOk_RetriesAndReturnsOk()
        {
            var handler = new FakeHttpHandler((_, n) => n < 3 ? FakeHttpHandler.Json("{}", (HttpStatusCode)429) : FakeHttpHandler.Json("{}"));
            var log = new List<string>();

            using var response = await Send(new RateLimitGate(), Client(handler), log);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(3, handler.RequestCount);
            Assert.Equal(2, log.Count(m => m.StartsWith("⚠️") && m.Contains("429")));
        }

        [Fact]
        public async Task SendAsync_Always429_GivesUpAfterAllDelays()
        {
            var handler = new FakeHttpHandler((_, _) => FakeHttpHandler.Json("{}", (HttpStatusCode)429));

            using var response = await Send(new RateLimitGate(), Client(handler));

            Assert.Equal((HttpStatusCode)429, response.StatusCode);
            Assert.Equal(NoDelay.Length + 1, handler.RequestCount);
        }

        [Fact]
        public async Task SendAsync_ServerError_NotRetried()
        {
            var handler = new FakeHttpHandler((_, _) => FakeHttpHandler.Json("{}", HttpStatusCode.InternalServerError));

            using var response = await Send(new RateLimitGate(), Client(handler));

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal(1, handler.RequestCount);
        }

        [Fact]
        public void DelayFor_NoRetryAfter_UsesBackoffTable()
        {
            using var r = new HttpResponseMessage((HttpStatusCode)429);
            var delays = new[] { TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15) };

            Assert.Equal(TimeSpan.FromSeconds(15), RateLimitGate.DelayFor(1, r, delays, Now));
        }

        [Fact]
        public void DelayFor_RetryAfterSeconds_IsHonoured()
        {
            using var r = new HttpResponseMessage((HttpStatusCode)429);
            r.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(20));

            Assert.Equal(TimeSpan.FromSeconds(20), RateLimitGate.DelayFor(0, r, new[] { TimeSpan.FromSeconds(5) }, Now));
        }

        [Fact]
        public void DelayFor_RetryAfterDate_IsRelativeToNow()
        {
            using var r = new HttpResponseMessage((HttpStatusCode)429);
            r.Headers.RetryAfter = new RetryConditionHeaderValue(new DateTimeOffset(Now.AddSeconds(12)));

            Assert.Equal(TimeSpan.FromSeconds(12), RateLimitGate.DelayFor(0, r, new[] { TimeSpan.FromSeconds(5) }, Now));
        }

        [Fact]
        public void DelayFor_HugeRetryAfter_IsCapped()
        {
            using var r = new HttpResponseMessage((HttpStatusCode)429);
            r.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromHours(1));

            Assert.Equal(RateLimitGate.MaxWait, RateLimitGate.DelayFor(0, r, new[] { TimeSpan.FromSeconds(5) }, Now));
        }

        // Một request bị 429 thì các request khác (chi tiết song song) cũng chờ, không bắn tiếp vào cổng
        [Fact]
        public async Task PauseFor_MakesOtherCallersWait()
        {
            var gate = new RateLimitGate();
            gate.PauseFor(TimeSpan.FromMilliseconds(300));

            var sw = Stopwatch.StartNew();
            await gate.WaitAsync(CancellationToken.None);

            Assert.True(sw.ElapsedMilliseconds >= 250, $"chỉ chờ {sw.ElapsedMilliseconds}ms");
        }

        [Fact]
        public async Task WaitAsync_Cancelled_Throws()
        {
            var gate = new RateLimitGate();
            gate.PauseFor(TimeSpan.FromSeconds(30));
            using var cts = new CancellationTokenSource(50);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => gate.WaitAsync(cts.Token));
        }
    }
}
