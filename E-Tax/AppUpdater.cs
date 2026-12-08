using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace E_Tax
{
    /// <summary>Bản phát hành trên GitHub: phiên bản, link bộ cài và SHA-256 để kiểm tra file tải về.</summary>
    internal sealed record AppRelease(Version Version, string SetupUrl, string Sha256, string? Notes);

    /// <summary>
    /// Cập nhật app khi người dùng bấm "Kiểm tra cập nhật": đọc bản mới nhất ở GitHub Releases của repo công khai
    /// E-Tax-releases (chỉ chứa bộ cài, không có mã nguồn; repo mã nguồn để riêng tư),
    /// tải E-Tax-Setup.exe, đối chiếu SHA-256 rồi chạy bộ cài im lặng (bộ cài tự mở lại app).
    /// Chỉ gọi mạng khi người dùng bấm; không gửi thông tin gì về người dùng.
    /// </summary>
    internal static class AppUpdater
    {
        public const string LatestReleaseApi = "https://api.github.com/repos/hoanglanse04/E-Tax-releases/releases/latest";
        public const string SetupAssetName = "E-Tax-Setup.exe";

        public static Version CurrentVersion =>
            typeof(AppUpdater).Assembly.GetName().Version is { } v ? new Version(v.Major, v.Minor, Math.Max(v.Build, 0)) : new Version(0, 0, 0);

        private static readonly Regex ShaInText = new(@"sha-?256[:\s=]+([0-9a-fA-F]{64})", RegexOptions.IgnoreCase);

        /// <summary>Đọc JSON của GitHub releases/latest; null nếu thiếu phiên bản, bộ cài, SHA-256 hoặc link không phải GitHub https.</summary>
        public static AppRelease? ParseRelease(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (root.ValueKind != JsonValueKind.Object) return null;
                if (root.TryGetProperty("draft", out var d) && d.ValueKind == JsonValueKind.True) return null;
                if (root.TryGetProperty("prerelease", out var pr) && pr.ValueKind == JsonValueKind.True) return null;

                string? tag = Str(root, "tag_name");
                if (tag == null || !Version.TryParse(tag.TrimStart('v', 'V'), out var version)) return null;
                string? body = Str(root, "body");

                if (!root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array) return null;
                foreach (var a in assets.EnumerateArray())
                {
                    if (!string.Equals(Str(a, "name"), SetupAssetName, StringComparison.OrdinalIgnoreCase)) continue;
                    string? url = Str(a, "browser_download_url");
                    if (url == null || !Uri.TryCreate(url, UriKind.Absolute, out var uri)
                        || uri.Scheme != Uri.UriSchemeHttps || !uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase))
                        return null;
                    // GitHub ghi sẵn "digest": "sha256:..." cho file đính kèm; không có thì đọc dòng "SHA-256: ..." trong ghi chú
                    string? sha = Str(a, "digest") is string dg && dg.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? dg[7..] : null;
                    sha ??= body != null && ShaInText.Match(body) is { Success: true } m ? m.Groups[1].Value : null;
                    if (sha == null || sha.Length != 64 || !sha.All(Uri.IsHexDigit)) return null;
                    return new AppRelease(version, url, sha.ToLowerInvariant(), body);
                }
                return null;
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException or ArgumentException)
            {
                return null;
            }
        }

        public static async Task<AppRelease?> GetLatestAsync(HttpClient http, CancellationToken ct)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, LatestReleaseApi);
            req.Headers.UserAgent.ParseAdd("E-Tax-Updater");
            req.Headers.Accept.ParseAdd("application/vnd.github+json");
            using var res = await http.SendAsync(req, ct).ConfigureAwait(false);
            if ((int)res.StatusCode == 404) return null; // chưa có bản phát hành nào
            res.EnsureSuccessStatusCode();
            return ParseRelease(await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
        }

        /// <summary>Tải bộ cài về thư mục tạm, báo tiến độ (0–100) và kiểm tra SHA-256. Sai mã thì xóa file và ném lỗi.</summary>
        public static async Task<string> DownloadAsync(HttpClient http, AppRelease rel, Action<int>? progress, CancellationToken ct)
        {
            string dir = Path.Combine(Path.GetTempPath(), "E-Tax", "update");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, $"E-Tax-Setup-{rel.Version}.exe");

            using (var req = new HttpRequestMessage(HttpMethod.Get, rel.SetupUrl))
            {
                req.Headers.UserAgent.ParseAdd("E-Tax-Updater");
                using var res = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
                res.EnsureSuccessStatusCode();
                long? total = res.Content.Headers.ContentLength;
                await using var src = await res.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                await using var dst = File.Create(path);
                var buf = new byte[81920];
                long done = 0; int last = -1; int n;
                while ((n = await src.ReadAsync(buf, ct).ConfigureAwait(false)) > 0)
                {
                    await dst.WriteAsync(buf.AsMemory(0, n), ct).ConfigureAwait(false);
                    done += n;
                    if (total > 0 && (int)(done * 100 / total.Value) is int pct && pct != last) { last = pct; progress?.Invoke(pct); }
                }
            }

            string actual;
            await using (var fs = File.OpenRead(path))
                actual = Convert.ToHexString(await SHA256.HashDataAsync(fs, ct).ConfigureAwait(false)).ToLowerInvariant();
            if (actual != rel.Sha256)
            {
                File.Delete(path);
                throw new IOException("File cập nhật tải về không khớp mã kiểm tra (SHA-256). Hãy thử lại.");
            }
            return path;
        }

        /// <summary>Chạy bộ cài im lặng; bộ cài đóng app cũ, chép bản mới rồi mở lại app (tham số /RELAUNCH=1).</summary>
        public static void RunInstaller(string setupPath) =>
            Process.Start(new ProcessStartInfo(setupPath, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /RELAUNCH=1")
            {
                UseShellExecute = false
            });

        private static string? Str(JsonElement e, string name) =>
            e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    }
}
