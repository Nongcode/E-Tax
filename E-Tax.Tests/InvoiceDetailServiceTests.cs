using System.Net;
using E_Tax;

namespace E_Tax.Tests
{
    public class InvoiceDetailServiceTests
    {
        private static readonly TimeSpan[] NoDelay = { TimeSpan.Zero, TimeSpan.Zero };

        private static SearchResult Invoice(string id, int so = 1) => new SearchResult
        {
            Id = id,
            Ma_so_thue = "0101234567",
            Ky_hieu_hoa_don = "C24TAA",
            So_hoa_don = so,
            Ky_hieu_ma_so = 1
        };

        private static InvoiceDetailService CreateService(FakeHttpHandler handler) =>
            new InvoiceDetailService(
                new HttpClient(handler) { BaseAddress = new Uri(GdtApi.BaseUrl) },
                () => "test-token",
                _ => { },
                NoDelay);

        [Fact]
        public async Task GetDetailPages_CachesById()
        {
            var handler = new FakeHttpHandler((_, _) => FakeHttpHandler.Json(FakeHttpHandler.DetailJson(3)));
            var service = CreateService(handler);

            var first = await service.GetDetailPagesAsync(Invoice("a"));
            var second = await service.GetDetailPagesAsync(Invoice("a"));

            Assert.NotNull(first);
            Assert.Same(first, second);
            Assert.Equal(1, handler.RequestCount);
        }

        [Fact]
        public async Task GetDetailPages_FollowsPaging()
        {
            var handler = new FakeHttpHandler((req, _) =>
                FakeHttpHandler.Json(FakeHttpHandler.DetailJson(req.RequestUri!.Query.Contains("page=0") ? 50 : 3)));
            var service = CreateService(handler);

            var pages = await service.GetDetailPagesAsync(Invoice("a"));

            Assert.NotNull(pages);
            Assert.Equal(2, pages!.Count);
            Assert.Equal(2, handler.RequestCount);
            Assert.Contains(handler.Urls, u => u.Contains("page=1") && u.Contains("size=50"));
        }

        [Fact]
        public async Task GetDetailPages_ErrorNotCached()
        {
            var handler = new FakeHttpHandler((_, n) => n == 1
                ? FakeHttpHandler.Json("{\"message\":\"Unauthorized\"}", HttpStatusCode.Unauthorized)
                : FakeHttpHandler.Json(FakeHttpHandler.DetailJson(2)));
            var service = CreateService(handler);

            var failed = await service.GetDetailPagesAsync(Invoice("a"));
            Assert.Null(failed);
            Assert.Equal(1, handler.RequestCount); // 401 không thử lại

            var ok = await service.GetDetailPagesAsync(Invoice("a"));
            Assert.NotNull(ok);
            Assert.Single(ok!);
            Assert.Equal(2, handler.RequestCount);
        }

        [Fact]
        public async Task GetDetailPages_PartialPagesReturnNull()
        {
            // Trang 1 đủ 50 dòng, trang 2 lỗi 401 → coi là lỗi (không trả dữ liệu thiếu), không cache
            var handler = new FakeHttpHandler((req, n) => n == 2
                ? FakeHttpHandler.Json("{\"message\":\"Unauthorized\"}", HttpStatusCode.Unauthorized)
                : FakeHttpHandler.Json(FakeHttpHandler.DetailJson(req.RequestUri!.Query.Contains("page=0") ? 50 : 3)));
            var service = CreateService(handler);

            var partial = await service.GetDetailPagesAsync(Invoice("a"));
            Assert.Null(partial);

            var full = await service.GetDetailPagesAsync(Invoice("a"));
            Assert.NotNull(full);
            Assert.Equal(2, full!.Count);
        }

        [Fact]
        public async Task Retries_On429()
        {
            var handler = new FakeHttpHandler((_, n) => n <= 2
                ? FakeHttpHandler.Json("{}", (HttpStatusCode)429)
                : FakeHttpHandler.Json(FakeHttpHandler.DetailJson(1)));
            var service = CreateService(handler);

            var pages = await service.GetDetailPagesAsync(Invoice("a"));

            Assert.NotNull(pages);
            Assert.Equal(3, handler.RequestCount);
        }

