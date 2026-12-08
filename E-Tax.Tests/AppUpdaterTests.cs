namespace E_Tax.Tests
{
    public class AppUpdaterTests
    {
        private const string Sha = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

        private static string Release(string tag = "v1.0.1", string name = "E-Tax-Setup.exe",
            string url = "https://github.com/hoanglanse04/E-Tax-releases/releases/download/v1.0.1/E-Tax-Setup.exe",
            string? digest = "sha256:" + Sha, string body = "Sửa lỗi đồng bộ", bool prerelease = false) =>
            $$"""
            {"tag_name":"{{tag}}","draft":false,"prerelease":{{(prerelease ? "true" : "false")}},"body":{{System.Text.Json.JsonSerializer.Serialize(body)}},
             "assets":[{"name":"E-Tax-1.0.1-win-x64.zip","browser_download_url":"https://github.com/x.zip"},
                       {"name":"{{name}}","browser_download_url":"{{url}}"{{(digest == null ? "" : $",\"digest\":\"{digest}\"")}}}]}
            """;

        [Fact]
        public void ParseRelease_ReadsVersionSetupAndDigest()
        {
            var r = AppUpdater.ParseRelease(Release());
            Assert.NotNull(r);
            Assert.Equal(new Version(1, 0, 1), r!.Version);
            Assert.EndsWith("/E-Tax-Setup.exe", r.SetupUrl);
            Assert.Equal(Sha, r.Sha256);
        }

        [Fact]
        public void ParseRelease_ShaFromNotesWhenNoDigest()
        {
            var r = AppUpdater.ParseRelease(Release(digest: null, body: "Sửa lỗi\nSHA-256: " + Sha.ToUpperInvariant()));
            Assert.Equal(Sha, r!.Sha256);
        }

        [Theory]
        [InlineData("no-sha")]
        [InlineData("not-github")]
        [InlineData("http")]
        [InlineData("no-setup")]
        [InlineData("bad-tag")]
        [InlineData("prerelease")]
        public void ParseRelease_RejectsUnsafeOrIncomplete(string kind)
        {
            string json = kind switch
            {
                "no-sha" => Release(digest: null),
                "not-github" => Release(url: "https://evil.example.com/E-Tax-Setup.exe"),
                "http" => Release(url: "http://github.com/Nongcode/E-Tax/E-Tax-Setup.exe"),
                "no-setup" => Release(name: "Other.exe"),
                "bad-tag" => Release(tag: "latest"),
                _ => Release(prerelease: true),
            };
            Assert.Null(AppUpdater.ParseRelease(json));
        }

        [Fact]
        public void ParseRelease_GarbageIsNull()
        {
            Assert.Null(AppUpdater.ParseRelease("<html>"));
            Assert.Null(AppUpdater.ParseRelease("[]"));
        }

        [Fact]
        public void CurrentVersion_HasThreeParts()
        {
            Assert.True(AppUpdater.CurrentVersion >= new Version(1, 0, 0));
        }
    }
}
