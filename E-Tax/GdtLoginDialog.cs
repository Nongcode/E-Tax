using System.Drawing;
using System.Windows.Forms;

namespace E_Tax
{
    /// <summary>
    /// Popup "Đăng nhập hoadondientu": chỉ dùng để lấy dữ liệu từ cổng thuế, không phải đăng nhập vào app.
    /// Logic HTTP (tải captcha, đăng nhập) do Form1 truyền vào qua delegate nên hộp thoại này test được không cần mạng.
    /// Mật khẩu chỉ nằm trong ô nhập, không lưu vào field/property và được xóa khi đóng.
    /// </summary>
    public sealed class GdtLoginDialog : Form
    {
        private readonly Func<CancellationToken, Task<Image?>> _loadCaptcha;
        private readonly Func<string, string, string, CancellationToken, Task<bool>> _login;
        private readonly CancellationTokenSource _cts = new();
        private readonly TextBox _user = new() { Name = "txtGdtUser" };
        private readonly TextBox _pass = new() { Name = "txtGdtPass", UseSystemPasswordChar = true };
        private readonly TextBox _captcha = new() { Name = "txtGdtCaptcha" };
        private readonly PictureBox _pic = new() { Name = "picGdtCaptcha", SizeMode = PictureBoxSizeMode.Zoom, BorderStyle = BorderStyle.FixedSingle };
        private readonly Button _refresh = new() { Name = "btnGdtRefreshCaptcha", Text = "↻", AccessibleName = "Tải lại captcha" };
        private readonly CheckBox _keep = new() { Name = "chkGdtKeepLogin", Text = "Duy trì đăng nhập", AutoSize = true };
        private readonly Button _loginButton = new() { Name = "btnGdtLogin", Text = "Đăng nhập", DialogResult = DialogResult.None };
        private readonly Button _cancelButton = new() { Name = "btnGdtCancel", Text = "Hủy", DialogResult = DialogResult.Cancel };
        private readonly Label _status = new() { Name = "lblGdtStatus", AutoSize = false };
        private bool _busy;

        public GdtLoginDialog(Func<CancellationToken, Task<Image?>> loadCaptcha,
            Func<string, string, string, CancellationToken, Task<bool>> login, string lastUsername, bool keepLogin)
        {
            _loadCaptcha = loadCaptcha;
            _login = login;

            Text = "Đăng nhập hoadondientu";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(380, 400);
            Font = UiTheme.BaseFont;
            BackColor = UiTheme.Surface;

            var note = new Label
            {
                Text = "Đăng nhập này chỉ để lấy dữ liệu từ cổng thuế hoadondientu, không phải đăng nhập vào app.",
                Location = new Point(20, 14), Size = new Size(340, 38), ForeColor = UiTheme.MutedText
            };
            Label Caption(string text, int y) => new() { Text = text, Location = new Point(20, y), AutoSize = true, Font = UiTheme.LabelFont };

            _user.SetBounds(20, 76, 340, 26);
            _user.Text = lastUsername ?? "";
            _pass.SetBounds(20, 128, 340, 26);
            _pic.SetBounds(20, 182, 160, 50);
            _refresh.SetBounds(188, 182, 36, 50);
            _captcha.SetBounds(20, 244, 340, 26);
            _keep.Location = new Point(20, 282);
            _keep.Checked = keepLogin;
            _status.SetBounds(20, 310, 340, 36);
            _status.ForeColor = Color.FromArgb(0xB4, 0x23, 0x18);
            _loginButton.SetBounds(180, 354, 100, 32);
            _cancelButton.SetBounds(288, 354, 72, 32);

            Controls.AddRange(new Control[]
            {
                note, Caption("Mã số thuế", 58), _user, Caption("Mật khẩu", 110), _pass, Caption("Mã captcha", 164), _pic, _refresh,
                _captcha, _keep, _status, _loginButton, _cancelButton
            });
            AcceptButton = _loginButton;
            CancelButton = _cancelButton;

            _user.TextChanged += (_, _) => UpdateButton();
            _pass.TextChanged += (_, _) => UpdateButton();
            _captcha.TextChanged += (_, _) => UpdateButton();
            _refresh.Click += async (_, _) => await LoadCaptchaSafeAsync();
            _loginButton.Click += async (_, _) => await SubmitSafeAsync();
            Shown += async (_, _) => await LoadCaptchaSafeAsync();
            FormClosed += (_, _) =>
            {
                _cts.Cancel();
                _pass.Clear();
            };

            UiTheme.ApplyTo(this);
            UpdateButton();
        }

        /// <summary>MST đã đăng nhập thành công (đã cắt khoảng trắng).</summary>
        public string Username { get; private set; } = "";

        /// <summary>Người dùng tick "Duy trì đăng nhập" khi đăng nhập thành công.</summary>
        public bool KeepLogin { get; private set; }

        private bool CanSubmit => !_busy
            && _user.Text.Trim().Length > 0 && _pass.Text.Length > 0 && _captcha.Text.Trim().Length > 0;

        private void UpdateButton() => _loginButton.Enabled = CanSubmit;

        private void SetBusy(bool busy)
        {
            _busy = busy;
            _refresh.Enabled = !busy;
            UpdateButton();
        }

        private async Task LoadCaptchaSafeAsync()
        {
            try { await LoadCaptchaAsync(); }
            catch (Exception ex) when (ex is not OperationCanceledException) { _status.Text = "❌ " + ex.Message; }
            catch (OperationCanceledException) { }
        }

        private async Task SubmitSafeAsync()
        {
            try { await SubmitAsync(); }
            catch (OperationCanceledException) { }
        }

        /// <summary>Tải captcha mới vào ô ảnh, hủy ảnh cũ.</summary>
        internal async Task LoadCaptchaAsync()
        {
            var image = await _loadCaptcha(_cts.Token);
            if (IsDisposed)
            {
                image?.Dispose();
                return;
            }
            var old = _pic.Image;
            _pic.Image = image;
            old?.Dispose();
        }

        /// <summary>Bấm "Đăng nhập": gọi delegate; thành công thì đóng với OK, thất bại thì báo lỗi và đổi captcha.</summary>
        internal async Task SubmitAsync()
        {
            if (!CanSubmit) return;
            string user = _user.Text.Trim();
            string captcha = _captcha.Text.Trim();
            SetBusy(true);
            _status.Text = "";
            bool ok = false;
            string? error = null;
            try
            {
                ok = await _login(user, _pass.Text, captcha, _cts.Token);
            }
            catch (OperationCanceledException)
            {
                SetBusy(false);
                throw;
            }
            catch (Exception ex)
            {
                error = "❌ " + ex.Message;
            }
            if (IsDisposed) return;

            if (ok)
            {
                Username = user;
                KeepLogin = _keep.Checked;
                _pass.Clear();
                SetBusy(false);
                DialogResult = DialogResult.OK;
                return;
            }

            _status.Text = error ?? "❌ Đăng nhập thất bại, kiểm tra lại thông tin.";
            _captcha.Clear();
            try { await LoadCaptchaAsync(); }
            catch (OperationCanceledException) { }
            catch (Exception ex) { _status.Text = "❌ " + ex.Message; }
            if (!IsDisposed) SetBusy(false);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _cts.Cancel();
                _pic.Image?.Dispose();
                _pic.Image = null;
                _cts.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
