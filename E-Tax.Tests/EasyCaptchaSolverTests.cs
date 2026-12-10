using E_Tax;

namespace E_Tax.Tests
{
    /// <summary>Đọc captcha PNG của EasyInvoice trên máy. Fixture là ảnh thật, tên file là đáp án đã đối chiếu bằng mắt.</summary>
    public sealed class EasyCaptchaSolverTests
    {
        private static byte[] Fixture(string name) =>
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "easy-captcha", name + ".png"));

        [Theory]
        [InlineData("8460")] // không chân, ảnh khó nhất trong bộ mẫu
        [InlineData("9948")] // có chân
        [InlineData("5679")]
        [InlineData("0147")]
        [InlineData("4444")]
        [InlineData("8610")]
        public void Solve_RealCaptcha(string answer) =>
            Assert.Equal(answer, EasyCaptchaSolver.Solve(Fixture(answer)));

        [Fact]
        public void SolveDataUrl_SameAsBytes()
        {
            string url = "data:image/png;base64," + Convert.ToBase64String(Fixture("8610"));
            Assert.Equal("8610", EasyCaptchaSolver.SolveDataUrl(url));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("khong-phai-data-url")]
        [InlineData("data:image/png;base64,@@@")]
        [InlineData("data:image/png;base64,AAAA")]
        public void SolveDataUrl_BadInput_ReturnsNull(string? url) =>
            Assert.Null(EasyCaptchaSolver.SolveDataUrl(url));

        [Fact]
        public void Solve_BlankImage_ReturnsNull()
        {
            using var bmp = new System.Drawing.Bitmap(330, 30);
            using (var g = System.Drawing.Graphics.FromImage(bmp)) g.Clear(System.Drawing.Color.Gray);
            using var ms = new MemoryStream();
            bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            Assert.Null(EasyCaptchaSolver.Solve(ms.ToArray()));
        }
    }
}
