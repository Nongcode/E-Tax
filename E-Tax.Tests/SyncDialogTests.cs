using System.Windows.Forms;

namespace E_Tax.Tests
{
    /// <summary>Hộp "Đồng bộ" (tùy chọn lấy từ cổng) và tùy chọn đồng bộ lưu trong preferences.</summary>
    public class SyncDialogTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "etax-sync-prefs-" + Guid.NewGuid().ToString("N"));
        private string PrefsPath => Path.Combine(_dir, "preferences.json");

        public void Dispose()
        {
            try { Directory.Delete(_dir, true); } catch { }
        }

        private static T OnDialog<T>(SyncOptions initial, Func<SyncDialog, T> probe)
        {
            T result = default!;
            Exception? failure = null;
            var t = new Thread(() =>
            {
                try
                {
                    using var dlg = new SyncDialog("01/10/2026 → 31/10/2026 · Tất cả", initial);
                    result = probe(dlg);
                }
                catch (Exception ex) { failure = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (failure != null) throw new Xunit.Sdk.XunitException(failure.ToString());
            return result;
        }

        private static CheckBox Box(Form f, string name) => (CheckBox)f.Controls.Find(name, true).Single();

        [Fact]
        public void InitialOptions_AreReflected()
        {
            var (d, f, m) = OnDialog(new SyncOptions(true, false, false),
                dlg => (Box(dlg, "chkSyncDetails").Checked, Box(dlg, "chkSyncFiles").Checked, Box(dlg, "chkSyncOnlyMissing").Checked));
            Assert.True(d);
            Assert.False(f);
            Assert.False(m);
        }

        [Fact]
        public void HeaderText_ContainsRange()
        {
            Assert.Equal("Đồng bộ từ hoadondientu — 01/10/2026 → 31/10/2026 · Tất cả",
                OnDialog(new SyncOptions(false, false, true), dlg => dlg.Controls.Find("lblSyncHeader", true).Single().Text));
        }

        [Fact]
        public void ListBox_IsCheckedAndDisabled()
        {
            var (c, e) = OnDialog(new SyncOptions(false, false, true), dlg => (Box(dlg, "chkSyncList").Checked, Box(dlg, "chkSyncList").Enabled));
            Assert.True(c);
            Assert.False(e);
        }

        [Fact]
        public void OnlyMissing_DisabledWhenBothOff_ReenabledWhenOneOn()
        {
            var r = OnDialog(new SyncOptions(false, false, true), dlg =>
            {
                bool a = Box(dlg, "chkSyncOnlyMissing").Enabled;
                Box(dlg, "chkSyncDetails").Checked = true;
                bool b = Box(dlg, "chkSyncOnlyMissing").Enabled;
                Box(dlg, "chkSyncDetails").Checked = false;
                Box(dlg, "chkSyncFiles").Checked = true;
                bool c = Box(dlg, "chkSyncOnlyMissing").Enabled;
                Box(dlg, "chkSyncFiles").Checked = false;
                bool d = Box(dlg, "chkSyncOnlyMissing").Enabled;
                return (a, b, c, d);
            });
            Assert.Equal((false, true, true, false), r);
        }

        [Fact]
        public void Result_MatchesToggles()
        {
            var r = OnDialog(new SyncOptions(false, false, true), dlg =>
            {
                Box(dlg, "chkSyncDetails").Checked = true;
                Box(dlg, "chkSyncFiles").Checked = true;
                Box(dlg, "chkSyncOnlyMissing").Checked = false;
                return dlg.Result;
            });
            Assert.Equal(new SyncOptions(true, true, false), r);
        }

        [Fact]
        public void Buttons_AreWiredAsAcceptAndCancel()
        {
            var r = OnDialog(new SyncOptions(false, false, true), dlg =>
            {
                var start = (Button)dlg.Controls.Find("btnSyncStart", true).Single();
                var cancel = (Button)dlg.Controls.Find("btnSyncCancel", true).Single();
                return (start.Text, cancel.Text, dlg.AcceptButton == start, dlg.CancelButton == cancel,
                    start.DialogResult, cancel.DialogResult);
            });
            Assert.Equal(("Bắt đầu", "Hủy", true, true, DialogResult.OK, DialogResult.Cancel), r);
        }

        [Fact]
        public void Prefs_Defaults_WhenFileMissingOrOld()
        {
            var p = new UserPreferences(PrefsPath);
            p.Load();
            Assert.True(p.SyncDetails); // mặc định lấy chi tiết: bảng kê/tờ khai cần chi tiết dòng hàng
            Assert.False(p.SyncFiles);
            Assert.True(p.SyncOnlyMissing);
            Assert.Equal("", p.LastTaxCode);

            Directory.CreateDirectory(_dir);
            File.WriteAllText(PrefsPath, "{\"LastUsername\":\"0100109106\"}");
            var old = new UserPreferences(PrefsPath);
            old.Load();
            Assert.Equal("0100109106", old.LastUsername);
            Assert.True(old.SyncDetails);
            Assert.False(old.SyncFiles);
            Assert.True(old.SyncOnlyMissing);
            Assert.Equal("", old.LastTaxCode);
        }

        [Fact]
        public void Prefs_RoundTrip()
        {
            new UserPreferences(PrefsPath) { SyncDetails = true, SyncFiles = true, SyncOnlyMissing = false, LastTaxCode = "0312345678" }.Save();
            var p = new UserPreferences(PrefsPath);
            p.Load();
            Assert.True(p.SyncDetails);
            Assert.True(p.SyncFiles);
            Assert.False(p.SyncOnlyMissing);
            Assert.Equal("0312345678", p.LastTaxCode);
        }
    }
}