        // 429 có Retry-After: chờ đúng thời gian cổng yêu cầu và dừng cả cổng chung (các HĐ song song khác cũng chờ)
        [Fact]
        public async Task On429_HonoursRetryAfter_AndPausesSharedGate()
        {
            var handler = new FakeHttpHandler((_, n) =>
            {
                if (n > 1) return FakeHttpHandler.Json(FakeHttpHandler.DetailJson(1));
                var r = FakeHttpHandler.Json("{}", (HttpStatusCode)429);
                r.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(1));
                return r;
            });
            var gate = new RateLimitGate();
            var service = new InvoiceDetailService(new HttpClient(handler) { BaseAddress = new Uri(GdtApi.BaseUrl) },
                () => "test-token", _ => { }, NoDelay, gate);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            var fetch = service.GetDetailPagesAsync(Invoice("a"));
            await Task.Delay(300);
            var other = System.Diagnostics.Stopwatch.StartNew();
            await gate.WaitAsync(CancellationToken.None);
            var otherWaited = other.ElapsedMilliseconds;
            var pages = await fetch;

            Assert.NotNull(pages);
            Assert.True(sw.ElapsedMilliseconds >= 900, $"chỉ chờ {sw.ElapsedMilliseconds}ms");
            Assert.True(otherWaited >= 400, $"request khác chỉ chờ {otherWaited}ms");
        }

        [Fact]
        public async Task Concurrency_NeverExceedsLimit()
        {
            var handler = new FakeHttpHandler((_, _) => FakeHttpHandler.Json(FakeHttpHandler.DetailJson(2)),
                TimeSpan.FromMilliseconds(50));
            var service = CreateService(handler);
            var invoices = Enumerable.Range(1, 10).Select(i => Invoice("id" + i, i)).ToList();
            int lastCompleted = 0;

            var results = await service.PrefetchAsync(invoices, n => InterlockedMax(ref lastCompleted, n));

            Assert.Equal(10, handler.RequestCount);
            Assert.True(handler.MaxConcurrent <= InvoiceDetailService.MaxConcurrency,
                $"Đồng thời tối đa {handler.MaxConcurrent}");
            Assert.Equal(10, Volatile.Read(ref lastCompleted));
            Assert.Equal(10, results.Count);
            Assert.All(results, r => Assert.NotNull(r));
        }

        [Fact]
        public async Task Cancel_DoesNotCachePartialResult()
        {
            using var cts = new CancellationTokenSource();
            // Trang 1 đủ 50 SP, hủy ngay sau khi trang 1 trả về (trước khi xin trang 2)
            var handler = new FakeHttpHandler((req, _) =>
            {
                if (req.RequestUri!.Query.Contains("page=0")) cts.Cancel();
                return FakeHttpHandler.Json(FakeHttpHandler.DetailJson(req.RequestUri!.Query.Contains("page=0") ? 50 : 3));
            });
            var service = CreateService(handler);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetDetailPagesAsync(Invoice("a"), cts.Token));
            int requestsBeforeRetry = handler.RequestCount;

            var after = await service.GetDetailPagesAsync(Invoice("a"));

