using System.Diagnostics;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Web.WebView2.Core;

namespace E_Tax
{
    /// <summary>
    /// Giao diện V2 cần Microsoft Edge WebView2 Runtime. Máy chưa có thì cài bằng bộ cài chính thức của Microsoft
    /// đóng kèm trong gói (MicrosoftEdgeWebview2Setup.exe), tự cài không hỏi như bước cài đặt bình thường.
    /// </summary>
    internal static class WebView2Runtime
    {
        public const string BootstrapperName = "MicrosoftEdgeWebview2Setup.exe";

        public static bool IsInstalled()
        {
            try { return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString()); }
            catch (WebView2RuntimeNotFoundException) { return false; }
            catch (Exception ex) when (ex is FileNotFoundException or DllNotFoundException) { return false; }
        }

        /// <summary>true nếu có thể mở giao diện; false nếu thiếu runtime và người dùng không cài / cài không được.</summary>
        public static bool Ensure()
        {
            if (IsInstalled()) return true;

            string setup = Path.Combine(AppContext.BaseDirectory, BootstrapperName);
            if (!File.Exists(setup) || !IsSignedByMicrosoft(setup))
            {
                MessageBox.Show(
                    "Máy chưa có Microsoft Edge WebView2 Runtime (thành phần hiển thị giao diện của E-Tax).\n\n" +
                    "Hãy cài \"Microsoft Edge WebView2 Runtime\" từ trang của Microsoft rồi mở lại E-Tax.",
                    "E-Tax", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            // Cài luôn như bước cài đặt bình thường, không hỏi
            using (var wait = WaitForm())
            {
                wait.Show();
                Application.DoEvents();
                try
                {
                    using var p = Process.Start(new ProcessStartInfo(setup, "/silent /install") { UseShellExecute = true });
                    while (p != null && !p.WaitForExit(200)) Application.DoEvents();
                }
                catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
                {
                    // Người dùng từ chối quyền, hoặc không chạy được bộ cài
                }
            }

            if (IsInstalled()) return true;
            MessageBox.Show(
                "Chưa cài được WebView2 Runtime. Hãy kiểm tra Internet rồi mở lại E-Tax, " +
                "hoặc tự cài \"Microsoft Edge WebView2 Runtime\" từ trang của Microsoft.",
                "E-Tax", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        /// <summary>Chỉ chạy bộ cài còn nguyên chữ ký số của Microsoft.</summary>
        private static bool IsSignedByMicrosoft(string path)
        {
            try
            {
#pragma warning disable SYSLIB0057 // đọc chứng chỉ ký của file exe
                using var cert = X509Certificate.CreateFromSignedFile(path);
#pragma warning restore SYSLIB0057
                using var cert2 = new X509Certificate2(cert);
                return cert2.Subject.Contains("O=Microsoft Corporation", StringComparison.Ordinal) && cert2.Verify();
            }
            catch (System.Security.Cryptography.CryptographicException) { return false; }
        }

        private static Form WaitForm()
        {
            var f = new Form
            {
                Text = "E-Tax",
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterScreen,
                ControlBox = false,
                Width = 380,
                Height = 130,
                TopMost = true,
            };
            f.Controls.Add(new Label
            {
                Text = "Đang cài đặt thành phần hiển thị (Microsoft WebView2)…\nLần đầu mở E-Tax, khoảng 1–2 phút.",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
            });
            return f;
        }
    }
}
