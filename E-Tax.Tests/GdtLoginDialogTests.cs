using System.Drawing;
using System.Windows.Forms;

namespace E_Tax.Tests
{
    /// <summary>Popup "Đăng nhập hoadondientu": delegate giả, không gọi mạng.</summary>
    public class GdtLoginDialogTests
    {
        private sealed class Fake
        {
            public int CaptchaLoads;
            public bool LoginResult;
            public Exception? Throw;
            public (string User, string Pass, string Captcha)? Last;
            public int LoginCalls;

            public Task<Image?> Load(CancellationToken ct)
            {
                CaptchaLoads++;
                return Task.FromResult<Image?>(new Bitmap(10, 10));
            }

            public Task<bool> Login(string u, string p, string c, CancellationToken ct)
            {
                LoginCalls++;
                Last = (u, p, c);
                if (Throw != null) throw Throw;
                return Task.FromResult(LoginResult);
            }
        }

        private static T Run<T>(Fake fake, string lastUser, bool keep, Func<GdtLoginDialog, Task<T>> probe)
        {
            T result = default!;
            Exception? failure = null;
            var t = new Thread(() =>
            {
                try
                {
                    using var dlg = new GdtLoginDialog(fake.Load, fake.Login, lastUser, keep);
                    result = probe(dlg).GetAwaiter().GetResult();
                }
                catch (Exception ex) { failure = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (failure != null) throw new Xunit.Sdk.XunitException(failure.ToString());
            return result;
        }

        private static TControl C<TControl>(Form f, string name) where TControl : Control => (TControl)f.Controls.Find(name, true).Single();

        private static void Fill(GdtLoginDialog d, string user = " 0100109106 ", string pass = "pw", string cap = " ab12 ")
        {
            C<TextBox>(d, "txtGdtUser").Text = user;
            C<TextBox>(d, "txtGdtPass").Text = pass;
            C<TextBox>(d, "txtGdtCaptcha").Text = cap;
        }

        [Fact]
        public void InitialState_UsesLastUsernameAndKeepLogin_PasswordMasked()
        {
            var r = Run(new Fake(), "0312345678", true, d => Task.FromResult((
                C<TextBox>(d, "txtGdtUser").Text, C<CheckBox>(d, "chkGdtKeepLogin").Checked,
                C<TextBox>(d, "txtGdtPass").UseSystemPasswordChar, d.Text, d.AcceptButton == C<Button>(d, "btnGdtLogin"),
                d.CancelButton == C<Button>(d, "btnGdtCancel"))));
            Assert.Equal(("0312345678", true, true, "Đăng nhập hoadondientu", true, true), r);
        }

        [Fact]
        public void LoginButton_DisabledUntilAllThreeFilled()
        {
            var r = Run(new Fake(), "", false, d =>
            {
                var btn = C<Button>(d, "btnGdtLogin");
                bool none = btn.Enabled;
                C<TextBox>(d, "txtGdtUser").Text = "1";
                C<TextBox>(d, "txtGdtPass").Text = "p";
                bool two = btn.Enabled;
                C<TextBox>(d, "txtGdtCaptcha").Text = "c";
                bool all = btn.Enabled;
                C<TextBox>(d, "txtGdtPass").Text = "";
                bool noPass = btn.Enabled;
                return Task.FromResult((none, two, all, noPass));
            });
            Assert.Equal((false, false, true, false), r);
        }

        [Fact]
        public void FailedLogin_ReloadsCaptcha_ClearsCaptchaBox_ShowsError()
        {
            var fake = new Fake { LoginResult = false };
            var r = Run(fake, "", false, async d =>
            {
                await d.LoadCaptchaAsync();
                Fill(d);
                await d.SubmitAsync();
                return (C<TextBox>(d, "txtGdtCaptcha").Text, C<Label>(d, "lblGdtStatus").Text, d.DialogResult, C<Button>(d, "btnGdtLogin").Enabled);
            });
            Assert.Equal(2, fake.CaptchaLoads);
            Assert.Equal("", r.Item1);
            Assert.Equal("❌ Đăng nhập thất bại, kiểm tra lại thông tin.", r.Item2);
            Assert.NotEqual(DialogResult.OK, r.Item3);
            Assert.False(r.Item4); // captcha trống
        }

        [Fact]
        public void Exception_ShowsMessage_AndReloadsCaptcha()
        {
            var fake = new Fake { Throw = new InvalidOperationException("mất mạng") };
            var status = Run(fake, "", false, async d =>
            {
                await d.LoadCaptchaAsync();
                Fill(d);
                await d.SubmitAsync();
                return C<Label>(d, "lblGdtStatus").Text;
            });
            Assert.Equal(2, fake.CaptchaLoads);
            Assert.Contains("mất mạng", status);
        }

        [Fact]
        public void Success_SetsOk_Username_KeepLogin_AndClearsPassword()
        {
            var fake = new Fake { LoginResult = true };
            var r = Run(fake, "", false, async d =>
            {
                Fill(d);
                C<CheckBox>(d, "chkGdtKeepLogin").Checked = true;
                await d.SubmitAsync();
                return (d.DialogResult, d.Username, d.KeepLogin, C<TextBox>(d, "txtGdtPass").Text);
            });
            Assert.Equal((DialogResult.OK, "0100109106", true, ""), r);
        }

        [Fact]
        public void DelegateReceivesTrimmedUsernameAndCaptcha()
        {
            var fake = new Fake { LoginResult = true };
            Run(fake, "", false, async d => { Fill(d); await d.SubmitAsync(); return 0; });
            Assert.Equal(("0100109106", "pw", "ab12"), fake.Last);
        }

        [Fact]
        public void Submit_IgnoredWhileFieldsEmpty()
        {
            var fake = new Fake();
            Run(fake, "", false, async d => { await d.SubmitAsync(); return 0; });
            Assert.Equal(0, fake.LoginCalls);
        }
    }
}
