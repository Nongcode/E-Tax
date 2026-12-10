using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace E_Tax;

/// <summary>
/// Phiên bản v2: giao diện WebView2 (dark theme, modern UI).
/// Chạy song song với Form1 (WinForms), không thay thế bản cũ.
/// </summary>
public sealed class FormV2 : Form
{
    private WebView2 _webView = null!;
    private HttpClient? _http;
    private CookieContainer _cookies = new();
    private string _jwtToken = "";
    private readonly string _wwwroot;
    private VinInvoiceClient? _vin;
    private EasyInvoiceClient? _easy;
    private Dictionary<string, SearchResult> _shown = new();
    private CoreWebView2Environment? _env;
    private string _mode = "gdt";
    private readonly ProfileStore _profiles = new(ProfileStore.DefaultPath);
    private string? _profileId;
    /// <summary>MST của token cổng thuế đang giữ (có thể khác MST hồ sơ cho tới khi đồng bộ xong).</summary>
    private string _gdtUser = "";

    public FormV2()
    {
        Text = "E-Tax";
        // Icon cửa sổ/thanh tác vụ lấy từ icon nhúng trong exe (app.ico)
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception ex) when (ex is ArgumentException or IOException) { }
        Size = new Size(1400, 820);
        MinimumSize = new Size(900, 600);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(0x0d, 0x11, 0x17);

        _wwwroot = FindWwwroot();
        InitWebView();
    }

    private static string FindWwwroot()
    {
        var exe = Path.GetDirectoryName(Application.ExecutablePath) ?? "";
        var p1 = Path.Combine(exe, "wwwroot");
        if (Directory.Exists(p1)) return p1;
        var dev = Path.GetFullPath(Path.Combine(exe, "..", "..", "..", "wwwroot"));
        return Directory.Exists(dev) ? dev : p1;
    }

    private async void InitWebView()
    {
        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = Color.FromArgb(0x0d, 0x11, 0x17),
        };
        Controls.Add(_webView);

        var opts = new CoreWebView2EnvironmentOptions { AdditionalBrowserArguments = "--lang=vi --accept-lang=vi" };
        var env = await CoreWebView2Environment.CreateAsync(null, null, opts);
        _env = env;
        await _webView.EnsureCoreWebView2Async(env);

        _webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
            "etax.local", _wwwroot, CoreWebView2HostResourceAccessKind.Allow);

#if !DEBUG
        _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
        _webView.CoreWebView2.Settings.AreDevToolsEnabled = false;
