using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace E_Tax
{
    internal sealed record EasyInvoiceItem(
        long InvId,
        string Pattern,
        int InvoiceNumber,
        string IssueDate,
        string BuyerName,
        decimal? TotalAmount,
        string StatusText,
        string CqtResult,
        string TenantTaxCode,
        string? CompanyName);

    /// <summary>
    /// Client gọi cổng EasyInvoice (SoftDreams, ASP.NET MVC) theo URL riêng từng doanh nghiệp/MST.
    /// Xác thực bằng cookie (.ASPXAUTH + ASP.NET_SessionId) qua /Account/logon có ảnh CAPTCHA (/Captcha/Show).
    /// </summary>
    internal sealed class EasyInvoiceClient : IDisposable
    {
        private readonly HttpClient _http;
        private readonly CookieContainer _cookies;
        private string? _verificationToken;

        public string BaseUrl { get; }
        public string? TenantTaxCode { get; private set; }
        public string? CompanyName { get; private set; }
        public bool IsLoggedIn { get; private set; }
        public Action<string>? Log { get; set; }

        public EasyInvoiceClient(string portalUrl, HttpMessageHandler? handler = null)
        {
            BaseUrl = NormalizeBaseUrl(portalUrl);
            _cookies = new CookieContainer();
            if (handler == null)
            {
                var h = new HttpClientHandler
                {
                    CookieContainer = _cookies,
                    UseCookies = true,
                    AllowAutoRedirect = true,
                    AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                };
                _http = new HttpClient(h) { Timeout = TimeSpan.FromMinutes(2) };
            }
            else
            {
                _http = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(2) };
            }
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/120.0.0.0 Safari/537.36");
        }

        /// <summary>
        /// Chuẩn hóa về dạng https://{host} (không có path/slash cuối).
        /// Chỉ nhập mã số thuế (10 số, hoặc 10 số-3 số với chi nhánh) thì ghép thành https://{MST}.easyinvoice.com.vn.
        /// </summary>
        public static string NormalizeBaseUrl(string? raw)
        {
            string s = (raw ?? "").Trim();
            if (string.IsNullOrEmpty(s)) throw new ArgumentException("Chưa nhập mã số thuế EasyInvoice.", nameof(raw));
            if (Regex.IsMatch(s, @"^\d{10}(-\d{3})?$")) return $"https://{s}.easyinvoice.com.vn";
            if (!s.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !s.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                s = "https://" + s;
            if (!Uri.TryCreate(s, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
                throw new ArgumentException("Địa chỉ cổng EasyInvoice không hợp lệ.", nameof(raw));
            return $"{uri.Scheme}://{uri.Authority}".TrimEnd('/');
        }

        /// <summary>Tải trang /Account/LogOn (lấy __RequestVerificationToken) và ảnh CAPTCHA từ /Captcha/Show.</summary>
        public async Task<string> LoadCaptchaAsync(CancellationToken ct = default)
        {
            using (var pageResp = await _http.GetAsync($"{BaseUrl}/Account/LogOn", ct).ConfigureAwait(false))
            {
                pageResp.EnsureSuccessStatusCode();
                string html = await pageResp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                _verificationToken = ExtractVerificationToken(html);
            }

            using var capResp = await _http.GetAsync($"{BaseUrl}/Captcha/Show?_={DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}", ct).ConfigureAwait(false);
            capResp.EnsureSuccessStatusCode();
            byte[] bytes = await capResp.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
            string media = capResp.Content.Headers.ContentType?.MediaType ?? "image/png";
            return $"data:{media};base64,{Convert.ToBase64String(bytes)}";
        }

        /// <summary>Đăng nhập vào /Account/logon (chú ý tên trường captcha là "captch").</summary>
        public async Task<bool> LoginAsync(string username, string password, string captcha, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(_verificationToken))
                await LoadCaptchaAsync(ct).ConfigureAwait(false);

            var form = new List<KeyValuePair<string, string>>
            {
                new("__RequestVerificationToken", _verificationToken ?? ""),
                new("ReturnUrl", "/"),
                new("IsThread", "True"),
                new("username", username.Trim()),
                new("password", password),
                new("captch", captcha.Trim()),
            };

            using var content = new FormUrlEncodedContent(form);
            using var resp = await _http.PostAsync($"{BaseUrl}/Account/logon", content, ct).ConfigureAwait(false);

            bool hasAuth = _cookies.GetCookies(new Uri(BaseUrl))[".ASPXAUTH"] != null;
            if (!hasAuth)
            {
                // Fallback cho unit test khi dùng custom handler không quản lý CookieContainer
                string body = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                bool stillLoginPage = body.Contains("/Account/logon", StringComparison.OrdinalIgnoreCase)
                                      || body.Contains("name=\"captch\"", StringComparison.OrdinalIgnoreCase);
                if (!resp.IsSuccessStatusCode || stillLoginPage)
                {
                    IsLoggedIn = false;
                    return false;
                }
            }

            IsLoggedIn = true;
            await LoadCompanyInfoAsync(ct).ConfigureAwait(false);
            return true;
        }

        private async Task LoadCompanyInfoAsync(CancellationToken ct)
        {
            try
            {
                string js = await _http.GetStringAsync($"{BaseUrl}/Scripts/GetCompanyScripts", ct).ConfigureAwait(false);
                var m = Regex.Match(js, @"taxCode\s*=\s*""([^""]+)""", RegexOptions.IgnoreCase);
                if (m.Success) TenantTaxCode = m.Groups[1].Value.Trim();
            }
            catch (Exception ex) { Log?.Invoke("Không đọc được MST công ty: " + ex.Message); }

            // Fallback: lấy MST từ subdomain nếu dạng 0109825288.easyinvoice.com.vn
            if (string.IsNullOrEmpty(TenantTaxCode) && Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri))
            {
                string sub = uri.Host.Split('.')[0];
                if (LocalInvoiceStore.IsValidTaxCode(sub)) TenantTaxCode = sub;
            }

            try
            {
                string html = await _http.GetStringAsync($"{BaseUrl}/Company/DetailCurrent", ct).ConfigureAwait(false);
                var m = Regex.Match(html, @"Tên công ty\s*:?\s*</[^>]+>\s*<[^>]+>([^<]+)<", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                if (m.Success) CompanyName = WebUtility.HtmlDecode(m.Groups[1].Value).Trim();
            }
            catch (Exception) { }
        }

        /// <summary>Lấy toàn bộ hóa đơn bán ra theo khoảng ngày VN trên mọi mẫu số (Pattern) khớp năm.</summary>
        public async Task<List<EasyInvoiceItem>> GetSoldInvoicesAsync(
            DateTime fromVn, DateTime toVn,
            int pageSize = 100,
            Action<int>? onProgress = null,
            CancellationToken ct = default)
        {
            if (!IsLoggedIn) throw new InvalidOperationException("Chưa đăng nhập EasyInvoice.");

            string firstHtml = await _http.GetStringAsync($"{BaseUrl}/EInvoice", ct).ConfigureAwait(false);
            if (firstHtml.Contains("name=\"captch\"", StringComparison.OrdinalIgnoreCase)
                || firstHtml.Contains("/Account/logon", StringComparison.OrdinalIgnoreCase))
            {
                IsLoggedIn = false;
                throw new InvalidOperationException("Phiên EasyInvoice đã hết hạn hoặc chưa đăng nhập được. Vui lòng đăng nhập lại.");
            }

            var discovered = ParsePatterns(firstHtml);
            if (discovered.Count == 0)
            {
                try
                {
                    string pubHtml = await _http.GetStringAsync($"{BaseUrl}/home/GetPublishInfo?index=1", ct).ConfigureAwait(false);
                    discovered = ParsePatternsFromPublishInfo(pubHtml);
                }
                catch (Exception ex) { Log?.Invoke("Không đọc được GetPublishInfo: " + ex.Message); }
            }
            var patterns = SelectPatternsForRange(discovered, fromVn, toVn);
            Log?.Invoke($"Patterns tìm thấy: [{string.Join(", ", discovered)}], chọn cho kỳ {fromVn:dd/MM/yyyy}-{toVn:dd/MM/yyyy}: [{string.Join(", ", patterns)}]");
            if (patterns.Count == 0) patterns.Add("");

            var all = new List<EasyInvoiceItem>();
            string fromStr = Uri.EscapeDataString(fromVn.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
            string toStr = Uri.EscapeDataString(toVn.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));

            foreach (string pattern in patterns)
            {
                int page = 1;
                while (true)
                {
                    ct.ThrowIfCancellationRequested();
                    string url = $"{BaseUrl}/EInvoice?Pattern={Uri.EscapeDataString(pattern)}" +
                                 $"&Status=-1&FromDate={fromStr}&ToDate={toStr}" +
                                 $"&Store=-1&typeInvoice=-1&SortOption=0&Pagesize={pageSize}" +
                                 $"&TCTCheckStatus=0&CombineInvoice=0&FormCollectionJson=%7B%7D&page={page}";

                    string html = await _http.GetStringAsync(url, ct).ConfigureAwait(false);
                    var rows = ParseInvoiceRows(html, pattern, TenantTaxCode ?? "", CompanyName, out string diag);
                    Log?.Invoke($"Pattern '{pattern}' trang {page}: HTML {html.Length} ký tự, đọc được {rows.Count} dòng. {diag}");
                    if (rows.Count == 0) break;

                    all.AddRange(rows);
                    onProgress?.Invoke(all.Count);
                    if (rows.Count < pageSize) break;
                    page++;
                }
            }

            return all;
        }

        /// <summary>Tải file XML gốc (chuẩn NĐ 123 / TT 78) trực tiếp bằng 1 request GET.</summary>
        public async Task<byte[]?> DownloadXmlAsync(long invId, string pattern, CancellationToken ct = default)
        {
            if (!IsLoggedIn) throw new InvalidOperationException("Chưa đăng nhập EasyInvoice.");
            string url = $"{BaseUrl}/EInvoice/DownloadXML?invId={invId}&pattern={Uri.EscapeDataString(pattern)}";
            using var resp = await _http.GetAsync(url, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return null;
            byte[] data = await resp.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
            return data.Length > 0 ? data : null;
        }

        /// <summary>Tải file PDF gốc qua luồng 2 bước của EasyInvoice (/Share/ajxPreview → /EInvoice/DownloadPdfFromAvailableHtml → /EInvoice/Download).</summary>
        public async Task<byte[]?> DownloadPdfAsync(long invId, string pattern, CancellationToken ct = default)
        {
            if (!IsLoggedIn) throw new InvalidOperationException("Chưa đăng nhập EasyInvoice.");

            using var prevReq = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/Share/ajxPreview")
            {
                Content = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string, string>("idInvoice", invId.ToString(CultureInfo.InvariantCulture)),
                    new KeyValuePair<string, string>("pattern", pattern),
                })
            };
            prevReq.Headers.Add("X-Requested-With", "XMLHttpRequest");
            using var prevResp = await _http.SendAsync(prevReq, ct).ConfigureAwait(false);
            if (!prevResp.IsSuccessStatusCode) return null;

            string prevJson = await prevResp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            using var prevDoc = JsonDocument.Parse(prevJson);
            if (!prevDoc.RootElement.TryGetProperty("invData", out var invDataEl) || invDataEl.ValueKind != JsonValueKind.String)
                return null;
            string htmlBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(invDataEl.GetString() ?? ""));

            using var pdfReq = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/EInvoice/DownloadPdfFromAvailableHtml")
            {
                Content = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string, string>("invId", invId.ToString(CultureInfo.InvariantCulture)),
                    new KeyValuePair<string, string>("pattern", pattern),
                    new KeyValuePair<string, string>("html", htmlBase64),
                })
            };
            pdfReq.Headers.Add("X-Requested-With", "XMLHttpRequest");
            using var pdfResp = await _http.SendAsync(pdfReq, ct).ConfigureAwait(false);
            if (!pdfResp.IsSuccessStatusCode) return null;

            string pdfJson = await pdfResp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            using var pdfDoc = JsonDocument.Parse(pdfJson);
            string? fileGuid = pdfDoc.RootElement.TryGetProperty("fileGuid", out var g) ? g.GetString() : null;
            string? fileName = pdfDoc.RootElement.TryGetProperty("fileName", out var fn) ? fn.GetString() : null;
            if (string.IsNullOrEmpty(fileGuid) || string.IsNullOrEmpty(fileName)) return null;

            string dlUrl = $"{BaseUrl}/EInvoice/Download?fileGuid={Uri.EscapeDataString(fileGuid)}&fileName={Uri.EscapeDataString(fileName)}";
            using var dlResp = await _http.GetAsync(dlUrl, ct).ConfigureAwait(false);
            if (!dlResp.IsSuccessStatusCode) return null;
            byte[] pdfBytes = await dlResp.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
            return pdfBytes.Length > 4 && pdfBytes[0] == '%' && pdfBytes[1] == 'P' ? pdfBytes : null;
        }

        // ── Parsers thuần (có unit test) ────────────────────────────────────

        internal static string? ExtractVerificationToken(string html)
        {
            var m = Regex.Match(html, @"name\s*=\s*[""']__RequestVerificationToken[""'][^>]*value\s*=\s*[""']([^""']+)[""']", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value;
            m = Regex.Match(html, @"value\s*=\s*[""']([^""']+)[""'][^>]*name\s*=\s*[""']__RequestVerificationToken[""']", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value : null;
        }

        internal static List<string> ParsePatterns(string html)
        {
            var result = new List<string>();
            var selectMatch = Regex.Match(html, @"<select[^>]*(?:name|id)\s*=\s*[""']Pattern[""'][^>]*>(.*?)</select>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            if (!selectMatch.Success) return result;
            foreach (Match m in Regex.Matches(selectMatch.Groups[1].Value, @"<option([^>]*)>(.*?)</option>", RegexOptions.IgnoreCase | RegexOptions.Singleline))
            {
                var valMatch = Regex.Match(m.Groups[1].Value, @"value\s*=\s*[""']([^""']*)[""']", RegexOptions.IgnoreCase);
                string val = WebUtility.HtmlDecode(valMatch.Success ? valMatch.Groups[1].Value : StripHtml(m.Groups[2].Value)).Trim();
                if (!string.IsNullOrEmpty(val) && !val.StartsWith("--") && !result.Contains(val, StringComparer.OrdinalIgnoreCase))
                    result.Add(val);
            }
            return result;
        }

        internal static List<string> ParsePatternsFromPublishInfo(string html)
        {
            var result = new List<string>();
            foreach (Match m in Regex.Matches(html, @"\b([1-6][CK]\d{2}[A-Z]{3})\b"))
            {
                string val = m.Groups[1].Value;
                if (!result.Contains(val, StringComparer.OrdinalIgnoreCase))
                    result.Add(val);
            }
            return result;
        }

        internal static List<string> SelectPatternsForRange(IReadOnlyList<string> patterns, DateTime from, DateTime to)
        {
            if (patterns.Count <= 1) return patterns.ToList();
            var years = new HashSet<string>();
            for (int y = from.Year; y <= to.Year; y++) years.Add((y % 100).ToString("D2", CultureInfo.InvariantCulture));

            // Mẫu TT78 dạng 1C26TMT, 1K25TAA (vị trí 2..4 là 2 chữ số năm)
            var matched = patterns.Where(p => p.Length >= 4 && char.IsDigit(p[2]) && char.IsDigit(p[3]) && years.Contains(p.Substring(2, 2))).ToList();
            return matched.Count > 0 ? matched : patterns.ToList();
        }

        internal static List<EasyInvoiceItem> ParseInvoiceRows(string html, string pattern, string taxCode, string? companyName) =>
            ParseInvoiceRows(html, pattern, taxCode, companyName, out _);

        internal static List<EasyInvoiceItem> ParseInvoiceRows(string html, string pattern, string taxCode, string? companyName, out string diagnostic)
        {
            var items = new List<EasyInvoiceItem>();
            var rawRows = ExtractRows(html);
            int maxCells = 0;
            string sampleLayout = "";

            // Tìm vị trí cột từ dòng tiêu đề <th> (nếu có), mặc định dùng thứ tự 16 cột của /EInvoice
            int colSo = 1, colBuyer = 2, colDate = 5, colTotal = 6, colStatus = 7, colCqt = 10;
            bool mappedFromHeader = false;

            foreach (string rowHtml in rawRows)
            {
                var (cells, isHeaderRow) = ExtractCells(rowHtml);
                if (cells.Count > maxCells)
                {
                    maxCells = cells.Count;
                    sampleLayout = string.Join(" | ", cells.Take(12).Select((c, idx) => $"[{idx}]:len={c.Length}"));
                }

                if (isHeaderRow && !mappedFromHeader && cells.Count >= 10)
                {
                    int FindCol(params string[] names) => cells.FindIndex(c => names.Any(n => string.Equals(c.Trim(), n, StringComparison.OrdinalIgnoreCase)));
                    int iSo = FindCol("Số", "Số HĐ", "Số hóa đơn");
                    int iBuyer = FindCol("Tên khách hàng", "Khách hàng", "Người mua");
                    int iDate = FindCol("Ngày tạo", "Ngày lập", "Ngày hóa đơn");
                    int iTotal = FindCol("Tổng tiền", "Thành tiền");
                    int iStatus = FindCol("Trạng thái");
                    int iCqt = FindCol("KQ CQT", "Kết quả CQT");
                    if (iSo >= 0 && iDate >= 0 && iStatus >= 0)
                    {
                        colSo = iSo;
                        if (iBuyer >= 0) colBuyer = iBuyer;
                        colDate = iDate;
                        if (iTotal >= 0) colTotal = iTotal;
                        colStatus = iStatus;
                        if (iCqt >= 0) colCqt = iCqt;
                        mappedFromHeader = true;
                    }
                    continue;
                }

                if (cells.Count < 10) continue;

                // Bỏ qua "Mới tạo lập" (hóa đơn nháp chưa có số HĐ)
                string soRaw = colSo < cells.Count ? cells[colSo] : "";
                string soText = Regex.Replace(soRaw, @"\s+", "");
                if (!int.TryParse(soText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int invNo)) continue;

                string statusText = colStatus < cells.Count ? cells[colStatus].Trim() : "";
                if (statusText.Contains("Mới tạo lập", StringComparison.OrdinalIgnoreCase)) continue;

                long invId = ExtractInvoiceId(rowHtml);
                string buyerName = colBuyer < cells.Count ? cells[colBuyer].Trim() : "";
                string dateText = colDate < cells.Count ? cells[colDate].Trim() : "";
                decimal? total = colTotal < cells.Count ? ParseVnd(cells[colTotal]) : null;
                string cqtResult = colCqt < cells.Count ? cells[colCqt].Trim() : "";

                items.Add(new EasyInvoiceItem(
                    InvId: invId,
                    Pattern: pattern,
                    InvoiceNumber: invNo,
                    IssueDate: dateText,
                    BuyerName: buyerName,
                    TotalAmount: total,
                    StatusText: statusText,
                    CqtResult: cqtResult,
                    TenantTaxCode: taxCode,
                    CompanyName: companyName));
            }

            diagnostic = $"rows={rawRows.Count}, maxCells={maxCells}, hdr={mappedFromHeader}, sample=({sampleLayout})";
            return items;
        }

        /// <summary>Tách từng khối &lt;tr&gt;...&lt;/tr&gt; bằng bộ quét thẻ (chống lỗi bảng lồng nhau hoặc thiếu thẻ đóng).</summary>
        private static List<string> ExtractRows(string html)
        {
            var rows = new List<string>();
            int pos = 0;
            while (pos < html.Length)
            {
                int start = FindTagStart(html, "tr", pos);
                if (start < 0) break;
                int openEnd = html.IndexOf('>', start);
                if (openEnd < 0) break;

                int tableDepth = 0;
                int scan = openEnd + 1;
                int rowEnd = html.Length;
                while (scan < html.Length)
                {
                    int nextLt = html.IndexOf('<', scan);
                    if (nextLt < 0) break;
                    if (IsTagAt(html, nextLt, "table"))
                    {
                        tableDepth++;
                        scan = nextLt + 6;
                    }
                    else if (IsClosingTagAt(html, nextLt, "table"))
                    {
                        if (tableDepth > 0) { tableDepth--; scan = nextLt + 7; continue; }
                        rowEnd = nextLt;
                        scan = nextLt;
                        break;
                    }
                    else if (tableDepth == 0 && IsClosingTagAt(html, nextLt, "tr"))
                    {
                        rowEnd = nextLt;
                        int gt = html.IndexOf('>', nextLt);
                        scan = gt < 0 ? html.Length : gt + 1;
                        break;
                    }
                    else if (tableDepth == 0 && (IsTagAt(html, nextLt, "tr") || IsClosingTagAt(html, nextLt, "tbody")))
                    {
                        rowEnd = nextLt;
                        scan = nextLt;
                        break;
                    }
                    else
                    {
                        scan = nextLt + 1;
                    }
                }

                rows.Add(html[(openEnd + 1)..rowEnd]);
                pos = scan;
            }
            return rows;
        }

        private static (List<string> Cells, bool IsHeaderRow) ExtractCells(string rowHtml)
        {
            var cells = new List<string>();
            int thCount = 0;
            int tdCount = 0;
            int pos = 0;

            while (pos < rowHtml.Length)
            {
                int nextTd = FindTagStart(rowHtml, "td", pos);
                int nextTh = FindTagStart(rowHtml, "th", pos);
                int start = (nextTd >= 0 && (nextTh < 0 || nextTd < nextTh)) ? nextTd : nextTh;
                if (start < 0) break;
                bool isTh = start == nextTh;
                string tag = isTh ? "th" : "td";
                if (isTh) thCount++; else tdCount++;

                int openEnd = rowHtml.IndexOf('>', start);
                if (openEnd < 0) break;

                int tableDepth = 0;
                int scan = openEnd + 1;
                int cellEnd = rowHtml.Length;
                while (scan < rowHtml.Length)
                {
                    int nextLt = rowHtml.IndexOf('<', scan);
                    if (nextLt < 0) break;
                    if (IsTagAt(rowHtml, nextLt, "table")) { tableDepth++; scan = nextLt + 6; }
                    else if (IsClosingTagAt(rowHtml, nextLt, "table") && tableDepth > 0) { tableDepth--; scan = nextLt + 7; }
                    else if (tableDepth == 0 && IsClosingTagAt(rowHtml, nextLt, tag))
                    {
                        cellEnd = nextLt;
                        int gt = rowHtml.IndexOf('>', nextLt);
                        scan = gt < 0 ? rowHtml.Length : gt + 1;
                        break;
                    }
                    else if (tableDepth == 0 && (IsTagAt(rowHtml, nextLt, "td") || IsTagAt(rowHtml, nextLt, "th")))
                    {
                        cellEnd = nextLt;
                        scan = nextLt;
                        break;
                    }
                    else
                    {
                        scan = nextLt + 1;
                    }
                }

                cells.Add(StripHtml(rowHtml[(openEnd + 1)..cellEnd]));
                pos = scan;
            }

            return (cells, thCount > 0 && tdCount == 0);
        }

        private static int FindTagStart(string html, string tagName, int startIndex)
        {
            int idx = startIndex;
            while (idx < html.Length)
            {
                int lt = html.IndexOf('<', idx);
                if (lt < 0) return -1;
                if (IsTagAt(html, lt, tagName)) return lt;
                idx = lt + 1;
            }
            return -1;
        }

        private static bool IsTagAt(string html, int ltIndex, string tagName)
        {
            int after = ltIndex + 1 + tagName.Length;
            if (after > html.Length) return false;
            if (string.Compare(html, ltIndex + 1, tagName, 0, tagName.Length, StringComparison.OrdinalIgnoreCase) != 0)
                return false;
            if (after == html.Length) return true;
            char next = html[after];
            return char.IsWhiteSpace(next) || next == '>' || next == '/';
        }

        private static bool IsClosingTagAt(string html, int ltIndex, string tagName)
        {
            int after = ltIndex + 2 + tagName.Length;
            if (after > html.Length || ltIndex + 1 >= html.Length || html[ltIndex + 1] != '/') return false;
            if (string.Compare(html, ltIndex + 2, tagName, 0, tagName.Length, StringComparison.OrdinalIgnoreCase) != 0)
                return false;
            if (after == html.Length) return true;
            char next = html[after];
            return char.IsWhiteSpace(next) || next == '>';
        }

        internal static long ExtractInvoiceId(string rowHtml)
        {
            var m = Regex.Match(rowHtml, @"(?:ajxPreview|viewInvoice|DownloadXML|invId=|idInvoice=|Edit/)\s*\(?\s*['""]?(\d{4,})", RegexOptions.IgnoreCase);
            if (m.Success && long.TryParse(m.Groups[1].Value, out long id)) return id;
            m = Regex.Match(rowHtml, @"data-(?:id|inv|invoice(?:id)?)\s*=\s*[""'](\d{4,})[""']", RegexOptions.IgnoreCase);
            if (m.Success && long.TryParse(m.Groups[1].Value, out id)) return id;
            m = Regex.Match(rowHtml, @"onclick\s*=\s*[""'][^""']*\b(\d{5,})\b", RegexOptions.IgnoreCase);
            if (m.Success && long.TryParse(m.Groups[1].Value, out id)) return id;
            m = Regex.Match(rowHtml, @"<input[^>]*type\s*=\s*[""']checkbox[""'][^>]*value\s*=\s*[""'](\d+)[""']", RegexOptions.IgnoreCase);
            if (m.Success && long.TryParse(m.Groups[1].Value, out id)) return id;
            return 0;
        }

        /// <summary>Phân loại chính xác trạng thái EasyInvoice (kết hợp cả cột Trạng thái và KQ CQT).</summary>
        public static (string SourceCode, int? CommonStatus) MapStatus(string statusText, string cqtResult)
        {
            string st = (statusText ?? "").Trim();
            string cqt = (cqtResult ?? "").Trim();

            if (st.Contains("Bị thay thế", StringComparison.OrdinalIgnoreCase))
                return ("easy:btt", 4);
            if (st.Contains("Bị điều chỉnh", StringComparison.OrdinalIgnoreCase))
                return ("easy:bdc", 5);
            if (st.Contains("hủy", StringComparison.OrdinalIgnoreCase) || st.Contains("huỷ", StringComparison.OrdinalIgnoreCase))
                return ("easy:huy", 6);
            if (cqt.Contains("Không hợp lệ", StringComparison.OrdinalIgnoreCase))
                return ("easy:khl", null);
            if (st.Contains("(TT)", StringComparison.OrdinalIgnoreCase))
                return ("easy:tt", 2);
            if (st.Contains("(ĐC)", StringComparison.OrdinalIgnoreCase))
                return ("easy:dc", 3);
            return ("easy:1", 1);
        }

        /// <summary>Chuyển EasyInvoiceItem → SearchResult dùng chung trong E-Tax.</summary>
        public static SearchResult ToSearchResult(EasyInvoiceItem e)
        {
            int? khmshdon = e.Pattern.Length > 0 && char.IsDigit(e.Pattern[0]) ? e.Pattern[0] - '0' : null;
            string khhdon = e.Pattern.Length > 1 && char.IsDigit(e.Pattern[0]) ? e.Pattern[1..] : e.Pattern;
            var (sourceCode, commonStatus) = MapStatus(e.StatusText, e.CqtResult);

            return new SearchResult
            {
                Id = e.InvId > 0 ? $"EASY-{e.InvId}" : $"EASY-{e.Pattern}-{e.InvoiceNumber}",
                Ma_so_thue = e.TenantTaxCode,
                Ky_hieu_ma_so = khmshdon,
                Ky_hieu_hoa_don = khhdon,
                So_hoa_don = e.InvoiceNumber,
                Ngay_lap = e.IssueDate,
                Thong_tin_hoa_don = e.CompanyName ?? "",
                Ten_nguoi_mua = e.BuyerName,
                Tong_tien_thanh_toan = e.TotalAmount,
                Don_vi_tien_te = "VND",
                Loai_hoa_don = "Bán ra",
                Mau_hoa_don = e.Pattern,
                Ma_dieu_chinh_nguon = sourceCode,
                Trang_thai_hoa_don = commonStatus,
                Ket_qua_kiem_tra_hoa_don = e.CqtResult,
            };
        }

        /// <summary>Bổ sung MST người mua, tiền chưa thuế, tiền thuế GTGT từ file XML chuẩn NĐ 123/TT 78 (nếu tải được).</summary>
        public static void EnrichFromXml(SearchResult inv, byte[] xmlBytes)
        {
            try
            {
                using var ms = new MemoryStream(xmlBytes);
                var doc = XDocument.Load(ms);
                string? Val(string parentName, string name) =>
                    doc.Descendants().FirstOrDefault(x => x.Name.LocalName == parentName)?
                       .Elements().FirstOrDefault(x => x.Name.LocalName == name)?.Value?.Trim();

                string? nmmst = Val("NMua", "MST");
                if (!string.IsNullOrEmpty(nmmst)) inv.Ma_so_thue_nguoi_mua = nmmst;

                string? nbten = Val("NBan", "Ten");
                if (!string.IsNullOrEmpty(nbten) && string.IsNullOrWhiteSpace(inv.Thong_tin_hoa_don))
                    inv.Thong_tin_hoa_don = nbten;

                if (decimal.TryParse(Val("TToan", "TgTCThue"), NumberStyles.Any, CultureInfo.InvariantCulture, out var preTax))
                    inv.Tong_tien_chua_thue = preTax;
                if (decimal.TryParse(Val("TToan", "TgTThue"), NumberStyles.Any, CultureInfo.InvariantCulture, out var vat))
                    inv.Tong_tien_thue = vat;
                if (decimal.TryParse(Val("TToan", "TgTTTBSo"), NumberStyles.Any, CultureInfo.InvariantCulture, out var total))
                    inv.Tong_tien_thanh_toan = total;
            }
            catch (Exception) { }
        }

        private static string StripHtml(string raw) =>
            WebUtility.HtmlDecode(Regex.Replace(raw, "<.*?>", " ", RegexOptions.Singleline)).Trim();

        private static decimal? ParseVnd(string raw)
        {
            string cleaned = raw.Replace(".", "").Replace(",", "").Replace(" ", "").Replace("đ", "").Trim();
            return decimal.TryParse(cleaned, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var val) ? val : null;
        }

        public void Dispose() => _http.Dispose();
    }
}
