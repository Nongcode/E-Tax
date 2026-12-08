using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace E_Tax
{
    /// <summary>
    /// Lấy JSON chi tiết hóa đơn (query/invoices/detail) theo từng trang sản phẩm, cache theo Id,
    /// gọi song song tối đa MaxConcurrency request và tự thử lại khi 429/5xx/lỗi kết nối.
    /// </summary>
    internal sealed class InvoiceDetailService
    {
        public const int ProductPageSize = 50;
        public const int MaxConcurrency = 3;

        private static readonly TimeSpan[] DefaultRetryDelays = { TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15) };

        private readonly HttpClient _client;
        private readonly Func<string> _getJwtToken;
        private readonly Action<string> _log;
        private readonly TimeSpan[] _retryDelays;
        private readonly RateLimitGate _gate;
        private readonly DetailStore? _store;
        private readonly Func<string?>? _ownTaxCode;
        // Giới hạn số request đồng thời tới cổng thuế (dùng chung cho mọi lời gọi)
        private readonly SemaphoreSlim _throttle = new SemaphoreSlim(MaxConcurrency, MaxConcurrency);
        // Chỉ lưu kết quả thành công đầy đủ
        private readonly ConcurrentDictionary<string, IReadOnlyList<string>> _cache = new ConcurrentDictionary<string, IReadOnlyList<string>>();

        public InvoiceDetailService(HttpClient client, Func<string> getJwtToken, Action<string> log, TimeSpan[]? retryDelays = null, RateLimitGate? gate = null,
            DetailStore? store = null, Func<string?>? ownTaxCode = null)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _getJwtToken = getJwtToken ?? throw new ArgumentNullException(nameof(getJwtToken));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _retryDelays = retryDelays ?? DefaultRetryDelays;
            _gate = gate ?? RateLimitGate.Shared;
            _store = store;
            _ownTaxCode = ownTaxCode;
        }

        /// <summary>Giá trị ownerTaxCode nghĩa là "không có chủ dữ liệu": không đọc/ghi kho chi tiết trên đĩa.</summary>
        public const string NoOwner = "";

        public void ClearCache() => _cache.Clear();

        // null = dùng MST đang xem (delegate); NoOwner = không đĩa; còn lại = MST ghi rõ (vd. MST của phiên cổng)
        private string? ResolveOwner(string? ownerTaxCode) =>
            ownerTaxCode == null ? _ownTaxCode?.Invoke() : (ownerTaxCode.Length == 0 ? null : ownerTaxCode);

        /// <summary>
        /// JSON của từng trang sản phẩm (trang đầu luôn có, kể cả khi HĐ không có hàng hóa).
        /// Thứ tự: RAM → đĩa (nếu có kho và MST) → cổng thuế (chỉ khi allowPortal). Lấy đủ từ cổng thì lưu RAM và đĩa.
        /// Trả về null nếu thiếu khóa, chưa đăng nhập, không có trong máy khi allowPortal=false, hoặc có trang lỗi
        /// (không trả dữ liệu thiếu trang). Kết quả lỗi không được cache.
        /// </summary>
        /// <param name="forceRefresh">Bỏ qua RAM và đĩa, lấy lại từ cổng (vẫn lưu khi lấy đủ).</param>
        /// <param name="ownerTaxCode">MST chủ dữ liệu trên đĩa; null = MST đang xem, <see cref="NoOwner"/> = không dùng đĩa.</param>
        public Task<IReadOnlyList<string>?> GetDetailPagesAsync(SearchResult invoice, CancellationToken ct = default, bool allowPortal = true,
            bool forceRefresh = false, string? ownerTaxCode = null) =>
            GetCoreAsync(invoice, ct, allowPortal, forceRefresh, ResolveOwner(ownerTaxCode), null);

        // pendingSaves != null: không ghi đĩa từng HĐ mà gom lại để người gọi ghi một lần cho cả lô
        private async Task<IReadOnlyList<string>?> GetCoreAsync(SearchResult invoice, CancellationToken ct, bool allowPortal, bool forceRefresh,
            string? own, List<(SearchResult Invoice, IReadOnlyList<string> Pages)>? pendingSaves)
        {
            ct.ThrowIfCancellationRequested();
            if (invoice == null || !invoice.HasLookupKeys()) return null;

            bool cacheable = !string.IsNullOrEmpty(invoice.Id);
            if (!forceRefresh && cacheable && _cache.TryGetValue(invoice.Id, out var cached)) return cached;

            if (!forceRefresh && _store != null && !string.IsNullOrEmpty(own))
            {
                try
                {
                    if (_store.TryGet(own, invoice, out var onDisk))
                    {
                        if (cacheable) _cache[invoice.Id] = onDisk;
                        return onDisk;
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is ArgumentException || ex is UnauthorizedAccessException)
                {
                    _log($"⚠️ (Chi tiết HĐ) Không đọc được kho chi tiết trong máy: {ex.Message}");
                }
            }

            if (!allowPortal) return null;

            if (string.IsNullOrEmpty(_getJwtToken()))
            {
                _log("❌ (Chi tiết HĐ) Chưa đăng nhập hoặc token không hợp lệ.");
                return null;
            }

            var pages = new List<string>();
            bool complete = false;
            for (int page = 0; ; page++)
            {
                string? json = await FetchPageAsync(invoice, page, ct).ConfigureAwait(false);
                if (json == null) break;

                int productCount;
                try
                {
                    using var doc = JsonDocument.Parse(json);
                    if (!InvoiceJson.IsValidDetailPage(doc.RootElement, invoice.So_hoa_don))
                    {
                        _log($"❌ (Chi tiết HĐ) Phản hồi không hợp lệ cho HĐ {invoice.So_hoa_don} (trang {page + 1}): không có dữ liệu đúng hóa đơn.");
                        break;
                    }
                    var products = InvoiceJson.FindProductArray(InvoiceJson.GetDataElement(doc.RootElement));
                    productCount = products?.GetArrayLength() ?? 0;
                }
                catch (JsonException ex)
                {
                    _log($"❌ (Chi tiết HĐ) Lỗi parse JSON HĐ {invoice.So_hoa_don} (trang {page + 1}): {ex.Message}");
                    break;
                }

                // Trang đầu luôn giữ (Tra cứu cần thông tin chung); trang sau rỗng thì bỏ
                if (page == 0 || productCount > 0) pages.Add(json);
                if (productCount < ProductPageSize)
                {
                    complete = true;
                    break;
                }
            }

            if (!complete) return null;
            if (cacheable) _cache[invoice.Id] = pages;
            if (_store != null && !string.IsNullOrEmpty(own))
            {
                if (pendingSaves != null)
                {
                    lock (pendingSaves) pendingSaves.Add((invoice, pages));
                    return pages;
                }
                try
                {
                    _store.Save(own, invoice, pages);
                }
                catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is ArgumentException || ex is UnauthorizedAccessException)
                {
                    _log($"⚠️ (Chi tiết HĐ) Không lưu được chi tiết HĐ {invoice.So_hoa_don} vào máy: {ex.Message}");
                }
            }
            return pages;
        }

        /// <summary>Số HĐ có đủ khóa tra cứu nhưng chưa có chi tiết trong RAM lẫn trên đĩa (không gọi cổng).</summary>
        public int CountMissing(IEnumerable<SearchResult> invoices)
        {
            string? own = _ownTaxCode?.Invoke();
            int missing = 0;
            foreach (var invoice in invoices)
            {
                if (invoice == null || !invoice.HasLookupKeys()) continue;
                if (!string.IsNullOrEmpty(invoice.Id) && _cache.ContainsKey(invoice.Id)) continue;
                try
                {
                    if (_store != null && !string.IsNullOrEmpty(own) && _store.Has(own, invoice)) continue;
                }
                catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is ArgumentException || ex is UnauthorizedAccessException)
                {
                    _log($"⚠️ (Chi tiết HĐ) Không đọc được kho chi tiết trong máy: {ex.Message}");
                }
                missing++;
            }
            return missing;
        }

        /// <summary>
        /// Tải chi tiết cho cả danh sách (song song có giới hạn). Kết quả trả theo đúng thứ tự danh sách.
        /// onCompleted(n) báo số HĐ đã xong, chạy trên SynchronizationContext của nơi gọi (UI thread).
        /// </summary>
        public async Task<IReadOnlyList<IReadOnlyList<string>?>> PrefetchAsync(IReadOnlyList<SearchResult> invoices, Action<int>? onCompleted = null, CancellationToken ct = default, bool allowPortal = true,
            bool forceRefresh = false, string? ownerTaxCode = null)
        {
            string? own = ResolveOwner(ownerTaxCode);
            var pendingSaves = new List<(SearchResult Invoice, IReadOnlyList<string> Pages)>();
            try
            {
                return await PrefetchCoreAsync(invoices, onCompleted, ct, allowPortal, forceRefresh, own, pendingSaves).ConfigureAwait(false);
            }
            finally
            {
                // Lưu một lần cho cả lô (mỗi file tháng ghi một lần), kể cả khi bị hủy giữa chừng
                if (pendingSaves.Count > 0 && _store != null && !string.IsNullOrEmpty(own))
                {
                    try
                    {
                        _store.SaveMany(own, pendingSaves);
                    }
                    catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is ArgumentException || ex is UnauthorizedAccessException)
                    {
                        _log($"⚠️ (Chi tiết HĐ) Không lưu được chi tiết {pendingSaves.Count} HĐ vào máy: {ex.Message}");
                    }
                }
            }
        }

        private async Task<IReadOnlyList<IReadOnlyList<string>?>> PrefetchCoreAsync(IReadOnlyList<SearchResult> invoices, Action<int>? onCompleted, CancellationToken ct,
            bool allowPortal, bool forceRefresh, string? own, List<(SearchResult Invoice, IReadOnlyList<string> Pages)> pendingSaves)
        {
            var context = SynchronizationContext.Current;
            int completed = 0;

            void Report()
            {
                int n = Interlocked.Increment(ref completed);
                if (onCompleted == null) return;
                if (context != null) context.Post(_ => onCompleted(n), null);
                else onCompleted(n);
            }

            async Task<IReadOnlyList<string>?> RunOne(SearchResult invoice)
            {
                try
                {
                    return await GetCoreAsync(invoice, ct, allowPortal, forceRefresh, own, pendingSaves).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    return null; // Người dùng hủy: không báo lỗi, không có dữ liệu
                }
                catch (Exception ex)
                {
                    _log($"❌ (Chi tiết HĐ) Lỗi khác khi xử lý HĐ {invoice?.So_hoa_don}: {ex.Message}");
                    return null;
                }
                finally
                {
                    Report();
                }
            }

            var tasks = new Task<IReadOnlyList<string>?>[invoices.Count];
            for (int i = 0; i < invoices.Count; i++) tasks[i] = RunOne(invoices[i]);
            return await Task.WhenAll(tasks).ConfigureAwait(false);
        }

        private async Task<string?> FetchPageAsync(SearchResult invoice, int page, CancellationToken ct)
        {
            string url = GdtApi.BuildDetailUrl(invoice.Ma_so_thue, invoice.Ky_hieu_hoa_don,
                invoice.So_hoa_don!.Value, invoice.Ky_hieu_ma_so!.Value, page, ProductPageSize, invoice.May_tinh_tien == true);
            string label = $"HĐ {invoice.Ky_hieu_hoa_don}-{invoice.So_hoa_don} (trang {page + 1})";

            for (int attempt = 0; ; attempt++)
            {
                bool canRetry = attempt < _retryDelays.Length;
                TimeSpan wait = canRetry ? _retryDelays[attempt] : TimeSpan.Zero;
                await _gate.WaitAsync(ct).ConfigureAwait(false);
                await _throttle.WaitAsync(ct).ConfigureAwait(false);
                try
                {
                    using var req = GdtApi.CreateRequest(HttpMethod.Get, url, "application/json", _getJwtToken());
                    using var response = await _client.SendAsync(req, ct).ConfigureAwait(false);
                    string body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                    if (response.IsSuccessStatusCode) return body;

                    int status = (int)response.StatusCode;
                    bool transient = status == (int)HttpStatusCode.TooManyRequests || status >= 500;
                    if (!transient || !canRetry)
                    {
                        _log($"❌ (Chi tiết HĐ) Lỗi API {label}: {status} {response.StatusCode} - {Truncate(body)}");
                        return null;
                    }
                    if (status == (int)HttpStatusCode.TooManyRequests)
                    {
                        // Cổng báo quá tải: cả các request chi tiết song song cùng dừng chờ, tôn trọng Retry-After
                        wait = RateLimitGate.DelayFor(attempt, response, _retryDelays, DateTime.UtcNow);
                        _gate.PauseFor(wait);
                    }
                    _log($"⚠️ (Chi tiết HĐ) {label} trả {status}, chờ {Math.Ceiling(wait.TotalSeconds)} giây rồi thử lại lần {attempt + 1}...");
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw; // Hủy của người dùng; timeout của HttpClient không rơi vào đây
                }
                catch (HttpRequestException ex) when (canRetry)
                {
                    _log($"⚠️ (Chi tiết HĐ) Lỗi kết nối {label}: {ex.Message}, thử lại lần {attempt + 1}...");
                }
                catch (HttpRequestException ex)
                {
                    _log($"❌ (Chi tiết HĐ) Lỗi kết nối {label}: {ex.Message}");
                    return null;
                }
                catch (Exception ex)
                {
                    _log($"❌ (Chi tiết HĐ) Lỗi khác {label}: {ex.Message}");
                    return null;
                }
                finally
                {
                    _throttle.Release();
                }

                await Task.Delay(wait, ct).ConfigureAwait(false);
            }
        }

        internal static string Truncate(string text) =>
            string.IsNullOrEmpty(text) || text.Length <= 300 ? text : text.Substring(0, 300) + "...";
    }
}