            Assert.True(handler.RequestCount > requestsBeforeRetry); // không lấy từ cache
            Assert.NotNull(after);
            Assert.Equal(2, after!.Count);
        }

        [Fact]
        public async Task Prefetch_Cancelled_ReturnsNullsAndStopsRequests()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            var handler = new FakeHttpHandler((_, _) => FakeHttpHandler.Json(FakeHttpHandler.DetailJson(1)));
            var service = CreateService(handler);
            var invoices = Enumerable.Range(1, 5).Select(i => Invoice("id" + i, i)).ToList();

            var results = await service.PrefetchAsync(invoices, null, cts.Token);

            Assert.Equal(5, results.Count);
            Assert.All(results, r => Assert.Null(r));
            Assert.Equal(0, handler.RequestCount);
        }

        [Fact]
        public async Task HttpTimeout_IsNotCancel_ReturnsNull()
        {
            // TaskCanceledException do timeout của HttpClient (token của người dùng chưa hủy) vẫn trả null như cũ
            var handler = new FakeHttpHandler((_, _) => throw new TaskCanceledException("timeout"));
            var service = CreateService(handler);

            var pages = await service.GetDetailPagesAsync(Invoice("a"), CancellationToken.None);

            Assert.Null(pages);
        }

        [Fact]
        public async Task ErrorBodyOnFirstPage_ReturnsNullAndIsNotCached()
        {
            var handler = new FakeHttpHandler((_, n) => FakeHttpHandler.Json(n == 1 ? "{\"message\":\"loi tam thoi\"}" : FakeHttpHandler.DetailJson(2)));
            var service = CreateService(handler);

            Assert.Null(await service.GetDetailPagesAsync(Invoice("a")));

            var retry = await service.GetDetailPagesAsync(Invoice("a"));
            Assert.NotNull(retry);
            Assert.Equal(2, handler.RequestCount);
        }

        [Fact]
        public async Task ErrorBodyOnSecondPage_ReturnsNullAndIsNotCached()
        {
            var handler = new FakeHttpHandler((req, n) => n == 2
                ? FakeHttpHandler.Json("{\"message\":\"loi tam thoi\"}")
                : FakeHttpHandler.Json(FakeHttpHandler.DetailJson(req.RequestUri!.Query.Contains("page=0") ? 50 : 3)));
            var service = CreateService(handler);

            Assert.Null(await service.GetDetailPagesAsync(Invoice("a")));

            var retry = await service.GetDetailPagesAsync(Invoice("a"));
            Assert.NotNull(retry);
            Assert.Equal(2, retry!.Count);
        }

        [Theory]
        [InlineData("{\"shdon\":7}")]
        [InlineData("{\"shdon\":\"7\"}")]
        [InlineData("{\"shdon\":\"00000007\"}")]
        [InlineData("{\"data\":{\"shdon\":7}}")]
        [InlineData("{\"shdon\":7,\"hdhhdvu\":null}")]
        public async Task MatchingShdonWithoutArray_IsValidNoLineInvoice(string body)
        {
            var service = CreateService(new FakeHttpHandler((_, _) => FakeHttpHandler.Json(body)));

            var pages = await service.GetDetailPagesAsync(Invoice("a", 7));

            Assert.NotNull(pages);
            Assert.Single(pages!);
        }

        [Theory]
        [InlineData("{\"shdon\":8,\"hdhhdvu\":[{\"ten\":\"SP\"}]}")]
        [InlineData("{\"shdon\":\"8\",\"hdhhdvu\":[]}")]
        [InlineData("{\"shdon\":8}")]
        [InlineData("{\"shdon\":\"abc\"}")]
        [InlineData("{\"data\":{\"hoadon\":{\"shdon\":8,\"hdhhdvu\":[{\"ten\":\"SP\"}]}}}")]
        public async Task MismatchedShdon_IsFailedPage(string body)
        {
            var service = CreateService(new FakeHttpHandler((_, _) => FakeHttpHandler.Json(body)));

            Assert.Null(await service.GetDetailPagesAsync(Invoice("a", 7)));
        }

        [Theory]
        [InlineData("{}")]
        [InlineData("[]")]
        [InlineData("null")]
        [InlineData("\"loi\"")]
        [InlineData("{\"data\":null,\"message\":\"loi\"}")]
        [InlineData("{\"shdon\":7,\"hdhhdvu\":\"loi\"}")]
        public async Task BodyWithoutValidInvoiceShape_IsFailedPage(string body)
        {
            var service = CreateService(new FakeHttpHandler((_, _) => FakeHttpHandler.Json(body)));

            Assert.Null(await service.GetDetailPagesAsync(Invoice("a", 7)));
        }

        [Theory]
        [InlineData("{\"hdhhdvu\":[{\"ten\":\"SP\"},\"loi\"]}")]
        [InlineData("{\"hdhhdvu\":[null]}")]
        [InlineData("{\"shdon\":7,\"hdhhdvu\":[1,{\"ten\":\"SP\"}]}")]
        public async Task NonObjectProductLine_FailsWholeInvoice(string body)
        {
            var service = CreateService(new FakeHttpHandler((_, _) => FakeHttpHandler.Json(body)));

            Assert.Null(await service.GetDetailPagesAsync(Invoice("a", 7)));
        }

        [Fact]
        public async Task EmptyArrayWithoutShdon_StaysValid()
        {
            var service = CreateService(new FakeHttpHandler((_, _) => FakeHttpHandler.Json(FakeHttpHandler.DetailJson(0))));

            var pages = await service.GetDetailPagesAsync(Invoice("a", 7));

            Assert.NotNull(pages);
            Assert.Single(pages!);
        }

        private sealed class DiskFixture : IDisposable
        {
            public string Dir = Path.Combine(Path.GetTempPath(), "etax-svc-" + Guid.NewGuid());
            public DetailStore Store;
            public DiskFixture() { Store = new DetailStore(Dir); }
            public void Dispose() { if (Directory.Exists(Dir)) Directory.Delete(Dir, true); }
        }

        private static InvoiceDetailService CreateDiskService(FakeHttpHandler handler, DetailStore store, List<string>? log = null, string? own = "0101234567") =>
            new InvoiceDetailService(
                new HttpClient(handler) { BaseAddress = new Uri(GdtApi.BaseUrl) },
                () => "test-token",
                m => log?.Add(m),
                NoDelay,
                null,
                store,
                () => own);

        [Fact]
        public async Task AllowPortalFalse_SendsNoRequest_NoErrorLog()
        {
            using var fx = new DiskFixture();
            var log = new List<string>();
            var handler = new FakeHttpHandler((_, _) => FakeHttpHandler.Json(FakeHttpHandler.DetailJson(1)));
            var service = CreateDiskService(handler, fx.Store, log);

            var pages = await service.GetDetailPagesAsync(Invoice("a"), default, allowPortal: false);
            var prefetched = await service.PrefetchAsync(new[] { Invoice("a") }, null, default, allowPortal: false);

            Assert.Null(pages);
            Assert.Null(prefetched[0]);
            Assert.Equal(0, handler.RequestCount);
            Assert.Empty(log);
        }

        [Fact]
        public async Task DiskHit_SendsNoRequest()
        {
            using var fx = new DiskFixture();
            fx.Store.Save("0101234567", Invoice("a"), new[] { FakeHttpHandler.DetailJson(2) });
            var handler = new FakeHttpHandler((_, _) => FakeHttpHandler.Json(FakeHttpHandler.DetailJson(1)));
            var service = CreateDiskService(handler, fx.Store);

            var pages = await service.GetDetailPagesAsync(Invoice("a"));
            var offline = await service.GetDetailPagesAsync(Invoice("a"), default, allowPortal: false);

            Assert.NotNull(pages);
            Assert.Equal(FakeHttpHandler.DetailJson(2), Assert.Single(pages!));
            Assert.NotNull(offline);
            Assert.Equal(0, handler.RequestCount);
        }

        [Fact]
        public async Task CompleteFetch_SavedToDisk_NewServiceReadsWithoutRequest()
        {
            using var fx = new DiskFixture();
            var handler = new FakeHttpHandler((req, _) =>
                FakeHttpHandler.Json(FakeHttpHandler.DetailJson(req.RequestUri!.Query.Contains("page=0") ? 50 : 3)));
            var service = CreateDiskService(handler, fx.Store);

            var pages = await service.GetDetailPagesAsync(Invoice("a"));

            Assert.Equal(2, pages!.Count);
            Assert.True(fx.Store.TryGet("0101234567", Invoice("a"), out var onDisk));
            Assert.Equal(pages, onDisk);

            var handler2 = new FakeHttpHandler((_, _) => FakeHttpHandler.Json(FakeHttpHandler.DetailJson(1)));
            var again = await CreateDiskService(handler2, fx.Store).GetDetailPagesAsync(Invoice("a"));
            Assert.Equal(pages, again);
            Assert.Equal(0, handler2.RequestCount);
        }

        [Fact]
        public async Task IncompleteFetch_NotSavedToDisk()
        {
            using var fx = new DiskFixture();
            var handler = new FakeHttpHandler((req, _) => req.RequestUri!.Query.Contains("page=0")
                ? FakeHttpHandler.Json(FakeHttpHandler.DetailJson(50))
                : FakeHttpHandler.Json("{\"message\":\"Unauthorized\"}", HttpStatusCode.Unauthorized));
            var service = CreateDiskService(handler, fx.Store);

            var pages = await service.GetDetailPagesAsync(Invoice("a"));

            Assert.Null(pages);
            Assert.False(fx.Store.Has("0101234567", Invoice("a")));
        }

        [Fact]
        public async Task DiskSaveFailure_LogsWarning_StillReturnsPages()
        {
            using var fx = new DiskFixture();
            // Thư mục details bị chiếm bởi một file nên không ghi được
            Directory.CreateDirectory(Path.Combine(fx.Dir, "0101234567"));
            File.WriteAllText(Path.Combine(fx.Dir, "0101234567", "details"), "x");
            var log = new List<string>();
            var handler = new FakeHttpHandler((_, _) => FakeHttpHandler.Json(FakeHttpHandler.DetailJson(1)));
            var service = CreateDiskService(handler, fx.Store, log);

            var pages = await service.GetDetailPagesAsync(Invoice("a"));

            Assert.NotNull(pages);
            Assert.Contains(log, m => m.StartsWith("⚠️"));
        }

        [Fact]
        public async Task NoOwnTaxCode_UsesPortalOnly_NothingSaved()
        {
            using var fx = new DiskFixture();
            var handler = new FakeHttpHandler((_, _) => FakeHttpHandler.Json(FakeHttpHandler.DetailJson(1)));
            var service = CreateDiskService(handler, fx.Store, own: null);

            Assert.NotNull(await service.GetDetailPagesAsync(Invoice("a")));
            Assert.Equal(1, handler.RequestCount);
            Assert.False(Directory.Exists(Path.Combine(fx.Dir, "0101234567")));
        }

        // Đồng bộ không tick "Chỉ lấy HĐ chưa có": lấy lại từ cổng dù RAM/đĩa đã có, lưu đè bản mới
        [Fact]
        public async Task ForceRefresh_SkipsMemoryAndDisk_SavesNewPages()
        {
            using var fx = new DiskFixture();
            fx.Store.Save("0101234567", Invoice("a"), new[] { FakeHttpHandler.DetailJson(2) });
            var handler = new FakeHttpHandler((_, _) => FakeHttpHandler.Json(FakeHttpHandler.DetailJson(3)));
            var service = CreateDiskService(handler, fx.Store);
            await service.GetDetailPagesAsync(Invoice("a")); // vào RAM từ đĩa

            var fresh = await service.GetDetailPagesAsync(Invoice("a"), default, allowPortal: true, forceRefresh: true);
            var prefetched = await service.PrefetchAsync(new[] { Invoice("a") }, null, default, allowPortal: true, forceRefresh: true);

            Assert.Equal(FakeHttpHandler.DetailJson(3), Assert.Single(fresh!));
            Assert.NotNull(prefetched[0]);
            Assert.Equal(2, handler.RequestCount);
            Assert.True(fx.Store.TryGet("0101234567", Invoice("a"), out var onDisk));
            Assert.Equal(FakeHttpHandler.DetailJson(3), Assert.Single(onDisk));
        }

        // Chủ dữ liệu ghi rõ (MST phiên cổng) thắng MST đang xem; NoOwner = không đọc/ghi đĩa
        [Fact]
        public async Task ExplicitOwner_OverridesDelegate_NoOwnerSkipsDisk()
        {
            using var fx = new DiskFixture();
            var handler = new FakeHttpHandler((_, _) => FakeHttpHandler.Json(FakeHttpHandler.DetailJson(1)));
            var service = CreateDiskService(handler, fx.Store, own: "0101234567");

            await service.GetDetailPagesAsync(Invoice("a", 1), default, ownerTaxCode: "0312345678");
            await service.PrefetchAsync(new[] { Invoice("b", 2) }, null, default, ownerTaxCode: "0312345678");
            await service.GetDetailPagesAsync(Invoice("c", 3), default, ownerTaxCode: InvoiceDetailService.NoOwner);

            Assert.True(fx.Store.Has("0312345678", Invoice("a", 1)));
            Assert.True(fx.Store.Has("0312345678", Invoice("b", 2)));
            Assert.False(Directory.Exists(Path.Combine(fx.Dir, "0101234567")));
            Assert.Equal(3, handler.RequestCount);
        }

        [Fact]
        public async Task Prefetch_SavesAllCompleteResults_ToDisk()
        {
            using var fx = new DiskFixture();
            var handler = new FakeHttpHandler((_, _) => FakeHttpHandler.Json(FakeHttpHandler.DetailJson(1)));
            var service = CreateDiskService(handler, fx.Store);

            await service.PrefetchAsync(Enumerable.Range(1, 5).Select(i => Invoice("p" + i, i)).ToList());

            var again = CreateDiskService(new FakeHttpHandler((_, _) => FakeHttpHandler.Json("{}")), fx.Store);
            Assert.Equal(0, again.CountMissing(Enumerable.Range(1, 5).Select(i => Invoice("p" + i, i))));
        }

        [Fact]
        public async Task CountMissing_CountsOnlyKeyedInvoicesNotInMemoryOrDisk()
        {
            using var fx = new DiskFixture();
            fx.Store.Save("0101234567", Invoice("a", 1), new[] { FakeHttpHandler.DetailJson(1) });
            var handler = new FakeHttpHandler((_, _) => FakeHttpHandler.Json(FakeHttpHandler.DetailJson(1)));
            var service = CreateDiskService(handler, fx.Store);
            await service.GetDetailPagesAsync(Invoice("b", 2)); // vào RAM + đĩa

            var list = new[] { Invoice("a", 1), Invoice("b", 2), Invoice("c", 3), new SearchResult { Id = "nokey" } };

            Assert.Equal(1, service.CountMissing(list));
            Assert.Equal(1, handler.RequestCount); // CountMissing không gọi cổng
        }

        private static void InterlockedMax(ref int target, int value)
        {
            int seen;
            while (value > (seen = Volatile.Read(ref target)) &&
                   Interlocked.CompareExchange(ref target, value, seen) != seen) { }
        }
    }
}