#endif
        _webView.CoreWebView2.Settings.IsStatusBarEnabled = false;
        _webView.CoreWebView2.WebMessageReceived += OnWebMessage;
        long ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        _webView.CoreWebView2.NavigationCompleted += (_, args) =>
        {
            if (args.IsSuccess) _ = CheckUpdateOnStartupAsync();
        };
        _webView.CoreWebView2.Navigate($"https://etax.local/index.html?_={ts}");
    }

    // ── Nhận message từ JS ──────────────────────────────────────────────────
    private void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        string raw = e.TryGetWebMessageAsString();
        JsonNode? msg;
        try { msg = JsonNode.Parse(raw); } catch { return; }

        string action = msg?["action"]?.GetValue<string>() ?? "";
        var payload   = msg?["payload"];

        _ = action switch
        {
            "loadLocal"       => HandleLoadLocalAsync(payload),
            "queryLocal"      => HandleQueryLocalAsync(payload),
            "loadCaptcha"     => HandleLoadCaptchaAsync(),
            "login"           => HandleLoginAsync(payload),
            "search"          => HandleSearchAsync(payload),
            "vinLogin"        => HandleVinLoginAsync(payload),
            "vinSearch"       => HandleVinSearchAsync(payload),
            "easyCaptcha"     => HandleEasyCaptchaAsync(payload),
            "easyLogin"       => HandleEasyLoginAsync(payload),
            "easySearch"      => HandleEasySearchAsync(payload),
            "clearLocal"      => HandleClearLocalAsync(payload),
            "viewInvoice"     => HandleViewInvoiceAsync(payload),
            "downloadInvoice" => HandleDownloadInvoiceAsync(payload),
            "printInvoice"    => HandlePrintInvoiceAsync(payload),
            "exportExcel"      => HandleExportExcelAsync(payload),
            "exportAccounting" => HandleExportAccountingAsync(payload),
            "exportAll"        => HandleExportAllAsync(payload),
            "getStatus"       => HandleGetStatusAsync(payload),
            "listProfiles"    => HandleListProfilesAsync(),
            "createProfile"   => HandleCreateProfileAsync(payload),
            "renameProfile"   => HandleRenameProfileAsync(payload),
            "deleteProfile"   => HandleDeleteProfileAsync(payload),
            "openProfile"     => HandleOpenProfileAsync(payload),
            "logout"          => HandleLogoutAsync(),
            "appInfo"         => SendJs("appInfo", new { version = AppUpdater.CurrentVersion.ToString(3) }),
            "checkUpdate"     => HandleCheckUpdateAsync(),
            "installUpdate"   => HandleInstallUpdateAsync(),
            _                 => Task.CompletedTask
        };
    }

    // ── Serializer cho JS: dùng tên property C# (không phải tên GDT) ────────
    private static readonly JsonSerializerOptions JsOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new SearchResultJsConverter() }
    };

    private sealed class SearchResultJsConverter : JsonConverter<SearchResult>
    {
        public override SearchResult? Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o) =>
            JsonSerializer.Deserialize<SearchResult>(ref r, InvoiceJson.Options);

        public override void Write(Utf8JsonWriter w, SearchResult r, JsonSerializerOptions _)
        {
            w.WriteStartObject();
            WriteStr(w, "id",                          r.Id);
            WriteStr(w, "Ma_so_thue",                  r.Ma_so_thue);
            WriteNullableInt(w,  "Ky_hieu_ma_so",      r.Ky_hieu_ma_so);
            WriteStr(w, "Ky_hieu_hoa_don",             r.Ky_hieu_hoa_don);
            WriteNullableInt(w,  "So_hoa_don",         r.So_hoa_don);
            WriteStr(w, "Ngay_lap",                    r.Ngay_lap);
            WriteStr(w, "Ngay_ky",                     r.Ngay_ky);
            WriteStr(w, "Thong_tin_hoa_don",           r.Thong_tin_hoa_don);
            WriteNullableDec(w,  "Tong_tien_chua_thue",  r.Tong_tien_chua_thue);
            WriteNullableDec(w,  "Tong_tien_thue",       r.Tong_tien_thue);
            WriteNullableDec(w,  "Tong_tien_chiet_khau", r.Tong_tien_chiet_khau);
            WriteNullableDec(w,  "Tong_tien_thanh_toan", r.Tong_tien_thanh_toan);
            WriteStr(w, "Don_vi_tien_te",              r.Don_vi_tien_te);
            WriteNullableInt(w,  "Trang_thai_hoa_don", r.Trang_thai_hoa_don);
            WriteStr(w, "Ket_qua_kiem_tra_hoa_don",    r.Ket_qua_kiem_tra_hoa_don);
            WriteStr(w, "Ma_so_thue_nguoi_mua",        r.Ma_so_thue_nguoi_mua);
            WriteStr(w, "Ten_nguoi_mua",               r.Ten_nguoi_mua);
            WriteStr(w, "Loai_hoa_don",                r.Loai_hoa_don);
            WriteStr(w, "Hoa_don_lien_quan",           r.Hoa_don_lien_quan);
            WriteStr(w, "Mau_hoa_don",                 r.Mau_hoa_don);
            WriteStr(w, "Ma_dieu_chinh_nguon",         r.Ma_dieu_chinh_nguon);
            w.WriteEndObject();
        }

        private static void WriteStr(Utf8JsonWriter w, string name, string? v)
        { if (v != null) w.WriteString(name, v); else w.WriteNull(name); }

        private static void WriteNullableInt(Utf8JsonWriter w, string name, int? v)
        { if (v.HasValue) w.WriteNumber(name, v.Value); else w.WriteNull(name); }

        private static void WriteNullableDec(Utf8JsonWriter w, string name, decimal? v)
        { if (v.HasValue) w.WriteNumber(name, v.Value); else w.WriteNull(name); }
    }

    // ── Gửi về JS ───────────────────────────────────────────────────────────
    private Task SendJs(string action, object payload)
    {
        if (!IsHandleCreated || _webView.CoreWebView2 == null) return Task.CompletedTask;
        string json = JsonSerializer.Serialize(new { action, payload }, JsOptions);
        // PostWebMessageAsString không giới hạn kích thước như ExecuteScriptAsync
        _webView.CoreWebView2.PostWebMessageAsString(json);
        return Task.CompletedTask;
    }

    private void Remember(IEnumerable<SearchResult> invoices) =>
        _shown = invoices.Where(i => !string.IsNullOrEmpty(i.Id))
                         .GroupBy(i => i.Id).ToDictionary(g => g.Key, g => g.First());

    // ── HTTP helper ─────────────────────────────────────────────────────────
    private void EnsureHttp()
    {
        if (_http != null) return;
        var handler = new HttpClientHandler { CookieContainer = _cookies, UseCookies = true };
        // Cổng thuế có lúc trả rất chậm (mạng khách, VPN): chờ tối đa 5 phút mỗi lần gọi
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(5) };
    }

    private HttpRequestMessage MakeReq(HttpMethod method, string url) =>
        GdtApi.CreateRequest(method, url, "application/json", _jwtToken, withPortalHeaders: true);

    // ── Load local store ────────────────────────────────────────────────────
    private async Task HandleLoadLocalAsync(JsonNode? p = null)
    {
        await Task.Yield();
        try
        {
            string mode = p?["mode"]?.GetValue<string>() ?? "gdt";
            _mode = mode;
            if (CurrentProfile is { } profile && profile.Source != mode)
                _profiles.SetSource(profile.Id, mode);
            var store   = StoreOf(mode);
            string storeKey = StoreKey(mode);

            var invoices = new List<SearchResult>();
            if (!string.IsNullOrEmpty(storeKey))
            {
                var query = new StoreQuery(
                    From: DateTime.Today.AddMonths(-3),
                    To:   DateTime.Today,
                    Supplier: null, InvoiceTypeLabel: null, Status: null, InvoiceNumber: null);
                invoices = store.Query(storeKey, query);
            }

            Remember(invoices);
            await SendJs("searchResult", new { invoices, total = invoices.Count });
            await SendJs("statusUpdate", new
            {
                user    = string.IsNullOrEmpty(storeKey) ? "Chưa đồng bộ" : storeKey,
                license = "Dùng thử",
                daysLeft = 25
            });
        }
        catch
        {
            await SendJs("searchResult", new { invoices = Array.Empty<object>(), total = 0 });
        }
    }

    // ── Query local store theo from/to ──────────────────────────────────────
    private async Task HandleQueryLocalAsync(JsonNode? p)
    {
        await Task.Yield();
        try
        {
            string fromStr = p?["from"]?.GetValue<string>()  ?? "";
            string toStr   = p?["to"]?.GetValue<string>()    ?? "";
            string loai    = p?["loai"]?.GetValue<string>()  ?? "all";
            string mode    = p?["mode"]?.GetValue<string>()  ?? "gdt";

            DateTime from = TryParseDate(fromStr, DateTime.Today.AddMonths(-1));
            DateTime to   = TryParseDate(toStr,   DateTime.Today);

            var store = StoreOf(mode);
            string storeKey = StoreKey(mode);

            var invoices = new List<SearchResult>();
            if (!string.IsNullOrEmpty(storeKey))
            {
                var query = new StoreQuery(From: from, To: to,
                    Supplier: null, InvoiceTypeLabel: loai == "all" ? null : loai,
                    Status: null, InvoiceNumber: null);
                invoices = store.Query(storeKey, query);
            }

            Remember(invoices);
            await SendJs("searchResult", new { invoices, total = invoices.Count });
        }
        catch
        {
            await SendJs("searchResult", new { invoices = Array.Empty<object>(), total = 0 });
        }
    }

    // ── Captcha ─────────────────────────────────────────────────────────────
    private string? _captchaSvg;

    private async Task HandleLoadCaptchaAsync()
    {
        try
        {
            EnsureHttp();
            using var req = MakeReq(HttpMethod.Get, GdtApi.BaseUrl + "captcha");
            using var res = await _http!.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            var doc  = JsonDocument.Parse(body).RootElement;

            string key = GetStr(doc, "key", "ckey");
            string svg = GetStr(doc, "content", "cvalue", "image");

            _captchaSvg = svg;
            // Đọc mã ngay trên máy (không gửi ảnh đi đâu); null nếu có ký tự lạ → người dùng tự gõ
            string? guess = GdtCaptchaSolver.Solve(svg);
            await SendJs("captchaLoaded", new { key, svg, guess });
        }
        catch (Exception ex)
        {
            Log($"Tải captcha lỗi: {ex.GetType().Name}: {ex.Message}");
            await SendJs("captchaLoaded", new
            {
                key = "",
                // Màu hổ phách, không dùng đỏ; không chèn nội dung lỗi vào SVG
                svg = "<svg xmlns='http://www.w3.org/2000/svg' width='120' height='34'><rect width='120' height='34' rx='5' fill='#fffbeb'/><text x='60' y='21' text-anchor='middle' font-size='11' fill='#b45309'>Lỗi tải mã · bấm lại</text></svg>"
            });
        }
    }

    // ── Login ────────────────────────────────────────────────────────────────
    private async Task HandleLoginAsync(JsonNode? p)
    {
        string username   = p?["username"]?.GetValue<string>()   ?? "";
        string password   = p?["password"]?.GetValue<string>()   ?? "";
        string captcha    = p?["captcha"]?.GetValue<string>()    ?? "";
        string captchaKey = p?["captchaKey"]?.GetValue<string>() ?? "";
        try
        {
            EnsureHttp();
            var body = JsonSerializer.Serialize(new { username, password, cvalue = captcha, ckey = captchaKey });
            using var req = MakeReq(HttpMethod.Post, GdtApi.BaseUrl + "security-taxpayer/authenticate");
            req.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
            using var res = await _http!.SendAsync(req);
            var text = await res.Content.ReadAsStringAsync();
            var doc  = JsonDocument.Parse(text).RootElement;

            string? token = null;
            if (doc.TryGetProperty("token", out var tp)) token = tp.GetString();
            if (string.IsNullOrEmpty(token)) token = ExtractJwtCookie(res);

            if (!string.IsNullOrEmpty(token))
            {
                _jwtToken = token;
                _gdtUser = username;
                // Mã đúng → ghi nhớ ký tự chưa biết cho lần sau
                GdtCaptchaSolver.Learn(_captchaSvg, captcha);
                _captchaSvg = null;

                bool remember = p?["remember"]?.GetValue<bool>() ?? false;
                string? warn = null;
                try
                {
                    var session = CurrentSession();
                    if (session == null) { }
                    else if (!remember) session.Clear();
                    else if (!session.Save(username, token))
                        warn = "Không duy trì được đăng nhập: cổng thuế không cho biết hạn phiên.";
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException)
                {
                    warn = "Không lưu được phiên đăng nhập xuống máy.";
                }
                if (warn != null) await Notify(warn, "error");

                Log($"Đăng nhập cổng thuế {username} thành công, duy trì={remember}, hết hạn lúc {ExpiresLabel(token) ?? "không rõ"}.");
                await SendJs("loginResult", new { ok = true, username, expires = ExpiresLabel(token) });
            }
            else
            {
                string err = GetStr(doc, "message") is { Length: > 0 } m ? m : "Sai tài khoản hoặc mật khẩu";
                Log($"Đăng nhập {username} thất bại: HTTP {(int)res.StatusCode} - {err}");
                await SendJs("loginResult", new { ok = false, error = err });
            }
        }
        catch (Exception ex)
        {
            Log($"Đăng nhập lỗi: {ex.GetType().Name}: {ex.Message}");
            await SendJs("loginResult", new { ok = false, error = ex.Message });
        }
    }

    // ── Duy trì đăng nhập: token lưu DPAPI theo từng hồ sơ; mật khẩu không bao giờ xuống đĩa ─

    private sealed class SessionExpiredException : Exception { }

    // ── Báo cáo đồng bộ: tiến trình từng bước và kết quả cuối ──────────────────
    private sealed class SyncCount
    {
        public int Got;
        public int? Total;   // số cổng báo (cộng các lát ngày); null nếu cổng không báo
        public int Failed;
        public bool Done;
        public bool Skipped;
        public object Dto() => new { got = Got, total = Total, failed = Failed, done = Done, skipped = Skipped };
    }

    private sealed class SyncReport
    {
        public string Source = "Tổng cục Thuế";
        public string Range = "";
        public string Phase = "start";   // start · sold · bought · files
        public string? Note;
        public readonly SyncCount Sold = new(), Bought = new(), Files = new();
        public readonly List<string> Warnings = new();
        public readonly List<string> SavedTypes = new();
        public readonly List<SyncDiffResult> Diff = new();
        public object Dto() => new { source = Source, range = Range, phase = Phase, note = Note, sold = Sold.Dto(), bought = Bought.Dto(), files = Files.Dto() };

        public object ChangesDto() => new
        {
            added = Diff.Sum(d => d.Added),
            other = Diff.Sum(d => d.OtherChanged),
            unchanged = Diff.Sum(d => d.Unchanged),
            status = Diff.SelectMany(d => d.StatusChanges)
                .Select(s => new { type = s.Type, invoice = s.Invoice, party = s.Seller, from = s.From, to = s.To }).ToList(),
            saved = SavedTypes,
        };
    }

    private Task SendSyncProgressAsync(SyncReport sync) => SendJs("syncProgress", sync.Dto());

    /// <summary>Luôn gửi đúng một kết quả cuối cho mỗi lần đồng bộ, kể cả khi lỗi.</summary>
    private async Task FinishSyncAsync(SyncReport sync, string? error)
    {
        Log(error == null
            ? $"Đồng bộ xong: bán ra {sync.Sold.Got}, mua vào {sync.Bought.Got}, file gốc {sync.Files.Got}/{sync.Files.Total}, cảnh báo {sync.Warnings.Count}."
            : $"Đồng bộ thất bại ở bước {sync.Phase}: {error}. Đã lưu: {(sync.SavedTypes.Count == 0 ? "không" : string.Join(", ", sync.SavedTypes))}.");
        await SendJs("syncDone", new
        {
            ok = error == null,
            error,
            warnings = sync.Warnings,
            report = sync.Dto(),
            changes = sync.ChangesDto(),
            at = DateTime.Now.ToString("HH:mm dd/MM/yyyy"),
        });
    }

    // Không bao giờ ghi token, mật khẩu hay nội dung hóa đơn vào log
    private static void Log(string message) => Logger.Write("[v2] " + message);

    private static string? ExpiresLabel(string token) =>
        JwtExpiry.ReadUtc(token) is DateTime utc ? utc.ToLocalTime().ToString("HH:mm dd/MM/yyyy") : null;

    private bool TokenUsable() =>
        !string.IsNullOrEmpty(_jwtToken) &&
        (JwtExpiry.ReadUtc(_jwtToken) is not DateTime exp || exp > DateTime.UtcNow.AddMinutes(1));

    // ── Hồ sơ ────────────────────────────────────────────────────────────────
    private Profile? CurrentProfile => _profileId == null ? null : _profiles.Get(_profileId);

    /// <summary>Thư mục kho của nguồn đang xem trong hồ sơ hiện tại; rỗng nếu hồ sơ chưa gắn tài khoản.</summary>
    /// <summary>VinInvoice lưu kho riêng (store\vin), EasyInvoice lưu kho riêng (store\easy) để không lẫn với cổng thuế cùng MST.</summary>
    private static LocalInvoiceStore StoreOf(string mode) => new(mode switch
    {
        ProfileStore.SourceViettel => Path.Combine(LocalInvoiceStore.DefaultRoot, "vin"),
        ProfileStore.SourceEasy    => Path.Combine(LocalInvoiceStore.DefaultRoot, "easy"),
        _                          => LocalInvoiceStore.DefaultRoot,
    });

    private string StoreKey(string mode)
    {
        var p = CurrentProfile;
        if (mode == ProfileStore.SourceViettel)
        {
            string? vin = _vin?.IsLoggedIn == true ? _vin.TenantTaxCode : p?.VinTaxCode;
            return vin ?? "";
        }
        if (mode == ProfileStore.SourceEasy)
        {
            string? easy = _easy?.IsLoggedIn == true ? _easy.TenantTaxCode : p?.EasyTaxCode;
            return easy ?? "";
        }
        return p?.GdtTaxCode ?? "";
    }

    private static SessionStore SessionFor(string profileId) => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "E-Tax", "sessions", profileId + ".dat"));

    private SessionStore? CurrentSession() => _profileId == null ? null : SessionFor(_profileId);

    private static object ProfileDto(Profile p) => new
    {
        id = p.Id,
        name = p.Name,
        source = p.Source,
        gdtTaxCode = p.GdtTaxCode,
        vinTaxCode = p.VinTaxCode,
        easyTaxCode = p.EasyTaxCode,
        easyPortalUrl = p.EasyPortalUrl,
        lastSync = p.LastSyncUtc?.ToLocalTime().ToString("HH:mm dd/MM/yyyy"),
    };

    /// <summary>Tên công ty lấy từ hóa đơn đã lưu: người bán trên HĐ bán ra, hoặc người mua trên HĐ mua vào.</summary>
    private static string? CompanyNameOf(LocalInvoiceStore store, string taxCode)
    {
        try
        {
            var all = store.Query(taxCode, new StoreQuery(null, null, null, null, null, null));
            return all.FirstOrDefault(i => i.Ma_so_thue == taxCode && !string.IsNullOrWhiteSpace(i.Thong_tin_hoa_don))?.Thong_tin_hoa_don
                ?? all.FirstOrDefault(i => i.Ma_so_thue_nguoi_mua == taxCode && !string.IsNullOrWhiteSpace(i.Ten_nguoi_mua))?.Ten_nguoi_mua;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or InvalidDataException)
        {
            return null;
        }
    }

    /// <summary>Lần đầu mở bản có hồ sơ: mỗi MST đã có trong kho thành một hồ sơ.</summary>
    private void SeedProfilesOnce()
    {
        if (_profiles.Exists) return;
        var store = new LocalInvoiceStore(LocalInvoiceStore.DefaultRoot);
        var companies = store.Companies().Select(mst => (mst, CompanyNameOf(store, mst))).ToList();
        var prefs = new UserPreferences(UserPreferences.DefaultPath);
        prefs.Load();
        int n = _profiles.SeedFromCompanies(companies, prefs.LastTaxCode);
        Log($"Tạo {n} hồ sơ từ dữ liệu có sẵn.");
    }

    private async Task BindAccountAsync(string source, string? taxCode)
    {
        if (_profileId == null || string.IsNullOrEmpty(taxCode)) return;
        _profiles.BindAccount(_profileId, source, taxCode);
        if (CurrentProfile is { } p) await SendJs("profileUpdated", new { profile = ProfileDto(p) });
    }

    private async Task SendProfilesAsync()
    {
        await SendJs("profiles", new
        {
            profiles = _profiles.List().Select(ProfileDto).ToList(),
            lastProfileId = _profiles.LastProfileId,
        });
    }

    private async Task HandleListProfilesAsync()
    {
        try { SeedProfilesOnce(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await Notify("Không tạo được hồ sơ từ dữ liệu có sẵn: " + ex.Message, "error");
        }
        await SendProfilesAsync();
    }

    private async Task HandleCreateProfileAsync(JsonNode? p)
    {
        try
        {
            var created = _profiles.Create(p?["name"]?.GetValue<string>() ?? "");
            Log($"Tạo hồ sơ {created.Id}.");
            await HandleOpenProfileAsync(new JsonObject { ["id"] = created.Id });
        }
        catch (ArgumentException ex)
        {
            await Notify(ex.Message, "error");
        }
    }

    private async Task HandleRenameProfileAsync(JsonNode? p)
    {
        try
        {
            _profiles.Rename(p?["id"]?.GetValue<string>() ?? "", p?["name"]?.GetValue<string>() ?? "");
        }
        catch (Exception ex) when (ex is ArgumentException or KeyNotFoundException)
        {
            await Notify(ex.Message, "error");
        }
        await SendProfilesAsync();
    }

    /// <summary>Xóa hồ sơ và phiên đăng nhập của nó; hóa đơn trong kho giữ nguyên.</summary>
    private async Task HandleDeleteProfileAsync(JsonNode? p)
    {
        string id = p?["id"]?.GetValue<string>() ?? "";
        try
        {
            _profiles.Delete(id);
            SessionFor(id).Clear();
            if (_profileId == id) _profileId = null;
            Log($"Xóa hồ sơ {id}.");
        }
        catch (KeyNotFoundException)
        {
        }
        await SendProfilesAsync();
    }

    /// <summary>Mở hồ sơ: bỏ phiên của hồ sơ trước, nạp phiên đã lưu của hồ sơ này (không gọi cổng thuế) và kho theo MST của nó.</summary>
    private async Task HandleOpenProfileAsync(JsonNode? p)
    {
        string id = p?["id"]?.GetValue<string>() ?? "";
        var profile = _profiles.Get(id);
        if (profile == null)
        {
            await Notify("Không tìm thấy hồ sơ.", "error");
            await SendProfilesAsync();
            return;
        }
        _profiles.SetLast(id);
        _profileId = id;
        _jwtToken = "";
        _gdtUser = "";
        _vin?.Dispose();
        _vin = null;
        _easy?.Dispose();
        _easy = null;
        _http?.Dispose();
        _http = null;
        _cookies = new CookieContainer();
        _shown = new();
        _mode = profile.Source;

        string? expires = null;
        var session = SessionFor(id);
        var saved = session.Load();
        if (saved != null && (profile.GdtTaxCode == null || saved.Username == profile.GdtTaxCode))
        {
            _jwtToken = saved.Token;
            _gdtUser = saved.Username;
            expires = saved.ExpiresUtc.ToLocalTime().ToString("HH:mm dd/MM/yyyy");
            Log($"Mở hồ sơ {id}: khôi phục phiên {saved.Username}, hết hạn lúc {expires}.");
        }
        else
        {
            if (saved != null) session.Clear();
            Log($"Mở hồ sơ {id}: chưa có phiên còn hạn.");
        }

        await SendJs("profileOpened", new { profile = ProfileDto(profile), gdtLoggedIn = _jwtToken != "", expires });
        await HandleLoadLocalAsync(new JsonObject { ["mode"] = _mode });
    }
    private async Task ExpireSessionAsync()
    {
        Log("Phiên cổng thuế hết hạn, đã xóa phiên đã lưu.");
        _jwtToken = "";
        CurrentSession()?.Clear();
        await SendJs("sessionExpired", new { });
    }

    /// <summary>Chỉ xóa phiên trên máy, không gọi cổng thuế.</summary>
    private async Task HandleLogoutAsync()
    {
        Log("Đăng xuất cổng thuế (chỉ xóa phiên trên máy).");
        _jwtToken = "";
        _gdtUser = "";
        CurrentSession()?.Clear();
        _http?.Dispose();
        _http = null;
        _cookies = new CookieContainer();
        await SendJs("loggedOut", new { });
    }

    // ── Search ───────────────────────────────────────────────────────────────
    private async Task HandleSearchAsync(JsonNode? p)
    {
        var sync = new SyncReport();
        if (!TokenUsable())
        {
            Log("Đồng bộ: không có phiên hợp lệ (token trống hoặc đã hết hạn).");
            await ExpireSessionAsync();
            await FinishSyncAsync(sync, "Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.");
            return;
        }

        string fromStr = p?["from"]?.GetValue<string>() ?? "";
        string toStr   = p?["to"]?.GetValue<string>()   ?? "";
        string loai    = p?["loai"]?.GetValue<string>()  ?? "all";

        bool includeSold   = loai is "all" or "Bán ra";
        bool includeBought = loai is "all" or "Mua vào";

        DateTime from = TryParseDate(fromStr, DateTime.Today.AddMonths(-1));
        DateTime to   = TryParseDate(toStr,   DateTime.Today.AddDays(1).AddSeconds(-1));
        sync.Range = $"{from:dd/MM/yyyy} – {to:dd/MM/yyyy}";
        sync.Sold.Skipped = !includeSold;
        sync.Bought.Skipped = !includeBought;

        try
        {
            EnsureHttp();
            var all = new List<SearchResult>();
            string mst = _gdtUser;
            var store = new LocalInvoiceStore(LocalInvoiceStore.DefaultRoot);

            Log($"Đồng bộ {mst} (hồ sơ {_profileId}): {from:dd/MM/yyyy}–{to:dd/MM/yyyy}, loại={loai}, phiên hết hạn lúc {ExpiresLabel(_jwtToken) ?? "không rõ"}.");

            // Bản trên máy trước khi lưu, để báo phần thay đổi
            List<SearchResult> before;
            try { before = string.IsNullOrEmpty(mst) ? new() : store.Query(mst, new StoreQuery(null, null, null, null, null, null)); }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { before = new(); }

            // Lấy xong loại nào lưu ngay loại đó: loại sau lỗi thì loại trước vẫn còn trên máy
            async Task SyncTypeAsync(InvoiceType type, string label, SyncCount count, string phase)
            {
                sync.Phase = phase;
                await SendSyncProgressAsync(sync);
                var seenType = new HashSet<string>();
                var fetched = new List<SearchResult>();
                List<SearchResult> Dedup() => fetched.Where(i => seenType.Add(InvoiceSearchResults.KeyOf(i))).ToList();
                try
                {
                    await FetchAllAsync(from, to, type, count, sync, fetched);
                }
                catch (Exception) when (fetched.Count > 0 && !string.IsNullOrEmpty(mst))
                {
                    // Lỗi giữa chừng: vẫn lưu phần đã lấy (Upsert chỉ thêm/cập nhật, không xóa gì), rồi báo lỗi như cũ
                    var part = Dedup();
                    part.ForEach(i => i.Loai_hoa_don = label);
                    try
                    {
                        sync.Diff.Add(SyncDiff.Compare(before, part));
                        store.Upsert(mst, part);
                        sync.SavedTypes.Add($"{label} (một phần: {part.Count} HĐ)");
                        Log($"Lỗi giữa chừng, đã lưu {part.Count} HĐ {label.ToLowerInvariant()} lấy được trước đó.");
                        all.AddRange(part);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
                    {
                        Log($"Lưu phần đã lấy {label} lỗi: {ex.GetType().Name}: {ex.Message}");
                    }
                    throw;
                }
                var got = Dedup();
                got.ForEach(i => i.Loai_hoa_don = label);
                count.Done = true;

                // Lấy được danh sách → hồ sơ gắn với tài khoản vừa đồng bộ
                await BindAccountAsync(ProfileStore.SourceGdt, mst);

                sync.Diff.Add(SyncDiff.Compare(before, got));
                if (got.Count > 0 && !string.IsNullOrEmpty(mst))
                {
                    try
                    {
                        store.Upsert(mst, got);
                        sync.SavedTypes.Add(label);
                        Log($"Đã lưu {got.Count} HĐ {label.ToLowerInvariant()}.");
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
                    {
                        Log($"Lưu kho {label} lỗi: {ex.GetType().Name}: {ex.Message}");
                        sync.Warnings.Add($"Không lưu được hóa đơn {label.ToLowerInvariant()} xuống máy: " + ex.Message);
                        return;
                    }
                }
                all.AddRange(got);
            }

            if (includeSold) await SyncTypeAsync(InvoiceType.Sold, "Bán ra", sync.Sold, "sold");
            if (includeBought) await SyncTypeAsync(InvoiceType.Bought, "Mua vào", sync.Bought, "bought");

            all = all.OrderByDescending(i => i.Ngay_lap).ToList();
            Log($"Lấy xong {all.Count} HĐ.");

            if (all.Count > 0 && !string.IsNullOrEmpty(mst))
            {
                sync.Phase = "files";
                await SyncOriginalFilesAsync(mst, all, sync);
            }

            Remember(all);
            await SendJs("searchResult", new { invoices = all, total = all.Count, sync = true });
            await FinishSyncAsync(sync, null);
        }
        catch (SessionExpiredException)
        {
            Log("Đồng bộ: cổng trả 401.");
            await ExpireSessionAsync();
            await FinishSyncAsync(sync, "Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.");
        }
        catch (Exception ex)
        {
            Log($"Đồng bộ lỗi: {ex.GetType().Name}: {ex.Message}");
            await FinishSyncAsync(sync, ex.Message);
        }
    }

    private const int SearchAttempts = 3;

    /// <summary>
    /// GET tới cổng thuế; quá giờ hoặc rớt mạng thì thử lại tối đa <see cref="SearchAttempts"/> lần cho đúng trang đó
    /// (mạng chậm / cổng chậm không làm hỏng cả lần đồng bộ). Hết lượt thì báo lỗi tiếng Việt kèm kỳ đang lấy.
    /// </summary>
    private async Task<HttpResponseMessage> SendWithRetryAsync(string url, string what, SyncReport sync)
    {
        for (int attempt = 1; ; attempt++)
        {
            using var req = MakeReq(HttpMethod.Get, url);
            try
            {
                var res = await _http!.SendAsync(req);
                // Lỗi máy chủ tạm thời (500/502/503/504): thử lại trang đó như khi quá giờ
                if ((int)res.StatusCode >= 500 && attempt < SearchAttempts)
                {
                    string body = await res.Content.ReadAsStringAsync();
                    Log($"Cổng thuế trả HTTP {(int)res.StatusCode} ở {what} (lần {attempt}/{SearchAttempts}), lý do: {InvoiceSearchResults.ServerMessage(body) ?? "không rõ"}, phản hồi: {InvoiceDetailService.Truncate(body)}");
                    res.Dispose();
                    sync.Note = $"Cổng thuế báo lỗi tạm thời, đang thử lại ({attempt + 1}/{SearchAttempts})...";
                    await SendSyncProgressAsync(sync);
                    sync.Note = null;
                    // Cổng quá tải: chờ lâu dần (10, 20 giây) cho máy chủ dữ liệu hồi lại
                    await Task.Delay(TimeSpan.FromSeconds(10 * attempt));
                    continue;
                }
                return res;
            }
            catch (Exception ex) when (ex is TaskCanceledException { InnerException: TimeoutException } or HttpRequestException)
            {
                bool timeout = ex is TaskCanceledException;
                Log($"Gọi cổng thuế lỗi ở {what} (lần {attempt}/{SearchAttempts}): {(timeout ? $"quá {_http!.Timeout.TotalSeconds:0} giây" : ex.Message)}");
                if (attempt >= SearchAttempts)
                    throw new IOException(timeout
                        ? $"Cổng thuế không phản hồi khi lấy {what} (đã chờ {_http!.Timeout.TotalMinutes:0} phút × {SearchAttempts} lần). Kiểm tra mạng / VPN rồi bấm Đồng bộ lại."
                        : $"Mất kết nối tới cổng thuế khi lấy {what}: {ex.Message}. Kiểm tra mạng rồi bấm Đồng bộ lại.", ex);
                sync.Note = timeout
                    ? $"Cổng thuế phản hồi chậm, đang thử lại ({attempt + 1}/{SearchAttempts})..."
                    : $"Mạng chập chờn, đang thử lại ({attempt + 1}/{SearchAttempts})...";
                await SendSyncProgressAsync(sync);
                sync.Note = null;
                await Task.Delay(TimeSpan.FromSeconds(3 * attempt));
            }
        }
    }

    /// <summary>
    /// Các nguồn tra cứu của cổng cho một loại HĐ, giống các lựa chọn trên trang tra cứu hoadondientu:
    /// bán ra gồm HĐ điện tử và HĐ khởi tạo từ máy tính tiền (sco-query); mua vào gồm "Đã cấp mã hóa đơn" (ttxly 5),
    /// "Cục Thuế đã nhận không mã" (6) và "Cục Thuế đã nhận HĐ có mã khởi tạo từ máy tính tiền" (sco-query, 8).
    /// Nguồn đầu là chính: lỗi thì dừng đồng bộ; nguồn phụ lỗi chỉ cảnh báo để không mất phần đã lấy.
    /// </summary>
    internal static IReadOnlyList<(string Prefix, string? Ttxly, string Label)> SearchSources(InvoiceType type) =>
        type == InvoiceType.Sold
            ? [("query", null, ""), ("sco-query", null, "máy tính tiền")]
            : [("query", "5", "đã cấp mã"), ("query", "6", "không mã"), ("sco-query", "8", "máy tính tiền")];

    /// <param name="results">Danh sách của người gọi: lỗi giữa chừng thì phần đã lấy vẫn nằm trong đây để lưu.</param>
    private async Task<List<SearchResult>> FetchAllAsync(
        DateTime from, DateTime to, InvoiceType type, SyncCount count, SyncReport sync, List<SearchResult> results)
    {
        var seen = new HashSet<string>();
        var sources = SearchSources(type);
        for (int s = 0; s < sources.Count; s++)
        {
            var src = sources[s];
            try
            {
                await FetchSourceAsync(from, to, type, src.Prefix, src.Ttxly, src.Label, count, sync, results, seen);
            }
            catch (IOException ex) when (s > 0)
            {
                // Nguồn phụ (không mã / máy tính tiền) lỗi: giữ phần đã lấy, báo để đồng bộ lại
                Log($"Bỏ qua nguồn phụ {src.Prefix} {src.Label}: {ex.Message}");
                sync.Warnings.Add($"Chưa lấy được hóa đơn {(type == InvoiceType.Sold ? "bán ra" : "mua vào")} {src.Label}: {ex.Message}");
            }
        }
        return results;
    }

    private async Task FetchSourceAsync(DateTime from, DateTime to, InvoiceType type, string prefix, string? ttxly, string label,
        SyncCount count, SyncReport sync, List<SearchResult> results, HashSet<string> seen)
    {
        const int pageSize = 50;
        bool mtt = prefix == "sco-query";
        var endpoint = $"{prefix}/invoices/{(type == InvoiceType.Sold ? "sold" : "purchase")}";
        string typeLabel = (type == InvoiceType.Sold ? "Bán ra" : "Mua vào") + (label.Length > 0 ? $" ({label})" : "");

        // Chia lát 30 ngày (giới hạn API)
        var cur = from;
        while (cur <= to)
        {
            var end = cur.AddDays(29) < to ? cur.AddDays(29) : to;
            string monthLabel = $"{typeLabel} {cur:dd/MM}–{end:dd/MM/yyyy}";

            int page = 0;
            const int maxPages = 500; // chặn vòng lặp vô hạn: 500 × 50 = 25k HĐ/đợt
            string? state = null;     // con trỏ trang tiếp theo; cổng bỏ qua "page"
            int? total = null;        // số HĐ cổng báo cho lát này
            int sliceCount = 0;
            var sliceSeen = new HashSet<string>(); // phát hiện cổng trả lại trang cũ, riêng từng nguồn
            while (page < maxPages)
            {
                string query = GdtApi.BuildSearchQuery(cur, end.AddDays(1).AddSeconds(-1), type, page, pageSize, state, ttxly);
                using var res = await SendWithRetryAsync($"{GdtApi.BaseUrl}{endpoint}?{query}", $"trang {page + 1} {monthLabel}", sync);

                if (res.StatusCode == HttpStatusCode.Unauthorized)
                    throw new SessionExpiredException();
                if ((int)res.StatusCode == 429)
                {
                    sync.Note = "Cổng thuế đang bận, chờ 2 giây rồi thử lại...";
                    await SendSyncProgressAsync(sync);
                    sync.Note = null;
                    await Task.Delay(2000);
                    continue;
                }

                string text = await res.Content.ReadAsStringAsync();
                var (items, isEnd, failed) = InvoiceSearchResults.ParsePage(text);
                if (failed)
                {
                    Log($"Lỗi trang {page + 1} {monthLabel}: HTTP {(int)res.StatusCode}, lý do: {InvoiceSearchResults.ServerMessage(text) ?? InvoiceSearchResults.ParseError(text) ?? "không rõ"}, phản hồi: {InvoiceDetailService.Truncate(text)}");
                    throw new IOException((int)res.StatusCode >= 500
                        ? $"Không lấy được {monthLabel} (HTTP {(int)res.StatusCode}, đã thử {SearchAttempts} lần): {InvoiceSearchResults.ExplainServerError(text)}."
                        : $"Cổng thuế trả lỗi khi lấy {monthLabel} (HTTP {(int)res.StatusCode}).");
                }
                if (total == null && InvoiceSearchResults.ParseTotal(text) is int reported)
                {
                    total = reported;
                    count.Total = (count.Total ?? 0) + reported;
                }
                if (isEnd || items == null) break;

                var fresh = items.Where(i => sliceSeen.Add(InvoiceSearchResults.KeyOf(i))).ToList();
                var added = fresh.Where(i => seen.Add(InvoiceSearchResults.KeyOf(i))).ToList();
                if (mtt) added.ForEach(i => i.May_tinh_tien = true);
                results.AddRange(added);
                sliceCount += fresh.Count;
                count.Got += fresh.Count;
                await SendSyncProgressAsync(sync);

                // Dừng khi: trang thiếu, đã đủ số cổng báo, hoặc trang toàn HĐ đã có (cổng trả lại trang cũ)
                if (items.Count < pageSize || (total is int t && sliceCount >= t) || fresh.Count == 0) break;
                state = InvoiceSearchResults.ParseState(text);
                page++;
            }
            if (total is int expected && sliceCount < expected)
            {
                Log($"{monthLabel} ({cur:dd/MM}–{end:dd/MM}): chỉ lấy được {sliceCount}/{expected} HĐ cổng báo.");
                sync.Warnings.Add($"{monthLabel}: chỉ lấy được {sliceCount}/{expected} hóa đơn cổng báo. Hãy đồng bộ lại kỳ này.");
            }
            Log($"{monthLabel} ({cur:dd/MM}–{end:dd/MM}): {sliceCount}/{total?.ToString() ?? "?"} HĐ, {results.Count} HĐ cộng dồn");
            cur = end.AddDays(1);
        }
    }

    // ── Viettel VinInvoice ───────────────────────────────────────────────────
    private async Task HandleVinLoginAsync(JsonNode? p)
    {
        string username = p?["username"]?.GetValue<string>() ?? "";
        string password = p?["password"]?.GetValue<string>() ?? "";
        try
        {
            _vin?.Dispose();
            _vin = new VinInvoiceClient { Log = m => Log("[SInvoice] " + m) };
            bool ok = await _vin.LoginAsync(username, password);
            if (ok)
            {
                await SendJs("vinLoginResult", new
                {
                    ok = true,
                    companyName = _vin.CompanyName ?? "",
                    taxCode     = _vin.TenantTaxCode ?? ""
                });
            }
            else
            {
                _vin.Dispose(); _vin = null;
                await SendJs("vinLoginResult", new { ok = false, error = "Sai tài khoản hoặc mật khẩu" });
            }
        }
        catch (Exception ex)
        {
            _vin?.Dispose(); _vin = null;
            await SendJs("vinLoginResult", new { ok = false, error = ex.Message });
        }
    }

    private async Task HandleVinSearchAsync(JsonNode? p)
    {
        var sync = new SyncReport { Source = "SInvoice" };
        sync.Bought.Skipped = true;
        if (_vin == null || !_vin.IsLoggedIn)
        {
            await FinishSyncAsync(sync, "Chưa đăng nhập SInvoice.");
            return;
        }
        string fromStr = p?["from"]?.GetValue<string>() ?? "";
        string toStr   = p?["to"]?.GetValue<string>()   ?? "";
        DateTime from = TryParseDate(fromStr, DateTime.Today.AddMonths(-1));
        DateTime to   = TryParseDate(toStr,   DateTime.Today);
        sync.Range = $"{from:dd/MM/yyyy} – {to:dd/MM/yyyy}";
        try
        {
            sync.Phase = "sold";
            await SendSyncProgressAsync(sync);
            var items = await _vin.GetSoldInvoicesAsync(from, to.AddDays(1).AddSeconds(-1));
            var results = items.Select(VinInvoiceClient.ToSearchResult).ToList();
            sync.Sold.Got = results.Count;
            sync.Sold.Done = true;
            await BindAccountAsync(ProfileStore.SourceViettel, _vin.TenantTaxCode);

            // Kho riêng của VinInvoice: store\vin\{MST}
            if (results.Count > 0 && !string.IsNullOrEmpty(_vin.TenantTaxCode))
            {
                try
                {
                    StoreOf(ProfileStore.SourceViettel).Upsert(_vin.TenantTaxCode, results);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
                {
                    Log($"Lưu kho SInvoice lỗi: {ex.GetType().Name}: {ex.Message}");
                    sync.Warnings.Add("Không lưu được hóa đơn xuống máy: " + ex.Message);
                }
            }

            if (results.Count > 0 && LocalInvoiceStore.IsValidTaxCode(_vin.TenantTaxCode) && sync.Warnings.Count == 0)
            {
                sync.Phase = "files";
                await SyncOriginalFilesAsync(_vin.TenantTaxCode!, results, sync, ProfileStore.SourceViettel);
            }
            else sync.Files.Skipped = true;

            Remember(results);
            await SendJs("searchResult", new { invoices = results, total = results.Count, sync = true });
            await FinishSyncAsync(sync, null);
        }
        catch (VinInvoiceException ex) when (ex.SessionExpired)
        {
            Log("Đồng bộ SInvoice dừng: phiên hết hạn, đăng nhập lại không được.");
            _vin?.Dispose(); _vin = null;
            await SendJs("vinLoggedOut", new { reason = ex.Message });
            await FinishSyncAsync(sync, ex.Message);
        }
        catch (Exception ex)
        {
            Log($"Đồng bộ SInvoice lỗi: {ex.GetType().Name}: {ex.Message}");
            await FinishSyncAsync(sync, ex.Message);
        }
    }

    // ── EasyInvoice (SoftDreams) ───────────────────────────────────────────
    private async Task HandleEasyCaptchaAsync(JsonNode? p)
    {
        string url = p?["url"]?.GetValue<string>() ?? "";
        EasyInvoiceClient? client = null;
        try
        {
            _easy?.Dispose();
            _easy = client = new EasyInvoiceClient(url) { Log = m => Log("[EasyInvoice] " + m) };
            string img = await client.LoadCaptchaAsync();
            if (!ReferenceEquals(_easy, client)) return; // đã có lần tải mới hơn
            // Đọc mã ngay trên máy như captcha cổng thuế; người dùng vẫn sửa được nếu sai
            string? guess = EasyCaptchaSolver.SolveDataUrl(img);
            await SendJs("easyCaptchaLoaded", new { ok = true, img, url = client.BaseUrl, guess });
        }
        catch (Exception ex)
        {
            // Lần tải bị thay bằng lần mới (vd sửa địa chỉ cổng khi ảnh cũ đang tải) → bỏ qua, không báo lỗi đè lên ảnh mới
            if (client != null && !ReferenceEquals(_easy, client)) return;
            Log($"[EasyInvoice] Tải mã xác thực lỗi: {ex.GetType().Name}: {ex.Message}");
            _easy?.Dispose(); _easy = null;
            string why = ex is TaskCanceledException or OperationCanceledException
                ? "cổng EasyInvoice không phản hồi, bấm làm mới để thử lại"
                : ex.Message;
            await SendJs("easyCaptchaLoaded", new { ok = false, error = "Không tải được mã xác thực: " + why });
        }
    }

    private async Task HandleEasyLoginAsync(JsonNode? p)
    {
        string url      = p?["url"]?.GetValue<string>()      ?? "";
        string username = p?["username"]?.GetValue<string>() ?? "";
        string password = p?["password"]?.GetValue<string>() ?? "";
        string captcha  = p?["captcha"]?.GetValue<string>()  ?? "";
        try
        {
            if (_easy == null || !string.Equals(_easy.BaseUrl, EasyInvoiceClient.NormalizeBaseUrl(url), StringComparison.OrdinalIgnoreCase))
            {
                _easy?.Dispose();
                _easy = new EasyInvoiceClient(url) { Log = m => Log("[EasyInvoice] " + m) };
            }
            bool ok = await _easy.LoginAsync(username, password, captcha);
            if (ok)
            {
                if (_profileId != null)
                {
                    _profiles.SetEasyPortalUrl(_profileId, _easy.BaseUrl);
                    if (CurrentProfile is { } prof) await SendJs("profileUpdated", new { profile = ProfileDto(prof) });
                }
                await SendJs("easyLoginResult", new
                {
                    ok = true,
                    companyName = _easy.CompanyName ?? "",
                    taxCode     = _easy.TenantTaxCode ?? "",
                    url         = _easy.BaseUrl,
                });
            }
            else
            {
                await SendJs("easyLoginResult", new { ok = false, error = "Sai tài khoản, mật khẩu hoặc mã xác thực" });
            }
        }
        catch (Exception ex)
        {
            await SendJs("easyLoginResult", new { ok = false, error = ex.Message });
        }
    }

    private async Task HandleEasySearchAsync(JsonNode? p)
    {
        var sync = new SyncReport { Source = "EasyInvoice" };
        sync.Bought.Skipped = true;
        if (_easy == null || !_easy.IsLoggedIn)
        {
            await FinishSyncAsync(sync, "Chưa đăng nhập EasyInvoice.");
            return;
        }
        string fromStr = p?["from"]?.GetValue<string>() ?? "";
        string toStr   = p?["to"]?.GetValue<string>()   ?? "";
        DateTime from = TryParseDate(fromStr, DateTime.Today.AddMonths(-1));
        DateTime to   = TryParseDate(toStr,   DateTime.Today);
        sync.Range = $"{from:dd/MM/yyyy} – {to:dd/MM/yyyy}";
        try
        {
            sync.Phase = "sold";
            await SendSyncProgressAsync(sync);
            var items = await _easy.GetSoldInvoicesAsync(from, to);
            var results = items.Select(EasyInvoiceClient.ToSearchResult).ToList();
            sync.Sold.Got = results.Count;
            sync.Sold.Done = true;
            await BindAccountAsync(ProfileStore.SourceEasy, _easy.TenantTaxCode);

            if (results.Count > 0 && LocalInvoiceStore.IsValidTaxCode(_easy.TenantTaxCode))
            {
                var store = StoreOf(ProfileStore.SourceEasy);
                store.Upsert(_easy.TenantTaxCode!, results);

                sync.Phase = "files";
                await SyncOriginalFilesAsync(_easy.TenantTaxCode!, results, sync, ProfileStore.SourceEasy);
                // Lưu lại sau khi bổ sung MST người mua / thuế GTGT từ XML gốc
                store.Upsert(_easy.TenantTaxCode!, results);
            }
            else sync.Files.Skipped = true;

            Remember(results);
            await SendJs("searchResult", new { invoices = results, total = results.Count, sync = true });
            await FinishSyncAsync(sync, null);
        }
        catch (Exception ex)
        {
            Log($"Đồng bộ EasyInvoice lỗi: {ex.GetType().Name}: {ex.Message}");
            await FinishSyncAsync(sync, ex.Message);
        }
    }

    private async Task<string?> DownloadEasyOriginalAsync(LocalInvoiceStore store, string own, SearchResult inv)
    {
        if (_easy == null || !_easy.IsLoggedIn) return SessionExpired;
        if (string.IsNullOrEmpty(inv.Id) || !inv.Id.StartsWith("EASY-") || !long.TryParse(inv.Id[5..], out long invId))
            return "không có mã hóa đơn EasyInvoice";
        string pattern = inv.Mau_hoa_don ?? $"{inv.Ky_hieu_ma_so}{inv.Ky_hieu_hoa_don}";

        string tmpDir = Path.Combine(Path.GetTempPath(), "etax-easy-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmpDir);
        try
        {
            int saved = 0;
            byte[]? xml = await _easy.DownloadXmlAsync(invId, pattern);
            if (xml != null)
            {
                EasyInvoiceClient.EnrichFromXml(inv, xml);
                string xmlPath = Path.Combine(tmpDir, $"{InvoiceName(inv)}.xml");
                await File.WriteAllBytesAsync(xmlPath, xml);
                store.AttachFile(own, inv, xmlPath);
                saved++;
            }

            byte[]? pdf = await _easy.DownloadPdfAsync(invId, pattern);
            if (pdf != null)
            {
                string pdfPath = Path.Combine(tmpDir, $"{InvoiceName(inv)}.pdf");
                await File.WriteAllBytesAsync(pdfPath, pdf);
                store.AttachFile(own, inv, pdfPath);
                saved++;
            }

            return saved > 0 ? null : "không tải được XML/PDF từ EasyInvoice";
        }
        finally
        {
            try { Directory.Delete(tmpDir, true); } catch { }
        }
    }
    private async Task HandleClearLocalAsync(JsonNode? p)
    {
        string mode = p?["mode"]?.GetValue<string>() ?? "gdt";
        string storeKey = StoreKey(mode);

        // Chỉ xóa thư mục tên là MST hợp lệ, không bao giờ xóa ngoài kho
        if (!LocalInvoiceStore.IsValidTaxCode(storeKey))
        {
            await SendJs("notify", new { msg = "Không có dữ liệu để xóa.", type = "info" });
            return;
        }

        try
        {
            var store = StoreOf(mode);
            var dir = Path.Combine(store.Root, storeKey);
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
            await SendJs("notify", new { msg = "Đã xóa dữ liệu cục bộ.", type = "success" });
            await HandleLoadLocalAsync(p);
        }
        catch (Exception ex)
        {
            await SendJs("notify", new { msg = "Lỗi: " + ex.Message, type = "error" });
        }
    }

    // ── File gốc / xem / in / xuất ───────────────────────────────────────────
    private bool _fileBusy;

    private Task Notify(string msg, string type = "info") => SendJs("notify", new { msg, type });

    // ── Cập nhật app (tự kiểm tra lúc mở app + khi người dùng bấm) ────────
    private AppRelease? _release;
    private bool _updating;
    private static readonly HttpClient UpdateHttp = new() { Timeout = TimeSpan.FromMinutes(10) };

    private async Task CheckUpdateOnStartupAsync()
    {
        try
        {
            var rel = await AppUpdater.GetLatestAsync(UpdateHttp, CancellationToken.None);
            if (rel == null || rel.Version <= AppUpdater.CurrentVersion || IsDisposed) return;
            _release = rel;
            string current = AppUpdater.CurrentVersion.ToString(3);
            string latest = rel.Version.ToString(3);
            Log($"Phát hiện bản mới {latest} (đang dùng {current}).");
            await SendJs("updateAvailable", new { current, latest, notes = rel.Notes ?? "" });
        }
        catch (Exception)
        {
            // Kiểm tra nền lúc mở app: bỏ qua lỗi mạng để không làm phiền người dùng
        }
    }

    private async Task HandleCheckUpdateAsync()
    {
        string current = AppUpdater.CurrentVersion.ToString(3);
        try
        {
            _release = await AppUpdater.GetLatestAsync(UpdateHttp, CancellationToken.None);
            bool available = _release != null && _release.Version > AppUpdater.CurrentVersion;
            Log($"Kiểm tra cập nhật: đang dùng {current}, bản mới nhất {_release?.Version.ToString(3) ?? "không có"}.");
            await SendJs("updateInfo", new { current, latest = _release?.Version.ToString(3), notes = _release?.Notes, available });
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
        {
            Log($"Kiểm tra cập nhật lỗi: {ex.GetType().Name}: {ex.Message}");
            await SendJs("updateInfo", new { current, error = "Không kiểm tra được bản mới. Kiểm tra kết nối mạng rồi thử lại." });
        }
    }

    private async Task HandleInstallUpdateAsync()
    {
        if (_updating || _release == null || _release.Version <= AppUpdater.CurrentVersion) return;
        _updating = true;
        try
        {
            string setup = await AppUpdater.DownloadAsync(UpdateHttp, _release,
                pct => BeginInvoke(() => SendJs("updateProgress", new { pct })), CancellationToken.None);
            Log($"Đã tải bản {_release.Version.ToString(3)}, chạy bộ cài và đóng app.");
            await SendJs("updateProgress", new { pct = 100, installing = true });
            AppUpdater.RunInstaller(setup);
            await Task.Delay(800);
            Close();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException
                                   or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            Log($"Cập nhật lỗi: {ex.GetType().Name}: {ex.Message}");
            await SendJs("updateProgress", new { error = ex is IOException io && io.Message.Contains("SHA-256") ? io.Message : "Tải bản cập nhật không thành công. Kiểm tra mạng rồi thử lại." });
        }
        finally { _updating = false; }
    }

    private static string InvoiceName(SearchResult inv) => $"{inv.Ky_hieu_hoa_don}-{inv.So_hoa_don}";

    private SearchResult? ShownInvoice(JsonNode? p)
    {
        string id = p?["id"]?.GetValue<string>() ?? "";
        return _shown.TryGetValue(id, out var inv) ? inv : null;
    }

    private List<SearchResult> ShownInvoices(JsonNode? p) =>
        (p?["ids"] as JsonArray ?? new JsonArray())
            .Select(n => n?.GetValue<string>() ?? "")
            .Where(id => _shown.ContainsKey(id))
            .Select(id => _shown[id])
            .ToList();

    private static string? FirstFile(IEnumerable<string> files, string ext) =>
        files.FirstOrDefault(f => f.EndsWith(ext, StringComparison.OrdinalIgnoreCase) && new FileInfo(f).Length > 0);

    private static void OpenWithShell(string path) =>
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });

    private static bool HasOriginal(IEnumerable<string> files) =>
        FirstFile(files, ".html") != null || FirstFile(files, ".pdf") != null;

    /// <summary>Tải ZIP gốc của một HĐ từ cổng, giải nén và lưu HTML/PDF/XML vào kho. Trả null nếu thành công, ngược lại là lý do lỗi.</summary>
    private async Task<string?> DownloadOriginalAsync(LocalInvoiceStore store, string own, SearchResult inv)
    {
        if (!inv.HasLookupKeys()) return "thiếu thông tin hóa đơn";
        EnsureHttp();
        string url = GdtApi.BaseUrl + GdtApi.QueryPrefix(inv) + "/invoices/export-xml" +
                     $"?nbmst={Uri.EscapeDataString(inv.Ma_so_thue)}" +
                     $"&khhdon={Uri.EscapeDataString(inv.Ky_hieu_hoa_don)}" +
                     $"&shdon={inv.So_hoa_don!.Value}&khmshdon={inv.Ky_hieu_ma_so!.Value}";

        string work = Path.Combine(Path.GetTempPath(), "E-Tax", "v2", Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(work);
            string zipPath = Path.Combine(work, "hd.zip");
            using (var res = await RateLimitGate.Shared.SendAsync(_http!,
                () => GdtApi.CreateRequest(HttpMethod.Get, url, "application/zip, */*", _jwtToken, withPortalHeaders: true),
                HttpCompletionOption.ResponseHeadersRead, _ => { }, $"Tải HĐ {InvoiceName(inv)}",
                RateLimitGate.DefaultDelays, CancellationToken.None))
            {
                if (res.StatusCode == HttpStatusCode.Unauthorized) return SessionExpired;
                if (!res.IsSuccessStatusCode) return $"cổng trả lỗi {(int)res.StatusCode}";
                await using var fs = File.Create(zipPath);
                await res.Content.CopyToAsync(fs);
            }

            return await AttachZipAsync(store, own, inv, zipPath, work);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or TaskCanceledException)
        {
            return ex.Message;
        }
        finally
        {
            try { Directory.Delete(work, true); } catch { }
        }
    }

    /// <summary>Giải nén ZIP gốc và đưa HTML/PDF/XML vào kho; null nếu đã có bản thể hiện.</summary>
    private static async Task<string?> AttachZipAsync(LocalInvoiceStore store, string own, SearchResult inv, string zipPath, string work)
    {
        string extractDir = Path.Combine(work, "x");
        await Task.Run(() => ZipFile.ExtractToDirectory(zipPath, extractDir, true));
        foreach (string ext in new[] { "*.html", "*.pdf", "*.xml" })
        {
            string? found = Directory.GetFiles(extractDir, ext, SearchOption.AllDirectories).FirstOrDefault();
            if (found != null) store.AttachFile(own, inv, found);
        }
        return HasOriginal(store.FilesFor(own, inv)) ? null : "file gốc không có bản thể hiện";
    }

    /// <summary>Tải ZIP gốc của HĐ VinInvoice (XML + PDF). Chỉ gọi API tải hóa đơn.</summary>
    private async Task<string?> DownloadVinOriginalAsync(LocalInvoiceStore store, string own, SearchResult inv)
    {
        if (_vin == null || !_vin.IsLoggedIn) return SessionExpired;
        if (VinInvoiceClient.ParseInvoiceId(inv.Id) is not long id) return "thiếu mã hóa đơn VinInvoice";
        string work = Path.Combine(Path.GetTempPath(), "E-Tax", "v2", Guid.NewGuid().ToString("N"));
        try
        {
            var (status, zip) = await _vin.DownloadInvoiceZipAsync(id);
            if (status == HttpStatusCode.Unauthorized) return SessionExpired;
            if (zip == null) return $"SInvoice trả lỗi {(int)status}";
            Directory.CreateDirectory(work);
            string zipPath = Path.Combine(work, "hd.zip");
            await File.WriteAllBytesAsync(zipPath, zip);
            return await AttachZipAsync(store, own, inv, zipPath, work);
        }
        catch (VinInvoiceException ex) when (ex.SessionExpired)
        {
            return SessionExpired;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or TaskCanceledException)
        {
            return ex.Message;
        }
        finally
        {
            try { Directory.Delete(work, true); } catch { }
        }
    }

    private const string SessionExpired = "phiên đăng nhập đã hết hạn";

    /// <summary>Tải file gốc cho các HĐ chưa có trong kho (dùng trong lúc đồng bộ). Hết phiên thì dừng.</summary>
    private async Task SyncOriginalFilesAsync(string own, IReadOnlyList<SearchResult> invoices, SyncReport sync,
        string source = ProfileStore.SourceGdt)
    {
        bool vin  = source == ProfileStore.SourceViettel;
        bool easy = source == ProfileStore.SourceEasy;
        var store = StoreOf(source);
        var missing = invoices.Where(i => i.HasLookupKeys() && !HasOriginal(store.FilesFor(own, i))).ToList();
        int failed = 0;
        sync.Files.Total = missing.Count;
        await SendSyncProgressAsync(sync);
        for (int i = 0; i < missing.Count; i++)
        {
            if (i > 0) await SendSyncProgressAsync(sync);
            string? err = vin
                ? await DownloadVinOriginalAsync(store, own, missing[i])
                : easy
                    ? await DownloadEasyOriginalAsync(store, own, missing[i])
                    : await DownloadOriginalAsync(store, own, missing[i]);
            if (err == SessionExpired)
            {
                failed += missing.Count - i;
                if (vin) sync.Warnings.Add("Phiên SInvoice đã hết, vui lòng đăng nhập lại để tải nốt file gốc.");
                else if (easy) sync.Warnings.Add("Phiên EasyInvoice đã hết, vui lòng đăng nhập lại để tải nốt file gốc.");
                else await ExpireSessionAsync();
                break;
            }
            if (err != null)
            {
                failed++;
                Log($"File gốc HĐ {InvoiceName(missing[i])} lỗi: {err}");
            }
            else sync.Files.Got++;
        }
        sync.Files.Failed = failed;
        sync.Files.Done = true;
        Log($"File gốc: cần {missing.Count}, lỗi {failed}.");
        if (failed > 0)
            sync.Warnings.Add($"{failed} hóa đơn chưa tải được file gốc. Bấm Đồng bộ lại để thử tiếp.");
    }

    /// <summary>File gốc của HĐ trên máy; chưa có thì báo người dùng đồng bộ và trả null. Không gọi cổng thuế.</summary>
    private async Task<IReadOnlyList<string>?> LocalOriginalAsync(SearchResult inv)
    {
        string own = StoreKey(_mode);
        if (!LocalInvoiceStore.IsValidTaxCode(own))
        {
            await Notify("Hồ sơ chưa gắn tài khoản. Bấm Đồng bộ để tải hóa đơn về.", "error");
            return null;
        }
        var files = StoreOf(_mode).FilesFor(own, inv);
        if (HasOriginal(files)) return files;
        await Notify($"HĐ {InvoiceName(inv)} chưa có file gốc trên máy. Bấm Đồng bộ để tải về.", "error");
        return null;
    }
    /// <summary>Chạy một thao tác file, chặn bấm chồng và báo lỗi bất ngờ thay vì làm sập app.</summary>
    private async Task RunFileAction(Func<Task> action)
    {
        if (_fileBusy)
        {
            await Notify("Đang xử lý thao tác trước, vui lòng chờ.");
            return;
        }
        _fileBusy = true;
        try { await action(); }
        catch (Exception ex) { await Notify("Lỗi: " + ex.Message, "error"); }
        finally { _fileBusy = false; }
    }

    private Task HandleViewInvoiceAsync(JsonNode? p) => RunFileAction(async () =>
    {
        var inv = ShownInvoice(p);
        if (inv == null) return;
        var files = await LocalOriginalAsync(inv);
        if (files == null) return;
        OpenWithShell(FirstFile(files, ".html") ?? FirstFile(files, ".pdf")!);
    });

    private Task HandleDownloadInvoiceAsync(JsonNode? p) => RunFileAction(async () =>
    {
        var inv = ShownInvoice(p);
        if (inv == null) return;
        var files = await LocalOriginalAsync(inv);
        if (files == null) return;
        Process.Start("explorer.exe", $"/select,\"{files[0]}\"");
    });

    private Task HandlePrintInvoiceAsync(JsonNode? p) => RunFileAction(async () =>
    {
        var inv = ShownInvoice(p);
        if (inv == null) return;
        var files = await LocalOriginalAsync(inv);
        if (files == null) return;

        string? pdf = FirstFile(files, ".pdf");
        if (pdf == null)
        {
            await Notify($"Đang tạo PDF HĐ {InvoiceName(inv)}...");
            string temp = Path.Combine(Path.GetTempPath(), "E-Tax", "v2", inv.FileIdentifier + ".pdf");
            Directory.CreateDirectory(Path.GetDirectoryName(temp)!);
            await HtmlToPdfAsync(FirstFile(files, ".html")!, temp);
            pdf = StoreOf(_mode).AttachFile(StoreKey(_mode), inv, temp);
            try { File.Delete(temp); } catch { }
        }
        OpenWithShell(pdf);
    });

    /// <summary>In HTML ra PDF bằng một WebView2 ẩn dùng chung môi trường với giao diện (không cần tải Chromium riêng).</summary>
    private async Task HtmlToPdfAsync(string htmlPath, string pdfPath)
    {
        var controller = await _env!.CreateCoreWebView2ControllerAsync(Handle);
        try
        {
            controller.IsVisible = false;
            var wv = controller.CoreWebView2;
            var loaded = new TaskCompletionSource<bool>();
            wv.NavigationCompleted += (_, e) => loaded.TrySetResult(e.IsSuccess);
            wv.Navigate(new Uri(htmlPath).AbsoluteUri);
            if (!await loaded.Task) throw new IOException("Không mở được bản thể hiện HTML.");

            var settings = _env.CreatePrintSettings();
            settings.ShouldPrintBackgrounds = true;
            if (!await wv.PrintToPdfAsync(pdfPath, settings)) throw new IOException("Không tạo được file PDF.");
        }
        finally
        {
            controller.Close();
        }
    }

    private Task HandleExportExcelAsync(JsonNode? p) => RunFileAction(async () =>
    {
        var list = ShownInvoices(p);
        if (list.Count == 0)
        {
            await Notify("Không có hóa đơn nào để xuất.", "error");
            return;
        }
        using var dlg = new SaveFileDialog
        {
            Filter = "Excel (*.xlsx)|*.xlsx",
            FileName = $"DanhSachHoaDon_{DateTime.Now:yyyyMMdd_HHmm}.xlsx",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        string path = dlg.FileName;
        await Task.Run(() => ExcelExporter.ExportSearchResults(list, path));
        await Notify($"Đã xuất {list.Count} hóa đơn ra Excel.", "success");
        Process.Start("explorer.exe", $"/select,\"{path}\"");
    });

    private Task HandleExportAccountingAsync(JsonNode? p) => RunFileAction(async () =>
    {
        var list = ShownInvoices(p);
        if (list.Count == 0)
        {
            await Notify("Không có hóa đơn nào để xuất.", "error");
            return;
        }

        string profileName = p?["profile"]?.GetValue<string>() ?? "MISA";
        var items = BuildAccountingDetailItems(list);
        string safeName = string.Concat(profileName.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c)).Replace(' ', '_');
        using var dlg = new SaveFileDialog
        {
            Filter = "Excel (*.xlsx)|*.xlsx",
            FileName = $"KeToan_{safeName}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        string path = dlg.FileName;
        if (AccountingTemplates.TryResolve(profileName, true, out var software))
        {
            var key = profileName.Trim().ToLowerInvariant();
            if (key is "misa" or "fast" or "smartpro")
                await Task.Run(() => AccountingTemplates.ExportAuto(profileName, items, path));
            else
                await Task.Run(() => AccountingTemplates.Export(software, items, path));
            await Notify($"Đã xuất {items.Count} dòng theo mẫu {profileName}.", "success");
        }
        else
        {
            var profiles = AccountingProfiles.LoadAll(AccountingProfiles.DefaultDirectory);
            var profile = profiles.FirstOrDefault(x => string.Equals(x.Name, profileName, StringComparison.OrdinalIgnoreCase))
                          ?? profiles[0];
            await Task.Run(() => AccountingExporter.Export(profile, items, path));
            string msg = profile.Verified
                ? $"Đã xuất {items.Count} dòng theo mẫu {profile.Name}."
                : $"Đã xuất {items.Count} dòng theo mẫu {profile.Name} ({AccountingExporter.UnverifiedWarning}).";
            await Notify(msg, "success");
        }
        Process.Start("explorer.exe", $"/select,\"{path}\"");
    });

    private List<InvoiceDetailItem> BuildAccountingDetailItems(IReadOnlyList<SearchResult> invoices)
    {
        var result = new List<InvoiceDetailItem>();
        string own = StoreKey(_mode);
        var detailStore = LocalInvoiceStore.IsValidTaxCode(own) ? new DetailStore(StoreOf(_mode).Root) : null;
        int stt = 1;

        foreach (var inv in invoices)
        {
            var invItems = new List<InvoiceDetailItem>();
            if (detailStore != null && detailStore.TryGet(own, inv, out var pages) && pages.Count > 0)
            {
                try
                {
                    foreach (string jsonDetail in pages)
                    {
                        using var doc = JsonDocument.Parse(jsonDetail);
                        var root = InvoiceJson.GetDataElement(doc.RootElement);
                        var products = InvoiceJson.FindProductArray(root);
                        if (!products.HasValue) continue;
                        foreach (var product in products.Value.EnumerateArray())
                        {
                            if (product.ValueKind == JsonValueKind.Object)
                                invItems.Add(DetailGridManager.CreateDetailItem(root, product, inv));
                        }
                    }
                    InvoiceLineAmounts.Fill(invItems);
                }
                catch (JsonException)
                {
                    invItems.Clear();
                }
            }

            if (invItems.Count == 0)
            {
                invItems.Add(new InvoiceDetailItem
                {
                    InvoiceKey = InvoiceSearchResults.KeyOf(inv),
                    LoaiHoaDon = inv.Loai_hoa_don,
                    TenNguoiMua = inv.Ten_nguoi_mua ?? "",
                    MSTNguoiMua = inv.Ma_so_thue_nguoi_mua ?? "",
                    TrangThaiHD = inv.Trang_thai_hoa_don,
                    KyHieuHD = inv.Ky_hieu_hoa_don,
                    SoHD = inv.So_hoa_don,
                    NgayHD = InvoiceDate.ToDisplay(inv.Ngay_lap) ?? inv.Ngay_lap,
                    TenNguoiBan = inv.Thong_tin_hoa_don,
                    MSTNguoiBan = inv.Ma_so_thue,
                    TenSanPham = inv.Thong_tin_hoa_don,
                    ThanhTien = inv.Tong_tien_chua_thue,
                    TienChietKhau = inv.Tong_tien_chiet_khau,
                    DoanhSoChuaThue = inv.Tong_tien_chua_thue,
                    TienThueGTGT = inv.Tong_tien_thue,
                    TongTienThanhToan_HD = inv.Tong_tien_thanh_toan,
                });
            }

            foreach (var item in invItems)
            {
                item.STT = stt++;
                result.Add(item);
            }
        }
        return result;
    }

    private Task HandleExportAllAsync(JsonNode? p) => RunFileAction(async () =>
    {
        var list = ShownInvoices(p);
        if (list.Count == 0)
        {
            await Notify("Chọn hóa đơn cần tải file gốc.", "error");
            return;
        }
        string own = StoreKey(_mode);
        if (!LocalInvoiceStore.IsValidTaxCode(own))
        {
            await Notify("Hồ sơ chưa gắn tài khoản. Bấm Đồng bộ để tải hóa đơn về.", "error");
            return;
        }
        var store = StoreOf(_mode);
        var withFiles = list.Select(i => store.FilesFor(own, i)).Where(HasOriginal).ToList();
        int missing = list.Count - withFiles.Count;
        if (withFiles.Count == 0)
        {
            await Notify("Các HĐ đã chọn chưa có file gốc trên máy. Bấm Đồng bộ để tải về.", "error");
            return;
        }

        using var dlg = new FolderBrowserDialog { Description = "Chọn thư mục lưu file gốc hóa đơn", UseDescriptionForTitle = true };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        string target = dlg.SelectedPath;

        await Task.Run(() =>
        {
            foreach (var files in withFiles)
                foreach (string f in files)
                    File.Copy(f, Path.Combine(target, Path.GetFileName(f)), true);
        });
        await Notify(missing == 0
                ? $"Đã lưu file gốc của {withFiles.Count} hóa đơn."
                : $"Đã lưu {withFiles.Count} hóa đơn; {missing} hóa đơn chưa có file gốc (bấm Đồng bộ để tải).",
            missing == 0 ? "success" : "error");
        Process.Start("explorer.exe", $"\"{target}\"");
    });

    private async Task HandleGetStatusAsync(JsonNode? p)
    {
        string username = p?["username"]?.GetValue<string>() ?? "";
        string license = "Dùng thử";
        int daysLeft = 25;
        try
        {
            switch (LicenseManager.CheckLicense())
            {
                case LicenseStatus.Activated:  license = "Đã kích hoạt"; daysLeft = 9999; break;
                case LicenseStatus.ValidTrial: license = "Dùng thử";     break;
                case LicenseStatus.Expired:    license = "Hết hạn";      daysLeft = 0;    break;
            }
        }
        catch { }
        await SendJs("statusUpdate", new { user = username, license, daysLeft });
    }

    // ── Helpers ──────────────────────────────────────────────────────────────
    private static string GetStr(JsonElement doc, params string[] keys)
    {
        foreach (var k in keys)
            if (doc.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String)
                return v.GetString() ?? "";
        return "";
    }

    private static string? ExtractJwtCookie(HttpResponseMessage res)
    {
        if (!res.Headers.TryGetValues("Set-Cookie", out var cookies)) return null;
        foreach (var c in cookies)
            if (c.StartsWith("jwt=", StringComparison.OrdinalIgnoreCase))
                return c[4..].Split(';')[0];
        return null;
    }

    private static DateTime TryParseDate(string s, DateTime fallback)
    {
        if (DateTime.TryParseExact(s, "yyyy-MM-dd", null,
            System.Globalization.DateTimeStyles.None, out var d)) return d;
        return fallback;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _http?.Dispose();
        _vin?.Dispose();
        _webView.Dispose();
        base.OnFormClosed(e);
    }
}
