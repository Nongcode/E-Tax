using System.Net;
using E_Tax;

namespace E_Tax.Tests
{
    public class UnauthorizedWatchHandlerTests
    {
        private static (HttpClient Client, Func<int> Calls) Make(HttpStatusCode status)
        {
            int calls = 0;
            var fake = new FakeHttpHandler((_, _) => new HttpResponseMessage(status) { Content = new StringContent("{}") });
            var client = new HttpClient(new UnauthorizedWatchHandler(fake, () => Interlocked.Increment(ref calls)))
            {
                BaseAddress = new Uri("https://example.invalid:30000/")
            };
            return (client, () => Volatile.Read(ref calls));
        }

        [Fact]
        public async Task Unauthorized_OnQuery_ReportsRejectedSession()
        {
            var (client, calls) = Make(HttpStatusCode.Unauthorized);
            using var response = await client.GetAsync("query/invoices/detail?nbmst=1");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal(1, calls());
        }

        [Theory]
        [InlineData("security-taxpayer/authenticate")]
        [InlineData("captcha")]
        public async Task Unauthorized_OnLoginOrCaptcha_IsNotASessionRejection(string path)
        {
            var (client, calls) = Make(HttpStatusCode.Unauthorized);
            using var _ = await client.GetAsync(path);
            Assert.Equal(0, calls());
        }

        [Theory]
        [InlineData(HttpStatusCode.OK)]
        [InlineData(HttpStatusCode.Forbidden)]
        [InlineData(HttpStatusCode.TooManyRequests)]
        public async Task OtherStatus_DoesNotReport(HttpStatusCode status)
        {
            var (client, calls) = Make(status);
            using var _ = await client.GetAsync("query/invoices/export-xml?nbmst=1");
            Assert.Equal(0, calls());
        }
    }
}
