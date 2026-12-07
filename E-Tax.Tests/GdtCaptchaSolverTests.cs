using E_Tax;

namespace E_Tax.Tests
{
    /// <summary>Đọc captcha SVG của cổng thuế ngay trên máy. Fixture là ảnh thật, tên file là đáp án đã đối chiếu bằng mắt.</summary>
    [Collection("GdtCaptchaSolver")]
    public sealed class GdtCaptchaSolverTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "etax-captcha-" + Guid.NewGuid().ToString("N"));
        private readonly string _oldPath = GdtCaptchaSolver.LearnedPath;

        public GdtCaptchaSolverTests()
        {
            GdtCaptchaSolver.LearnedPath = Path.Combine(_dir, "glyphs.json");
            GdtCaptchaSolver.ResetLearnedCache();
        }

        public void Dispose()
        {
            GdtCaptchaSolver.LearnedPath = _oldPath;
            GdtCaptchaSolver.ResetLearnedCache();
            try { Directory.Delete(_dir, true); } catch { }
        }

        private static string Fixture(string name) =>
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "captcha", name + ".svg"));

        [Theory]
        [InlineData("Q9JCG9")]
        [InlineData("SE3K4D")]
        [InlineData("KNBYE6")]
        public void Solve_RealCaptcha(string answer) =>
            Assert.Equal(answer, GdtCaptchaSolver.Solve(Fixture(answer)));

        [Fact]
        public void Glyphs_IgnoresNoiseLines_SortedLeftToRight()
        {
            var g = GdtCaptchaSolver.Glyphs(Fixture("Q9JCG9"));
            Assert.Equal(6, g.Count);
            Assert.True(g.Select(x => x.X).SequenceEqual(g.Select(x => x.X).OrderBy(x => x)));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("<svg></svg>")]
        [InlineData("<svg><path fill=\"none\" stroke=\"#666\" d=\"M11 18 C108 19,104 34,185 12\"/></svg>")]
        public void Solve_NothingToRead_ReturnsNull(string? svg) =>
            Assert.Null(GdtCaptchaSolver.Solve(svg));

        // Ký tự chưa có trong bảng (vd U, L): không đoán bừa
        private const string Unknown = "<svg><path fill=\"#111\" d=\"M1 1L2 2L3 3Z\"/></svg>";

        [Fact]
        public void Solve_UnknownGlyph_ReturnsNull_ThenLearnsFromCorrectLogin()
        {
            Assert.Null(GdtCaptchaSolver.Solve(Unknown));
            GdtCaptchaSolver.Learn(Unknown, "u");
            Assert.Equal("U", GdtCaptchaSolver.Solve(Unknown));

            // Nhớ qua lần mở app sau
            GdtCaptchaSolver.ResetLearnedCache();
            Assert.Equal("U", GdtCaptchaSolver.Solve(Unknown));
        }

        [Theory]
        [InlineData("UV")]     // số ký tự không khớp số hình
        [InlineData("")]
        [InlineData("!")]
        public void Learn_IgnoresAnswersThatDoNotFit(string answer)
        {
            GdtCaptchaSolver.Learn(Unknown, answer);
            Assert.Null(GdtCaptchaSolver.Solve(Unknown));
            Assert.False(File.Exists(GdtCaptchaSolver.LearnedPath));
        }

        [Fact]
        public void Learn_DoesNotOverrideBuiltInGlyphs()
        {
            GdtCaptchaSolver.Learn(Fixture("Q9JCG9"), "AAAAAA");
            Assert.Equal("Q9JCG9", GdtCaptchaSolver.Solve(Fixture("Q9JCG9")));
        }
    }
}
