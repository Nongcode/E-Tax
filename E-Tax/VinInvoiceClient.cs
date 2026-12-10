using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace E_Tax
{
    // ───────── DTOs ─────────

    internal sealed record VinInvoiceUserInfo(
        [property: JsonPropertyName("tenantBranchId")] int TenantBranchId,
        [property: JsonPropertyName("tenantTaxCode")] string TenantTaxCode,
        [property: JsonPropertyName("name")] string Name);

    internal sealed record VinInvoiceItem(
        [property: JsonPropertyName("id")] long Id,
        [property: JsonPropertyName("invoiceSeri")] string? InvoiceSeri,
        [property: JsonPropertyName("invoiceNumber")] int? InvoiceNumber,
        [property: JsonPropertyName("invoiceNo")] string? InvoiceNo,
        [property: JsonPropertyName("issueDate")] string? IssueDate,
        [property: JsonPropertyName("templateCode")] string? TemplateCode,
        [property: JsonPropertyName("buyerTaxCode")] string? BuyerTaxCode,
        [property: JsonPropertyName("buyerUnitName")] string? BuyerUnitName,
        [property: JsonPropertyName("totalAmountWithoutVAT")] decimal? TotalAmountWithoutVAT,
        [property: JsonPropertyName("totalVATAmount")] decimal? TotalVATAmount,
        [property: JsonPropertyName("totalAmountWithVAT")] decimal? TotalAmountWithVAT,
        [property: JsonPropertyName("tenantTaxCode")] string? TenantTaxCode,
        [property: JsonPropertyName("invoiceStatus")] int? InvoiceStatus,
        [property: JsonPropertyName("currencyCode")] string? CurrencyCode)
    {
        /// <summary>1 gốc · 3 thay thế · 5 điều chỉnh thông tin · 7 xóa bỏ · 8 điều chỉnh nhiều yếu tố · 9 điều chỉnh tiền · 11 sai sót.</summary>
        [JsonPropertyName("adjustmentType")]
        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? AdjustmentType { get; init; }

        /// <summary>Trạng thái bị xử lý của HĐ gốc: 0 bình thường · 1 bị điều chỉnh thông tin · 2 bị điều chỉnh tiền · 3 bị thay thế.</summary>
        [JsonPropertyName("adjustedStatus")]
        public int? AdjustedStatus { get; init; }

        [JsonPropertyName("originalInvoiceNo")]
        public string? OriginalInvoiceNo { get; init; }
    }

    /// <summary>Lỗi từ SInvoice; <see cref="SessionExpired"/> = phiên hết hạn và không đăng nhập lại được.</summary>
    internal sealed class VinInvoiceException(int status, string message, bool sessionExpired) : Exception(message)
    {
        public int Status { get; } = status;
        public bool SessionExpired { get; } = sessionExpired;
    }

    // ───────── Client ─────────

    /// <summary>
    /// Client gọi API VinInvoice (Viettel) để lấy danh sách hóa đơn bán ra.
    /// Auth bằng session cookie sau POST /api/auth/login — không cần Bearer token.
    /// </summary>
    internal sealed class VinInvoiceClient : IDisposable
    {
        private const string BaseUrl = "https://vinvoice.viettel.vn/api/";
        /// <summary>Cluster của tài khoản (đọc từ einvoiceuaa/api/account); mặc định cluster7 nếu không đọc được.</summary>
        private string Cluster = "cluster7";

        private readonly HttpClient _http;
        private readonly CookieContainer? _cookies;
        private VinInvoiceUserInfo? _user;

        // Tài khoản chỉ giữ trong bộ nhớ của phiên để đăng nhập lại khi cookie hết hạn — không ghi xuống đĩa, không ghi log
        private string? _username;
        private string? _password;

        public string? TenantTaxCode => _user?.TenantTaxCode;
        public string? CompanyName => _user?.Name;
        public bool IsLoggedIn => _user != null;

        /// <summary>Ghi chú vận hành (hết phiên, đăng nhập lại, lỗi máy chủ). Không bao giờ chứa mật khẩu/cookie/nội dung hóa đơn.</summary>
        public Action<string>? Log { get; set; }

        public VinInvoiceClient()
        {
            _cookies = new CookieContainer();
            var handler = new HttpClientHandler
            {
                CookieContainer = _cookies,
                UseCookies = true,
                AllowAutoRedirect = true,
            };
            _http = new HttpClient(handler)
            {
                BaseAddress = new Uri(BaseUrl),
                Timeout = TimeSpan.FromMinutes(5),
            };
            _http.DefaultRequestHeaders.Add("Accept-Language", "vi");
        }

        /// <summary>Cho test: dùng handler giả.</summary>
        internal VinInvoiceClient(HttpMessageHandler handler)
        {
            _http = new HttpClient(handler) { BaseAddress = new Uri(BaseUrl) };
        }

        /// <summary>Đăng nhập; trả về true nếu thành công.</summary>
        public async Task<bool> LoginAsync(string username, string password, CancellationToken ct = default)
        {
            // Bỏ cookie phiên cũ (đã hết hạn) trước khi đăng nhập lại
            if (_cookies != null)
                foreach (Cookie c in _cookies.GetAllCookies()) c.Expired = true;

            var body = new { username, password, rememberMe = false, captcha = "" };
            using var resp = await _http.PostAsJsonAsync("auth/login", body, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return false;

            // Cluster chứa dữ liệu hóa đơn của tài khoản (trang web gọi đúng request này sau đăng nhập)
            using (var acc = await _http.GetAsync("services/einvoiceuaa/api/account", ct).ConfigureAwait(false))
            {
                if (acc.IsSuccessStatusCode &&
                    FindCluster(await acc.Content.ReadAsStringAsync(ct).ConfigureAwait(false)) is string cluster)
                    Cluster = cluster;
            }

            // Lấy thông tin tài khoản (tenantBranchId, tenantTaxCode, name)
            using var info = await _http.GetAsync(
                $"{Cluster}/services/einvoiceapplication/api/e-invoice/get-login-user", ct).ConfigureAwait(false);
            if (!info.IsSuccessStatusCode) return false;

            using var doc = JsonDocument.Parse(await info.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            if (!doc.RootElement.TryGetProperty("data", out var data)) return false;
            _user = data.Deserialize<VinInvoiceUserInfo>();
            if (_user == null) return false;
            _username = username;
            _password = password;
            return true;
        }

        /// <summary>Phiên còn sống không — gọi đúng request thông tin tài khoản mà trang SInvoice gọi.</summary>
        private async Task<bool> IsSessionAliveAsync(CancellationToken ct)
        {
            try
            {
                using var acc = await _http.GetAsync("services/einvoiceuaa/api/account", ct).ConfigureAwait(false);
                return acc.IsSuccessStatusCode;
            }
            catch (HttpRequestException) { return false; }
        }

        /// <summary>
        /// GET có xử lý hết phiên: khi máy chủ trả 401/403/5xx thì kiểm tra phiên;
        /// nếu phiên đã hết thì đăng nhập lại bằng tài khoản trong bộ nhớ và thử lại đúng một lần.
        /// Lỗi còn lại ném <see cref="VinInvoiceException"/> kèm lời báo của máy chủ.
        /// </summary>
        private async Task<HttpResponseMessage> GetWithReloginAsync(string url, CancellationToken ct)
        {
            for (int attempt = 0; ; attempt++)
            {
                var resp = await _http.GetAsync(url, ct).ConfigureAwait(false);
                if (resp.IsSuccessStatusCode) return resp;

                int code = (int)resp.StatusCode;
                string message = ServerMessage(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                resp.Dispose();

                bool maybeExpired = code is 401 or 403 || code >= 500;
                if (attempt == 0 && maybeExpired && !await IsSessionAliveAsync(ct).ConfigureAwait(false))
                {
                    Log?.Invoke($"SInvoice trả HTTP {code}: phiên đăng nhập đã hết hạn, đăng nhập lại.");
                    if (_username == null || _password == null ||
                        !await LoginAsync(_username, _password, ct).ConfigureAwait(false))
                    {
                        _user = null;
                        throw new VinInvoiceException(code, "Phiên SInvoice đã hết hạn và không đăng nhập lại được. Vui lòng đăng nhập lại.", sessionExpired: true);
                    }
                    Log?.Invoke("Đăng nhập lại SInvoice thành công, lấy tiếp.");
                    continue;
                }

                Log?.Invoke($"SInvoice trả HTTP {code}{(attempt > 0 ? " (sau khi đăng nhập lại)" : ", phiên vẫn còn")}: {message}");
                throw new VinInvoiceException(code,
                    $"SInvoice báo lỗi (HTTP {code}){(message.Length > 0 ? ": " + message : ".")}", sessionExpired: false);
            }
        }

        /// <summary>Lấy lời báo lỗi ngắn gọn trong phản hồi lỗi (message/title/detail), cắt tối đa 200 ký tự.</summary>
        internal static string ServerMessage(string? body)
        {
            if (string.IsNullOrWhiteSpace(body)) return "";
            string? msg = null;
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                    foreach (var key in new[] { "message", "title", "detail", "error" })
                        if (doc.RootElement.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String &&
                            !string.IsNullOrWhiteSpace(v.GetString()))
                        { msg = v.GetString(); break; }
            }
            catch (JsonException) { }
            // Không phải JSON (trang HTML lỗi…) → không đưa nguyên văn vào log
            if (msg == null) return "";
            msg = System.Text.RegularExpressions.Regex.Replace(msg, @"\s+", " ").Trim();
            return msg.Length > 200 ? msg[..200] + "…" : msg;
        }

        /// <summary>Chia [from, to] theo tháng dương lịch — mỗi lần tìm chỉ một tháng như trên trang SInvoice.</summary>
        internal static List<(DateTime From, DateTime To)> SplitByMonth(DateTime from, DateTime to)
        {
            var parts = new List<(DateTime, DateTime)>();
            var cur = from;
            while (cur <= to)
            {
                var monthEnd = new DateTime(cur.Year, cur.Month, 1).AddMonths(1).AddTicks(-1);
                var end = monthEnd < to ? monthEnd : to;
                parts.Add((cur, end));
                cur = monthEnd.AddTicks(1);
            }
            return parts;
        }

        /// <summary>
        /// Mốc giờ Việt Nam (UTC+7, không đổi giờ mùa hè) → chuỗi UTC gửi SInvoice, giống trang web SInvoice:
        /// 01/11 00:00 giờ VN → "2026-10-31T17:00:00.000Z". Gửi thẳng giờ VN kèm "Z" thì SInvoice hiểu lệch 7 giờ
        /// và lấy cả hóa đơn ngày đầu tháng sau (đã gặp: tìm tháng 11 ra 3 HĐ ngày 01/12).
        /// </summary>
        internal static string ToPortalUtc(DateTime vietnamTime) =>
            DateTime.SpecifyKind(vietnamTime, DateTimeKind.Unspecified).AddHours(-7)
                .ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>
        /// Lấy hóa đơn bán ra theo khoảng ngày giờ Việt Nam (vd 01/11 00:00 → 30/11 23:59:59). Tự phân trang cho đến hết.
        /// </summary>
        public async Task<List<VinInvoiceItem>> GetSoldInvoicesAsync(
            DateTime fromVn, DateTime toVn,
            int pageSize = 50,
            Action<int, int>? onProgress = null,
            CancellationToken ct = default)
        {
            if (_user == null) throw new InvalidOperationException("Chưa đăng nhập VinInvoice.");

            var all = new List<VinInvoiceItem>();
            int doneBefore = 0;
            foreach (var (partFrom, partTo) in SplitByMonth(fromVn, toVn))
            {
                string from = ToPortalUtc(partFrom);
                string to = ToPortalUtc(partTo);
                int page = 0;
                int totalPages = 1;
                int partTotal = 0;

                while (page < totalPages)
                {
                    ct.ThrowIfCancellationRequested();
                    if (_user == null) throw new InvalidOperationException("Chưa đăng nhập SInvoice.");
                    // Cluster/branchId đọc lại mỗi trang: có thể đổi sau khi đăng nhập lại
                    string url = $"{Cluster}/services/einvoiceapplication/api/invoice/search" +
                        $"?page={page}&size={pageSize}" +
                        $"&createdDate.greaterThanOrEqual={Uri.EscapeDataString(from)}" +
                        $"&createdDate.lessThanOrEqual={Uri.EscapeDataString(to)}" +
                        $"&supplierId.equals={_user.TenantBranchId}" +
                        $"&dateType.equals=0&invoiceStatus.equals=1&invoiceTypeId.notEquals=52" +
                        $"&sort=issueDate,desc&sort=invoiceNumber,desc";

                    using var resp = await GetWithReloginAsync(url, ct).ConfigureAwait(false);
                    using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                    if (!doc.RootElement.TryGetProperty("data", out var dataEl)) break;

                    var content = dataEl.GetProperty("content").Deserialize<List<VinInvoiceItem>>();
                    if (content == null || content.Count == 0) break;

                    all.AddRange(content);
                    totalPages = dataEl.GetProperty("totalPages").GetInt32();
                    partTotal = dataEl.GetProperty("totalElements").GetInt32();
                    page++;
                    onProgress?.Invoke(all.Count, doneBefore + partTotal);
                }
                doneBefore += partTotal;
            }
            return all;
        }

        /// <summary>Convert VinInvoice item → SearchResult để dùng chung với code hiện tại.</summary>
        public static SearchResult ToSearchResult(VinInvoiceItem v)
        {
            // Ký hiệu mẫu số lấy từ templateCode "1/002" → 1
            int? khmshdon = null;
            if (v.TemplateCode is string tc)
            {
                var slash = tc.IndexOf('/');
                if (slash > 0 && int.TryParse(tc[..slash], out int n)) khmshdon = n;
            }

            // Ngày lập: issueDate là ISO 8601 UTC ("2026-12-03T09:24:56Z"), format thành dd/MM/yyyy
            string ngayLap = "";
            if (v.IssueDate is string iso && DateTime.TryParse(iso, null,
                System.Globalization.DateTimeStyles.RoundtripKind, out var dt))
                ngayLap = dt.ToLocalTime().ToString("dd/MM/yyyy");

            return new SearchResult
            {
                Id = "VIN-" + v.Id,
                Ma_so_thue = v.TenantTaxCode ?? "",       // MST bên bán (người phát hành)
                Ky_hieu_ma_so = khmshdon,
                Ky_hieu_hoa_don = v.InvoiceSeri ?? "",
                So_hoa_don = v.InvoiceNumber,
                Ngay_lap = ngayLap,
                Thong_tin_hoa_don = "",                    // tên bên bán - sẽ điền sau nếu cần
                Ma_so_thue_nguoi_mua = v.BuyerTaxCode,
                Ten_nguoi_mua = v.BuyerUnitName,
                Tong_tien_chua_thue = v.TotalAmountWithoutVAT,
                Tong_tien_thue = v.TotalVATAmount,
                Tong_tien_thanh_toan = v.TotalAmountWithVAT,
                Don_vi_tien_te = v.CurrencyCode ?? "VND",
                Loai_hoa_don = "Bán ra",
                Mau_hoa_don = v.TemplateCode,
                Ma_dieu_chinh_nguon = StatusCode(v.AdjustmentType, v.AdjustedStatus),
                Trang_thai_hoa_don = CommonStatus(v.AdjustmentType, v.AdjustedStatus),
                Hoa_don_lien_quan = v.OriginalInvoiceNo,
            };
        }

        /// <summary>Mã trạng thái nguồn SInvoice: ưu tiên adjustedStatus (HĐ gốc bị thay thế/điều chỉnh) trước adjustmentType.</summary>
        public static string StatusCode(string? adjustmentType, int? adjustedStatus) => adjustedStatus switch
        {
            1 => "adj:1",
            2 => "adj:2",
            3 => "adj:3",
            _ => string.IsNullOrEmpty(adjustmentType) ? "1" : adjustmentType,
        };

        /// <summary>Nhãn trạng thái đúng như cột "Trạng thái" trên trang SInvoice.</summary>
        public static string AdjustmentLabel(string? adjustmentType) => adjustmentType switch
        {
            null or "" or "1" => "Đã phát hành",
            "3" => "Hóa đơn thay thế",
            "5" => "Hóa đơn điều chỉnh thông tin",
            "7" => "Hóa đơn xóa bỏ",
            "8" => "Hóa đơn điều chỉnh nhiều yếu tố",
            "9" => "Hóa đơn điều chỉnh tiền",
            "11" => "Hóa đơn sai sót",
            "adj:1" => "Bị điều chỉnh thông tin",
            "adj:2" => "Bị điều chỉnh tiền",
            "adj:3" => "Bị thay thế",
            _ => "Loại " + adjustmentType,
        };

        /// <summary>Quy về mã trạng thái chung của app (như "tthai" của cổng thuế) để so sánh, KPI, lọc dùng chung.</summary>
        private static int? CommonStatus(string? adjustmentType, int? adjustedStatus) => adjustedStatus switch
        {
            1 or 2 => 5, // Bị điều chỉnh
            3 => 4,      // Bị thay thế
            _ => adjustmentType switch
            {
                null or "" or "1" => 1,
                "3" => 2,
                "5" or "8" or "9" => 3,
                "7" => 6,
                _ => null,
            }
        };

        /// <summary>
        /// Tải ZIP gốc (XML + PDF) của một hóa đơn — đúng request nút "Tải về ZIP" trên trang SInvoice gọi.
        /// Trả về mã HTTP và nội dung (null nếu lỗi).
        /// </summary>
        public async Task<(HttpStatusCode Status, byte[]? Zip)> DownloadInvoiceZipAsync(long invoiceId, CancellationToken ct = default)
        {
            if (_user == null) throw new InvalidOperationException("Chưa đăng nhập VinInvoice.");
            try
            {
                using var resp = await GetWithReloginAsync(
                    $"{Cluster}/services/einvoicequery/api/invoice/download/invoice-zip/{invoiceId}", ct).ConfigureAwait(false);
                return (resp.StatusCode, await resp.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false));
            }
            catch (VinInvoiceException ex) when (!ex.SessionExpired)
            {
                return ((HttpStatusCode)ex.Status, null);
            }
        }

        /// <summary>Tìm "invoiceCluster" ở bất kỳ mức nào; chỉ nhận dạng "clusterN" để không ghép đường dẫn lạ vào URL.</summary>
        internal static string? FindCluster(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                return Find(doc.RootElement);
            }
            catch (JsonException)
            {
                return null;
            }

            static string? Find(JsonElement e)
            {
                if (e.ValueKind == JsonValueKind.Object)
                {
                    foreach (var p in e.EnumerateObject())
                    {
                        if (p.Name == "invoiceCluster" && p.Value.ValueKind == JsonValueKind.String &&
                            System.Text.RegularExpressions.Regex.IsMatch(p.Value.GetString()!, @"^cluster\d{1,3}$"))
                            return p.Value.GetString();
                        if (Find(p.Value) is string inner) return inner;
                    }
                }
                else if (e.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in e.EnumerateArray())
                        if (Find(item) is string inner) return inner;
                }
                return null;
            }
        }

        /// <summary>Id hóa đơn VinInvoice từ SearchResult.Id dạng "VIN-123".</summary>
        internal static long? ParseInvoiceId(string? id) =>
            id != null && id.StartsWith("VIN-", StringComparison.Ordinal) && long.TryParse(id[4..], out long n) ? n : null;

        public void Dispose() => _http.Dispose();
    }
}
