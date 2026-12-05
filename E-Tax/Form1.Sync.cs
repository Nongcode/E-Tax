using System.Drawing;
using System.IO.Compression;
using System.Windows.Forms;

namespace E_Tax
{
    /// <summary>
    /// Đồng bộ hóa đơn về máy (docs/features/ket-noi-cong-thue/dong-bo-hoa-don): Tìm kiếm chỉ đọc dữ liệu trong máy,
    /// chỉ nút Đồng bộ (hoặc khi người dùng đồng ý lấy phần còn thiếu) mới gọi cổng thuế. Đăng nhập cổng là popup riêng.
    /// </summary>
    public partial class Form1
    {
        /// <summary>Nút "Đồng bộ" (dựng bằng code, đặt cạnh Tìm kiếm ở cả 4 kiểu giao diện).</summary>
        private readonly Button btnDongBo = new() { Name = "btnDongBo", Text = "Đồng bộ" };
        /// <summary>Nút "VinInvoice" — đồng bộ hóa đơn bán ra từ hệ thống Viettel.</summary>
        private readonly Button btnVinInvoice = new() { Name = "btnVinInvoice", Text = "VinInvoice" };
        private readonly VinInvoiceCredentialStore _vinCred = new(VinInvoiceCredentialStore.DefaultPath);

        /// <summary>Dòng báo dưới bảng: mốc đồng bộ, khoảng ngày chưa đồng bộ đủ, số HĐ thiếu chi tiết.</summary>
        private readonly Label _syncNotice = new()
        {
            Name = "lblSyncNotice", Dock = DockStyle.Bottom, AutoSize = false, Height = 24, AutoEllipsis = true, Visible = false,
            TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 10, 0)
        };

        /// <summary>Chọn doanh nghiệp (MST) đang xem trên thanh trạng thái.</summary>
        private ToolStripDropDownButton? _ddCompany;

        /// <summary>MST của phiên cổng thuế; null khi chưa đăng nhập cổng hoặc tên đăng nhập không phải MST.</summary>
        private string? _portalTaxCode;
        private string _portalUsername = "";
        private bool _mainScreenReady;

        /// <summary>Luồng gọi cổng đang chạy (Đồng bộ): 401 thì hủy ngay để không gửi tiếp request bằng phiên đã chết.</summary>
        private volatile CancellationTokenSource? _portalFlowCts;

        /// <summary>Hết constructor: gắn nút Đồng bộ, dựng ô chọn doanh nghiệp, style dòng báo.</summary>
        private void InitSyncUi()
        {
            btnDongBo.Click += btnDongBo_Click;
            btnVinInvoice.Click += async (_, _) => await RunFlowAsync("VinInvoice", btnVinInvoice_RunAsync);
            _syncNotice.Font = UiTheme.BaseFont;
            _ddCompany = new ToolStripDropDownButton
            {
                Name = "ddCompany", Text = "chưa chọn", ShowDropDownArrow = true,
                Image = RibbonIcons.Get("building", 14, UiTheme.Primary),
                ImageScaling = ToolStripItemImageScaling.None,
                ForeColor = lblStatusUser.ForeColor,
                ToolTipText = "Doanh nghiệp (MST) đang xem — click để chọn hoặc thêm mới"
            };
            _ddCompany.DropDownItems.Add(new ToolStripMenuItem("…") { Enabled = false }); // có mục thì mũi tên mới mở được
            _ddCompany.DropDownOpening += (_, _) => FillCompanyMenu();
            statusBar.Items.Insert(Math.Max(0, statusBar.Items.IndexOf(lblStatusUser)), _ddCompany);
            UpdatePortalUi();
        }

        #region Màn chính, doanh nghiệp đang xem, phiên cổng thuế

        /// <summary>Bản quyền hợp lệ: vào màn chính (không cần đăng nhập cổng), khôi phục phiên cổng đã lưu và chọn doanh nghiệp.</summary>
        private void EnterMainScreen()
        {
            panelLogin.Visible = false;
            panelSearch.Visible = true;
            if (_mainScreenReady) return;
            _mainScreenReady = true;
            if (string.IsNullOrEmpty(jwtToken)) TryRestoreSession();
            ChooseInitialCompany();
        }

        /// <summary>MST dùng lần trước, nếu không có thì MST của phiên cổng, cuối cùng là doanh nghiệp đầu tiên trong kho.</summary>
        private void ChooseInitialCompany()
        {
            string? pick = LocalInvoiceStore.IsValidTaxCode(_prefs.LastTaxCode) ? _prefs.LastTaxCode : null;
            pick ??= _portalTaxCode;
            if (pick == null)
            {
                try { pick = _store.Companies().FirstOrDefault(); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    AppendLog("⚠️ Không đọc được danh sách doanh nghiệp trong kho: " + ex.GetType().Name);
                }
            }
            _currentTaxCode = pick;
            UpdatePortalUi();
        }

        private void FillCompanyMenu()
        {
            if (_ddCompany == null) return;
            var codes = new List<string>();
            try { codes.AddRange(_store.Companies()); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                AppendLog("⚠️ Không đọc được danh sách doanh nghiệp trong kho: " + ex.GetType().Name);
            }
            if (_portalTaxCode != null) codes.Add(_portalTaxCode);
            if (_currentTaxCode != null) codes.Add(_currentTaxCode);

            _ddCompany.DropDownItems.Clear();
            var list = codes.Distinct(StringComparer.Ordinal).OrderBy(c => c, StringComparer.Ordinal).ToList();
            if (list.Count == 0)
            {
                _ddCompany.DropDownItems.Add(new ToolStripMenuItem("Chưa có dữ liệu — bấm Đồng bộ") { Enabled = false });
            }
            else
            {
                foreach (string mst in list)
                {
                    var item = new ToolStripMenuItem(mst == _portalTaxCode ? $"{mst}  (cổng thuế)" : mst)
                    {
                        Checked = mst == _currentTaxCode,
                        Font = mst == _currentTaxCode
                            ? new System.Drawing.Font(statusBar.Font, System.Drawing.FontStyle.Bold)
                            : statusBar.Font
                    };
                    item.Click += (_, _) => ChooseCompany(mst);
                    _ddCompany.DropDownItems.Add(item);
                }
            }

            _ddCompany.DropDownItems.Add(new ToolStripSeparator());
            var addNew = new ToolStripMenuItem("Doanh nghiệp mới…")
            {
                Image = RibbonIcons.Get("plus-circle", 14, UiTheme.Primary),
                ImageScaling = ToolStripItemImageScaling.None,
                ToolTipText = "Xóa màn hình hiện tại, đăng xuất cổng thuế để đồng bộ doanh nghiệp khác"
            };
            addNew.Click += (_, _) => ClearForNewCompany();
            _ddCompany.DropDownItems.Add(addNew);
        }

        private void ChooseCompany(string mst)
        {
            if (mst == _currentTaxCode) return;
            if (_gate.IsBusy)
            {
                MessageBox.Show(this, "Đang có tác vụ chạy, hãy chờ xong rồi đổi doanh nghiệp.", "Doanh nghiệp", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            SwitchCompany(mst);
            ShowStatusMessage($"Đang xem doanh nghiệp {mst}. Bấm Tìm kiếm để xem hóa đơn trong máy.", Color.SeaGreen, 6000);
        }

        /// <summary>Đổi doanh nghiệp đang xem: nhớ cho lần mở sau, xóa dữ liệu đang hiện (của doanh nghiệp cũ).</summary>
        private void SwitchCompany(string mst)
        {
            _currentTaxCode = mst;
            _prefs.LastTaxCode = mst;
            SavePrefs();
            ClearSearchData();
            UpdatePortalUi();
            AppendLog($"ℹ️ Chuyển sang doanh nghiệp {mst}.");
        }

        /// <summary>Xóa màn hình và đăng xuất cổng thuế để sẵn sàng đồng bộ doanh nghiệp hoàn toàn mới.</summary>
        private void ClearForNewCompany()
        {
            if (_gate.IsBusy)
            {
                MessageBox.Show(this, "Đang có tác vụ chạy, hãy chờ xong rồi thêm doanh nghiệp mới.", "Doanh nghiệp mới", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _currentTaxCode = null;
            _prefs.LastTaxCode = null;
            SavePrefs();
            ClearSearchData();
            ClearStoredSession();
            UpdatePortalUi();
            ShowStatusMessage("Màn hình đã xóa. Bấm Đồng bộ để đăng nhập và lấy dữ liệu doanh nghiệp mới.", Color.SeaGreen, 8000);
            AppendLog("ℹ️ Đã xóa màn hình để thêm doanh nghiệp mới.");
        }

        /// <summary>Ghi nhận tài khoản của phiên cổng (đăng nhập mới hoặc khôi phục). Không bao giờ giữ mật khẩu.</summary>
        private void SetPortalSession(string username)
        {
            _portalUsername = (username ?? "").Trim();
            _portalTaxCode = InvoiceGridLogic.CurrentTaxCode(_portalUsername);
            UpdatePortalUi();
        }

        /// <summary>Thanh trạng thái: "DN: MST ▾", "Cổng thuế: MST · Đăng xuất" hoặc "Cổng thuế: chưa đăng nhập"; thanh tiêu đề vẽ lại theo.</summary>
        private void UpdatePortalUi()
        {
            bool hasSession = !string.IsNullOrEmpty(jwtToken);
            lblStatusUser.Text = hasSession
                ? "Cổng thuế: " + (_portalUsername.Length > 0 ? _portalUsername : "đã đăng nhập")
                : "Cổng thuế: chưa đăng nhập";
            lblLogout.Visible = hasSession;
            if (_ddCompany != null) _ddCompany.Text = _currentTaxCode ?? "chưa chọn";
            panelSearch.Controls.Find("appBar", false).FirstOrDefault()?.Invalidate();
        }

        /// <summary>Chữ bên phải thanh tiêu đề: doanh nghiệp đang xem và trạng thái cổng thuế.</summary>
        private string AppBarAccountText()
        {
            string portal = (lblStatusUser.Text ?? "").Replace("👤", "").Trim();
            string company = _currentTaxCode != null ? "DN " + _currentTaxCode : "Chưa chọn doanh nghiệp";
            return portal.Length > 0 ? $"{company}  ·  {portal}" : company;
        }

        /// <summary>
        /// Có phiên cổng thì dùng luôn; chưa có thì mở popup đăng nhập. Đăng nhập bằng MST khác MST đang xem thì chuyển sang MST đó
        /// (dữ liệu lấy về luôn ghi vào MST của phiên cổng). Hủy popup = false, app vẫn dùng bình thường.
        /// </summary>
        private Task<bool> EnsurePortalSessionAsync()
        {
            if (!string.IsNullOrEmpty(jwtToken)) return Task.FromResult(true);
            using var dialog = new GdtLoginDialog(FetchCaptchaImageAsync, LoginAsync, _prefs.LastUsername, chkKeepLogin.Checked);
            if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrEmpty(jwtToken))
            {
                // Đóng popup đúng lúc đăng nhập vừa xong: không giữ phiên người dùng đã hủy
                if (!string.IsNullOrEmpty(jwtToken)) ClearStoredSession();
                return Task.FromResult(false);
            }
            ApplyPortalLogin(dialog.Username, dialog.KeepLogin);
            return Task.FromResult(true);
        }

        /// <summary>Sau khi đăng nhập cổng thành công: nhớ tên đăng nhập, lưu/xóa phiên theo "Duy trì đăng nhập", chuyển doanh nghiệp nếu cần.</summary>
        private void ApplyPortalLogin(string username, bool keepLogin)
        {
            SaveLastUsername(username);
            SetPortalSession(username);
            chkKeepLogin.Checked = keepLogin;
            RememberSession(_portalUsername, keepLogin);
            _sessionRejected = false;
            if (_portalTaxCode == null)
            {
                AppendLog("ℹ️ Tên đăng nhập cổng thuế không phải MST hợp lệ: không lưu được dữ liệu vào máy.");
                ShowStatusMessage("Tên đăng nhập cổng thuế không phải MST: không lưu được dữ liệu vào máy.", Color.OrangeRed, 8000);
            }
            else if (_portalTaxCode != _currentTaxCode)
            {
                SwitchCompany(_portalTaxCode);
                ShowStatusMessage($"Đang xem doanh nghiệp {_portalTaxCode} theo phiên cổng thuế.", Color.SeaGreen, 6000);
            }
        }

        /// <summary>Gọi từ luồng request (UnauthorizedWatchHandler): đánh dấu phiên bị từ chối và dừng luồng đồng bộ đang chạy.</summary>
        private void OnPortalUnauthorized()
        {
            _sessionRejected = true;
            try { _portalFlowCts?.Cancel(); }
            catch (ObjectDisposedException) { }
        }

        /// <summary>Phiên cổng bị 401: xóa token và phiên đã lưu, ở lại màn chính; lần gọi cổng sau sẽ hiện popup đăng nhập.</summary>
        private void HandleSessionRejected(bool showMessage = true)
        {
            AppendLog("❌ Cổng thuế từ chối phiên đăng nhập (401): đã xóa phiên.");
            LogoutPortal();
            if (showMessage)
                MessageBox.Show(this, "Phiên đăng nhập cổng thuế đã hết hạn hoặc bị từ chối nên đã đăng xuất cổng thuế.\n" +
                    "Bấm \"Đồng bộ\" (hoặc thao tác cần cổng thuế) lần nữa, app sẽ hỏi đăng nhập lại.",
                    "Hết phiên cổng thuế", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        #endregion

        #region Dữ liệu trong máy trước, thiếu thì hỏi

        private bool AskFetchFromPortal(string part, int count) =>
            MessageBox.Show(this, SyncPlanner.FetchQuestion(part, count), "Thiếu dữ liệu trong máy",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

        /// <summary>
        /// Chuẩn bị gọi cổng để lấy phần còn thiếu của doanh nghiệp đang xem: cần phiên cổng của đúng MST đó
        /// (dữ liệu lấy về ghi vào MST đang xem). Sai MST thì báo và trả false.
        /// </summary>
        private async Task<bool> EnsurePortalForViewedAsync()
        {
            string? viewed = _currentTaxCode;
            if (viewed == null) return false;
            if (!await EnsurePortalSessionAsync()) return false;
            if (_currentTaxCode != viewed)
            {
                MessageBox.Show(this, $"Đã đăng nhập cổng thuế bằng MST {_currentTaxCode}, khác doanh nghiệp đang xem ({viewed}).\n" +
                    $"Đã chuyển sang doanh nghiệp {_currentTaxCode}; hãy bấm Tìm kiếm hoặc Đồng bộ lại.",
                    "Khác doanh nghiệp", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            if (_portalTaxCode != viewed)
            {
                MessageBox.Show(this, $"Phiên cổng thuế đang đăng nhập bằng \"{_portalUsername}\", không lấy được dữ liệu của doanh nghiệp {viewed}.\n" +
                    "Đăng xuất cổng thuế ở thanh trạng thái rồi thử lại.",
                    "Khác doanh nghiệp", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            _sessionRejected = false;
            return true;
        }

        /// <summary>Chi tiết của một HĐ: trong máy trước; chưa có thì hỏi lấy từ cổng. null khi không có (đã báo người dùng).</summary>
        private async Task<IReadOnlyList<string>?> GetDetailPagesLocalFirstAsync(SearchResult invoice)
        {
            string? viewed = _currentTaxCode;
            var pages = await _detailService.GetDetailPagesAsync(invoice, CancellationToken.None, allowPortal: false, ownerTaxCode: viewed ?? InvoiceDetailService.NoOwner);
            if (pages != null) return pages;

            string name = $"{invoice.Ky_hieu_hoa_don}-{invoice.So_hoa_don}";
            if (!AskFetchFromPortal("chi tiết dòng hàng", 1))
            {
                MessageBox.Show(this, $"Hóa đơn {name} chưa có chi tiết dòng hàng trong máy (chưa đồng bộ chi tiết).",
                    "Chưa có chi tiết", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }
            if (!await EnsurePortalForViewedAsync()) return null;

            pages = await _detailService.GetDetailPagesAsync(invoice, CancellationToken.None, ownerTaxCode: viewed);
            if (_sessionRejected)
            {
                HandleSessionRejected();
                return null;
            }
            if (pages == null)
                MessageBox.Show(this, $"Lỗi khi lấy chi tiết hóa đơn {name}:\n{DetailFetchError.Substring(2)}", "Lỗi API", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return pages;
        }

        /// <summary>File (không rỗng) có đuôi <paramref name="extension"/> của HĐ trong kho; null nếu chưa có hoặc không đọc được kho.</summary>
        private string? LocalFileOf(string? own, SearchResult invoice, string extension)
        {
            if (own == null) return null;
            try
            {
                return _store.FilesFor(own, invoice)
                    .FirstOrDefault(f => f.EndsWith(extension, StringComparison.OrdinalIgnoreCase) && new FileInfo(f).Length > 0);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                AppendLog($"⚠️ Không đọc được file gốc trong kho của HĐ {invoice.Ky_hieu_hoa_don}-{invoice.So_hoa_don}: {ex.GetType().Name}");
                return null;
            }
        }

        /// <summary>Kho đã có bản thể hiện (PDF hoặc HTML) của HĐ.</summary>
        private bool HasLocalOriginal(string? own, SearchResult invoice) =>
            LocalFileOf(own, invoice, ".pdf") != null || LocalFileOf(own, invoice, ".html") != null;

        private enum PdfSource { None, Pdf, Html }

        private sealed record ExtractedFiles(string? Pdf, string? Html, string? Xml);

        /// <summary>Giải nén ZIP gốc của một HĐ vào <paramref name="extractDir"/> và tìm PDF, HTML, XML đầu tiên.</summary>
        private static async Task<ExtractedFiles> ExtractInvoiceZipAsync(string zipPath, string extractDir, CancellationToken ct)
        {
            Directory.CreateDirectory(extractDir);
            await Task.Run(() => ZipFile.ExtractToDirectory(zipPath, extractDir, true));
            ct.ThrowIfCancellationRequested();
            return new ExtractedFiles(FindFirstFile(extractDir, "*.pdf"), FindFirstFile(extractDir, "*.html"), FindFirstFile(extractDir, "*.xml"));
        }

        /// <summary>
        /// Giải nén ZIP gốc, lấy PDF có sẵn (hoặc convert từ HTML) ra <paramref name="outputPdf"/>, XML ra <paramref name="outputXml"/>
        /// và (nếu có <paramref name="outputHtml"/>) chép HTML ra đó để lưu kho, xem được không cần Chromium. Dùng cho "Tải HĐ gốc".
        /// </summary>
        private async Task<PdfSource> ProduceInvoiceFilesAsync(string zipPath, string extractDir, string outputPdf, string outputXml,
            PdfConverter converter, Action? onConverting, CancellationToken ct, string? outputHtml = null)
        {
            var found = await ExtractInvoiceZipAsync(zipPath, extractDir, ct);

            var source = PdfSource.None;
            if (found.Pdf != null)
            {
                File.Copy(found.Pdf, outputPdf, true);
                source = PdfSource.Pdf;
            }
            else if (found.Html != null)
            {
                onConverting?.Invoke();
                await converter.ConvertAsync(found.Html, outputPdf);
                source = PdfSource.Html;
            }

            if (found.Xml != null)
                File.Copy(found.Xml, outputXml, true);
            if (found.Html != null && outputHtml != null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(outputHtml)!);
                File.Copy(found.Html, outputHtml, true);
            }
            return source;
        }

        /// <summary>
        /// Tải file gốc (ZIP) của các HĐ từ cổng, lưu nguyên PDF / HTML / XML có trong ZIP vào kho của <paramref name="own"/>
        /// (không convert: xem HTML không cần Chromium; in/gộp tự convert khi cần). HĐ đã xong vẫn được lưu khi bị hủy giữa chừng.
        /// Trả về số HĐ có bản thể hiện và lý do của từng HĐ lỗi. 401 thì dừng, các HĐ còn lại tính là lỗi.
        /// </summary>
        private async Task<(int Saved, Dictionary<SearchResult, string> Failed)> FetchOriginalFilesAsync(string own, IReadOnlyList<SearchResult> invoices,
            string workDir, Action<int, string>? report, CancellationToken ct)
        {
            var toStore = new List<(SearchResult Invoice, IReadOnlyList<string> Files)>();
            var failed = new Dictionary<SearchResult, string>(ReferenceEqualityComparer.Instance);
            int saved = 0;
            Directory.CreateDirectory(workDir);
            try
            {
                for (int i = 0; i < invoices.Count; i++)
                {
                    var invoice = invoices[i];
                    if (_sessionRejected)
                    {
                        failed[invoice] = "Phiên cổng thuế hết hạn";
                        continue;
                    }
                    ct.ThrowIfCancellationRequested();
                    report?.Invoke(i, $"File gốc {i + 1}/{invoices.Count} HĐ");
                    string id = invoice.FileIdentifier;
                    string dir = Path.Combine(workDir, $"HD_{i}");
                    try
                    {
                        Directory.CreateDirectory(dir);
                        string? zip = await DownloadSingleInvoiceZipAsync(invoice, dir, ct, id);
                        if (zip == null)
                        {
                            failed[invoice] = "Lỗi tải ZIP";
                            continue;
                        }
                        var found = await ExtractInvoiceZipAsync(zip, Path.Combine(dir, "extract"), ct);
                        var files = new List<string>();
                        foreach (var (source, ext) in new[] { (found.Pdf, ".pdf"), (found.Html, ".html"), (found.Xml, ".xml") })
                        {
                            if (source == null) continue;
                            string target = Path.Combine(dir, $"HD_{id}{ext}");
                            File.Copy(source, target, true);
                            files.Add(target);
                        }
                        if (files.Count > 0) toStore.Add((invoice, files));
                        if (found.Pdf == null && found.Html == null)
                        {
                            AppendLog($"⚠️ (File gốc) Không tìm thấy PDF/HTML cho HĐ: {id}");
                            failed[invoice] = "Không tìm thấy PDF/HTML";
                            continue;
                        }
                        saved++;
                    }
                    catch (OperationCanceledException) when (ct.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        AppendLog($"❌ (File gốc) Lỗi giải nén HĐ {id}: {ex.Message}");
                        failed[invoice] = "Lỗi giải nén";
                    }
                    report?.Invoke(i + 1, $"File gốc {i + 1}/{invoices.Count} HĐ");
                }
            }
            finally
            {
                // Gắn vào kho trước khi người gọi xóa thư mục làm việc
                var attachTask = AttachFilesAsync(own, toStore);
                TrackStoreTask(attachTask);
                await attachTask;
            }
            return (saved, failed);
        }

        #endregion

        #region Tìm kiếm trong máy

        private void SetSyncNotice(string? text, bool warn = false)
        {
            _syncNotice.Text = text ?? "";
            _syncNotice.Visible = !string.IsNullOrEmpty(text);
            var (fore, back) = warn ? UiTheme.ChipColors(ChipKind.Warning) : (UiTheme.MutedText, UiTheme.FilterBack);
            _syncNotice.ForeColor = fore;
            _syncNotice.BackColor = back;
            _ribbonTips.SetToolTip(_syncNotice, text ?? "");
        }

        /// <summary>
        /// Hiển thị HĐ trong máy của doanh nghiệp đang xem cho khoảng ngày và chiều đã chọn, kèm chi tiết có sẵn trong máy.
        /// Không gọi cổng thuế. Báo mốc đồng bộ hoặc đoạn chưa đồng bộ, số HĐ chưa có chi tiết. Kho hay sổ mốc hỏng: báo lỗi, không làm sập.
        /// </summary>
        private async Task ShowLocalResultsAsync(DateTime from, DateTime to, SearchScope scope, CancellationToken ct)
        {
            ClearSearchData();
            _lastSearchPeriod = CaptureSelectedPeriod(from, to);
            _lastSearchScope = scope;
            string? own = _currentTaxCode;
            if (own == null)
            {
                SetSyncNotice("Máy chưa có dữ liệu hóa đơn. Bấm Đồng bộ để lấy từ cổng thuế.", warn: true);
                return;
            }

            var labels = SyncPlanner.TypeLabels(scope);
            List<SearchResult> found;
            try
            {
                found = await Task.Run(() => labels.SelectMany(label => _store.Query(own, new StoreQuery(from, to, null, label, null, null))).ToList(), ct);
            }
            catch (Exception ex) when (ex is InvalidDataException || ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                AppendLog("❌ Không đọc được kho hóa đơn: " + ex.Message);
                SetSyncNotice("Không đọc được kho hóa đơn trong máy: " + ex.Message, warn: true);
                MessageBox.Show(this, $"Không đọc được kho hóa đơn trong máy:\n{ex.Message}\n\n" +
                    "Mở \"Kho hóa đơn\" để xử lý file bị hỏng, hoặc bấm Đồng bộ để lấy lại từ cổng thuế.",
                    "Lỗi kho hóa đơn", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            // Như kết quả từ cổng: loại trùng theo (loại, khóa), ngày lập mới nhất trước
            _latestResults = InvoiceSearchResults.Deduplicate(found);

            var coverages = new List<(string Label, SyncCoverage Coverage)>();
            string? ledgerError = null;
            try
            {
                foreach (string label in labels) coverages.Add((label, _syncLedger.Coverage(own, label, from, to)));
            }
            catch (Exception ex) when (ex is InvalidDataException || ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                ledgerError = ex.Message;
                AppendLog("⚠️ Không đọc được mốc đồng bộ: " + ex.Message);
            }
            // Bảng kê/tờ khai dùng các cảnh báo này như cảnh báo "kết quả có thể thiếu" của tìm kiếm trên cổng
            _lastSearchWarnings = ledgerError == null
                ? SyncPlanner.CoverageWarnings(coverages)
                : labels.Select(l => $"{l}: không đọc được mốc đồng bộ, số liệu có thể bị thiếu.").ToList();

            if (_latestResults.Count > 0)
            {
                BindMainGrid(_latestResults);
                dgvGiamThue.DataSource = null;
                dgvGiamThue.DataSource = _latestResults;
                await _detailGridManager.PopulateDetailGridAsync(_latestResults, ct, null, allowPortal: false);
            }

            string notice;
            bool warn;
            if (ledgerError != null)
            {
                notice = $"Không đọc được mốc đồng bộ ({ledgerError}): chưa biết khoảng ngày này đã đồng bộ đủ chưa, bấm Đồng bộ để lấy lại.";
                warn = true;
            }
            else
            {
                var (text, complete) = SyncPlanner.DescribeCoverage(coverages);
                notice = text;
                warn = !complete;
            }
            if (_latestResults.Count == 0 && !warn) notice = "Không có hóa đơn nào trong khoảng ngày này. " + notice;
            _coverageNotice = (notice, warn);
            ComposeSyncNotice();
        }

        /// <summary>Phần mốc đồng bộ của dòng báo (đặt khi Tìm kiếm); phần chi tiết thiếu được tính lại mỗi lần dựng dòng báo.</summary>
        private (string Text, bool Warn) _coverageNotice = ("", false);

        /// <summary>Dòng báo = mốc đồng bộ + số HĐ thiếu chi tiết + vấn đề file chi tiết (mỗi vấn đề báo một lần).</summary>
        private void ComposeSyncNotice()
        {
            var (notice, warn) = _coverageNotice;
            int missingDetails = _latestResults.Count > 0 ? _detailService.CountMissing(_latestResults) : 0;
            if (missingDetails > 0)
            {
                notice += "  ·  " + SyncPlanner.MissingDetailsNotice(missingDetails);
                warn = true;
            }
            // File chi tiết hỏng / vừa cách ly: báo một lần (kho chỉ trả mỗi vấn đề một lần)
            var storeProblems = _detailStore.TakeProblems();
            foreach (string problem in storeProblems) AppendLog("⚠️ " + problem);
            if (storeProblems.Count > 0)
            {
                notice += "  ·  " + storeProblems[0] + (storeProblems.Count > 1 ? $" (và {storeProblems.Count - 1} vấn đề khác, xem log)" : "");
                warn = true;
            }
            SetSyncNotice(notice, warn);
        }

        /// <summary>
        /// Trước bảng kê / tờ khai: HĐ đang hiện chưa có chi tiết trong máy thì hỏi lấy từ cổng; lấy xong dựng lại các bảng chi tiết.
        /// Trả về các dòng HĐ vẫn thiếu chi tiết (người dùng chọn Không, hủy đăng nhập, hoặc lấy lỗi) để người gọi liệt kê.
        /// </summary>
        private async Task<List<SearchResult>> EnsureDetailsForReportAsync()
        {
            List<SearchResult> MissingRows() =>
                _latestResults.Where(r => r.HasLookupKeys() && _detailService.CountMissing(new[] { r }) > 0).ToList();

            var missing = MissingRows();
            if (missing.Count == 0) return missing;
            var targets = SyncPlanner.DistinctByLookupKey(missing);
            string? own = _currentTaxCode;
            if (!AskFetchFromPortal("chi tiết", targets.Count) || !await EnsurePortalForViewedAsync()) return MissingRows();

            var modal = ProcessingForm.ShowFor(this);
            using var flowCts = CancellationTokenSource.CreateLinkedTokenSource(modal.CancellationToken);
            _portalFlowCts = flowCts;
            try
            {
                await _detailService.PrefetchAsync(targets, n =>
                {
                    modal.UpdateStatus($"Chi tiết {n}/{targets.Count} HĐ");
                    modal.Report(new BatchProgress("Chi tiết", n, targets.Count, 0));
                }, flowCts.Token, allowPortal: true, ownerTaxCode: own);
            }
            catch (OperationCanceledException)
            {
                AppendLog("ℹ️ Đã dừng lấy chi tiết còn thiếu.");
            }
            finally
            {
                _portalFlowCts = null;
                this.Enabled = true;
                modal.CloseFromOwner();
            }
            if (_sessionRejected) HandleSessionRejected();

            // Dựng lại các bảng chi tiết từ dữ liệu trong máy (đã có thêm phần vừa lấy)
            await _detailGridManager.PopulateDetailGridAsync(_latestResults, CancellationToken.None, null, allowPortal: false);
            ComposeSyncNotice();
            return MissingRows();
        }

        /// <summary>Câu báo HĐ thiếu chi tiết khi vẫn lập bảng kê / tờ khai với phần đã có.</summary>
        private static string MissingDetailsWarning(IReadOnlyCollection<SearchResult> missing) =>
            $"Thiếu chi tiết dòng hàng của {missing.Count} HĐ (chưa đồng bộ chi tiết), không có trong số liệu: " +
            string.Join(", ", missing.Take(20).Select(i => $"{i.Ky_hieu_hoa_don}-{i.So_hoa_don}")) +
            (missing.Count > 20 ? $" … và {missing.Count - 20} HĐ khác" : "") +
            ". Bấm Đồng bộ (tick \"Chi tiết dòng hàng hóa\") để lấy đủ.";

        #endregion

        #region Đồng bộ

        private async void btnDongBo_Click(object? sender, EventArgs e) => await RunFlowAsync("Đồng bộ", btnDongBo_RunAsync);

        /// <summary>
        /// Hộp tùy chọn → (cần thì) popup đăng nhập → danh sách từ cổng → lưu vào máy → ghi mốc (chỉ khi lấy đủ)
        /// → chi tiết / file gốc theo tùy chọn → hiển thị như Tìm kiếm. Hủy giữ phần đã lưu, không ghi mốc. 401: dừng, xóa phiên.
        /// </summary>
        private async Task btnDongBo_RunAsync()
        {
            DateTime from = dtpFromDate.Value.Date;
            DateTime to = dtpToDate.Value.Date;
            if (from > to)
            {
                MessageBox.Show("Ngày bắt đầu không thể lớn hơn ngày kết thúc.", "Lỗi nhập liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var scope = new SearchScope(rbBought.Checked || rbAllInvoices.Checked, rbSold.Checked || rbAllInvoices.Checked);

            SyncOptions options;
            using (var dialog = new SyncDialog(SyncPlanner.RangeText(from, to, scope), new SyncOptions(_prefs.SyncDetails, _prefs.SyncFiles, _prefs.SyncOnlyMissing)))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                options = dialog.Result;
            }
            _prefs.SyncDetails = options.Details;
            _prefs.SyncFiles = options.Files;
            _prefs.SyncOnlyMissing = options.OnlyMissing;
            SavePrefs();

            if (!await EnsurePortalSessionAsync()) return;
            string? own = _portalTaxCode;
            if (own == null || !LocalInvoiceStore.IsValidTaxCode(own))
            {
                MessageBox.Show(this, $"Tài khoản cổng thuế \"{_portalUsername}\" không phải MST hợp lệ nên không lưu được hóa đơn vào máy.\n" +
                    "Đăng xuất cổng thuế ở thanh trạng thái rồi đăng nhập bằng MST doanh nghiệp.",
                    "Không đồng bộ được", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            // Dữ liệu đồng bộ luôn ghi vào MST của phiên cổng
            if (own != _currentTaxCode) SwitchCompany(own);

            var labels = SyncPlanner.TypeLabels(scope);
            var lines = new List<string>();
            var problems = new List<string>();
            bool cancelled = false, rejected = false;
            var collected = new List<SearchResult>();
            List<SearchResult> results = new();

            ResetFilterInputs();
            btnDongBo.Enabled = false;
            btnDongBo.Text = "Đang đồng bộ...";
            this.Cursor = Cursors.WaitCursor;
            var modal = ProcessingForm.ShowFor(this);
            using var flowCts = CancellationTokenSource.CreateLinkedTokenSource(modal.CancellationToken);
            _sessionRejected = false;
            _portalFlowCts = flowCts;
            var ct = flowCts.Token;
            try
            {
                // --- Danh sách: luôn lấy lại (cập nhật trạng thái hủy/thay thế) ---
                List<string> failedChunks;
                IReadOnlyList<string> warnings;
                bool listStopped = false;
                try
                {
                    (results, failedChunks, warnings) = await SearchInvoicesAsync(from, to, scope.Sold, scope.Bought,
                        status => modal.UpdateStatus("Danh sách: " + status), ct, collected);
                }
                catch (OperationCanceledException)
                {
                    // Hủy hoặc 401 giữa chừng: vẫn lưu các trang đã lấy được, không ghi mốc
                    results = InvoiceSearchResults.Deduplicate(collected);
                    failedChunks = new List<string>();
                    warnings = Array.Empty<string>();
                    listStopped = true;
                }

                modal.UpdateStatus($"Đang lưu {results.Count} hóa đơn vào máy...");
                var storeTask = StoreInvoicesAsync(results, own);
                TrackStoreTask(storeTask);
                bool stored = await storeTask;
                lines.Add($"Danh sách: {results.Count} hóa đơn" + (stored ? "" : " (không lưu được vào máy, xem log)"));
                problems.AddRange(failedChunks.Select(c => "Trang lỗi: " + c));
                problems.AddRange(warnings);

                bool listCancelled = listStopped && !_sessionRejected;
                if (stored && SyncPlanner.CanRecord(failedChunks.Count, warnings.Count, listCancelled, _sessionRejected) && !listStopped)
                {
                    string? recordProblem = RecordSync(own, labels, from, to);
                    if (recordProblem != null) problems.Add(recordProblem);
                    else lines.Add("Đã ghi mốc đồng bộ " + SyncPlanner.RangeText(from, to, scope));
                }
                else
                {
                    lines.Add("Chưa ghi mốc đồng bộ: danh sách khoảng này chưa lấy đủ.");
                }
                if (listStopped || _sessionRejected) throw new OperationCanceledException();

                // --- Chi tiết dòng hàng ---
                if (options.Details)
                {
                    // "Tất cả": cùng HĐ ở cả Bán ra và Mua vào chỉ lấy một lần
                    var targets = SyncPlanner.DistinctByLookupKey(results);
                    if (options.OnlyMissing)
                        targets = SyncPlanner.Split(targets, r => _detailService.CountMissing(new[] { r }) == 0).Missing;
                    int total = targets.Count;
                    modal.UpdateStatus($"Chi tiết 0/{total} HĐ");
                    // Không tick "Chỉ lấy HĐ chưa có": lấy lại từ cổng cả HĐ đã có trong máy
                    var pages = await _detailService.PrefetchAsync(targets, n =>
                    {
                        modal.UpdateStatus($"Chi tiết {n}/{total} HĐ");
                        modal.Report(new BatchProgress("Chi tiết", n, total, 0));
                    }, ct, allowPortal: true, forceRefresh: !options.OnlyMissing, ownerTaxCode: own);
                    ct.ThrowIfCancellationRequested();
                    var noDetail = targets.Where((_, i) => pages[i] == null).ToList();
                    lines.Add($"Chi tiết: {total - noDetail.Count}/{total} HĐ" + (options.OnlyMissing ? " (chỉ HĐ chưa có trong máy)" : ""));
                    if (noDetail.Count > 0)
                        problems.Add($"Không lấy được chi tiết {noDetail.Count} HĐ:\n{SyncPlanner.ListInvoices(noDetail)}");
                }

                // --- File gốc XML/PDF ---
                if (options.Files)
                {
                    var targets = InvoiceDownloadPlan.Build(results).Select(p => p.Invoice).ToList();
                    if (options.OnlyMissing)
                        targets = SyncPlanner.Split(targets, r => HasLocalOriginal(own, r)).Missing;
                    string work = Path.Combine(Path.GetTempPath(), $"E-Tax-Sync_{Guid.NewGuid()}");
                    try
                    {
                        var (saved, failed) = await FetchOriginalFilesAsync(own, targets, work, (n, status) =>
                        {
                            modal.UpdateStatus(status);
                            modal.Report(new BatchProgress("File gốc", n, targets.Count, 0));
                        }, ct);
                        lines.Add($"File gốc: {saved}/{targets.Count} HĐ" + (options.OnlyMissing ? " (chỉ HĐ chưa có trong máy)" : ""));
                        if (failed.Count > 0)
                            problems.Add($"Không lấy được file gốc {failed.Count} HĐ:\n" +
                                string.Join("\n", failed.Take(20).Select(f => $"{f.Key.Ky_hieu_hoa_don}-{f.Key.So_hoa_don} ({f.Value})")) +
                                (failed.Count > 20 ? $"\n… và {failed.Count - 20} HĐ khác" : ""));
                    }
                    finally
                    {
                        try { if (Directory.Exists(work)) Directory.Delete(work, true); }
                        catch (Exception exClean) { AppendLog($"⚠️ Không xóa được thư mục tạm đồng bộ: {exClean.Message}"); }
                    }
                    ct.ThrowIfCancellationRequested();
                }
            }
            catch (OperationCanceledException)
            {
                if (_sessionRejected) rejected = true;
                else cancelled = true;
                AppendLog(rejected ? "❌ Đồng bộ dừng: cổng thuế từ chối phiên (401)." : "ℹ️ Người dùng đã hủy đồng bộ.");
            }
            catch (Exception ex)
            {
                AppendLog($"❌ Lỗi không mong muốn khi đồng bộ: {ex}");
                problems.Add("Lỗi: " + ex.Message);
            }
            finally
            {
                _portalFlowCts = null;
                this.Enabled = true;
                modal.CloseFromOwner();
                btnDongBo.Enabled = true;
                btnDongBo.Text = LabelOf(btnDongBo);
                this.Cursor = Cursors.Default;
            }
            if (_sessionRejected) rejected = true;
            foreach (string problem in _detailStore.TakeProblems())
            {
                AppendLog("⚠️ " + problem);
                problems.Add(problem);
            }

            // Hiển thị như Tìm kiếm (kể cả khi hủy: phần đã lưu vẫn xem được)
            try
            {
                await ShowLocalResultsAsync(from, to, scope, CancellationToken.None);
            }
            catch (Exception ex)
            {
                AppendLog($"❌ Lỗi hiển thị dữ liệu trong máy sau đồng bộ: {ex}");
            }

            if (rejected)
            {
                HandleSessionRejected(showMessage: false);
                lines.Add("Phiên cổng thuế đã hết hạn hoặc bị từ chối nên đồng bộ dừng giữa chừng và đã đăng xuất cổng thuế. " +
                    "Bấm \"Đồng bộ\" lần nữa để đăng nhập lại.");
            }
            else if (cancelled)
            {
                lines.Add("Đã hủy: phần đã lấy được vẫn lưu trong máy, chưa ghi mốc đồng bộ nếu danh sách chưa lấy xong.");
            }
            string message = string.Join("\n", lines.Select(l => "• " + l));
            if (problems.Count > 0) message += "\n\nCác mục gặp lỗi:\n - " + string.Join("\n - ", problems);
            bool bad = rejected || cancelled || problems.Count > 0;
            MessageBox.Show(this, message,
                rejected ? "Đồng bộ dừng (hết phiên cổng thuế)" : cancelled ? "Đã hủy đồng bộ" : bad ? "Đồng bộ xong (có lỗi)" : "Đồng bộ xong",
                MessageBoxButtons.OK, bad ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        // ───────── VinInvoice sync ─────────

        private async Task btnVinInvoice_RunAsync()
        {
            DateTime from = dtpFromDate.Value.Date;
            DateTime to = dtpToDate.Value.Date;
            if (from > to)
            {
                MessageBox.Show("Ngày bắt đầu không thể lớn hơn ngày kết thúc.", "Lỗi nhập liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var cred = _vinCred.Load();
            if (cred == null)
            {
                cred = PromptVinCredentials(null, null);
                if (cred == null) return;
                _vinCred.Save(cred.Value.username, cred.Value.password);
            }

            using var client = new VinInvoiceClient();
            var modal = ProcessingForm.ShowFor(this);
            using var flowCts = CancellationTokenSource.CreateLinkedTokenSource(modal.CancellationToken);
            var ct = flowCts.Token;
            try
            {
                modal.UpdateStatus("Đang đăng nhập VinInvoice…");
                bool ok = await client.LoginAsync(cred.Value.username, cred.Value.password, ct).ConfigureAwait(false);
                if (!ok)
                {
                    modal.Close();
                    // Credentials sai: hỏi lại rồi lưu mới
                    var newCred = PromptVinCredentials(cred.Value.username, "Đăng nhập thất bại. Kiểm tra lại tài khoản/mật khẩu.");
                    if (newCred == null) return;
                    _vinCred.Save(newCred.Value.username, newCred.Value.password);
                    ShowStatusMessage("VinInvoice: đăng nhập thất bại.", Color.OrangeRed, 5000);
                    return;
                }

                string? mst = client.TenantTaxCode;
                if (string.IsNullOrEmpty(mst) || !LocalInvoiceStore.IsValidTaxCode(mst))
                {
                    modal.Close();
                    MessageBox.Show(this, $"MST doanh nghiệp từ VinInvoice là \"{mst}\" — không hợp lệ, không thể lưu hóa đơn.",
                        "VinInvoice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                modal.UpdateStatus("Đang lấy danh sách hóa đơn từ VinInvoice…");
                List<VinInvoiceItem> items = await client.GetSoldInvoicesAsync(
                    from.ToUniversalTime(), to.Date.AddDays(1).ToUniversalTime().AddSeconds(-1),
                    onProgress: (got, total) => modal.UpdateStatus($"VinInvoice: đã lấy {got}/{total} HĐ…"),
                    ct: ct).ConfigureAwait(false);

                var results = items.Select(VinInvoiceClient.ToSearchResult).ToList();
                modal.UpdateStatus($"Đang lưu {results.Count} HĐ VinInvoice vào máy…");
                bool stored = await StoreInvoicesAsync(results, mst).ConfigureAwait(false);
                modal.Close();

                if (_currentTaxCode != mst) SwitchCompany(mst);
                ResetFilterInputs();
                BindMainGrid(results);
                UpdateInvoiceSummary(results);
                ComposeSyncNotice();
                AppendLog($"✅ VinInvoice: đồng bộ {results.Count} HĐ bán ra ({mst}) từ {from:dd/MM/yyyy} đến {to:dd/MM/yyyy}.");
                MessageBox.Show(this,
                    $"• {results.Count} hóa đơn bán ra từ VinInvoice\n" +
                    $"• Doanh nghiệp: {client.CompanyName} ({mst})\n" +
                    (stored ? "" : "\n⚠️ Không lưu được vào máy, xem log."),
                    "VinInvoice — Đồng bộ xong", MessageBoxButtons.OK,
                    stored ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }
            catch (OperationCanceledException)
            {
                AppendLog("ℹ️ VinInvoice: đã hủy.");
            }
            catch (Exception ex)
            {
                modal.Close();
                AppendLog($"❌ VinInvoice lỗi: {ex.Message}");
                MessageBox.Show(this, $"Lỗi khi lấy dữ liệu VinInvoice:\n{ex.Message}", "VinInvoice", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>Dialog nhỏ nhập tài khoản VinInvoice, trả về null nếu hủy.</summary>
        private (string username, string password)? PromptVinCredentials(string? defaultUser, string? errorMessage)
        {
            using var dlg = new Form
            {
                Text = "Tài khoản VinInvoice (Viettel)",
                Width = 360, Height = errorMessage != null ? 230 : 200,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false, MinimizeBox = false,
                StartPosition = FormStartPosition.CenterParent,
                Font = UiTheme.BaseFont,
            };
            int y = 12;
            if (errorMessage != null)
            {
                var lbl = new Label { Text = errorMessage, Left = 12, Top = y, Width = 320, Height = 30, ForeColor = Color.OrangeRed };
                dlg.Controls.Add(lbl);
                y += 34;
            }
            var lblU = new Label { Text = "Tài khoản (MST):", Left = 12, Top = y, Width = 130, Height = 20 };
            var txtU = new TextBox { Left = 148, Top = y - 2, Width = 185, Text = defaultUser ?? "" };
            y += 28;
            var lblP = new Label { Text = "Mật khẩu:", Left = 12, Top = y, Width = 130, Height = 20 };
            var txtP = new TextBox { Left = 148, Top = y - 2, Width = 185, UseSystemPasswordChar = true };
            y += 28;
            var lblNote = new Label { Text = "Thông tin chỉ lưu trên máy này (mã hóa DPAPI).", Left = 12, Top = y, Width = 320, Height = 20, ForeColor = Color.Gray };
            y += 28;
            var btnOk = new Button { Text = "Đăng nhập", DialogResult = DialogResult.OK, Left = 148, Top = y, Width = 100 };
            var btnCancel = new Button { Text = "Hủy", DialogResult = DialogResult.Cancel, Left = 258, Top = y, Width = 75 };
            dlg.Controls.AddRange(new Control[] { lblU, txtU, lblP, txtP, lblNote, btnOk, btnCancel });
            dlg.AcceptButton = btnOk;
            dlg.CancelButton = btnCancel;
            if (dlg.ShowDialog(this) != DialogResult.OK) return null;
            if (string.IsNullOrWhiteSpace(txtU.Text) || string.IsNullOrWhiteSpace(txtP.Text)) return null;
            return (txtU.Text.Trim(), txtP.Text);
        }

        // ───────── Ghi mốc ─────────

        /// <summary>Ghi mốc cho từng loại. sync.json hỏng thì cách ly (đổi tên .corrupt, không xóa) rồi ghi lại. Trả về câu báo lỗi hoặc null.</summary>
        private string? RecordSync(string own, IReadOnlyList<string> labels, DateTime from, DateTime to)
        {
            DateTime now = DateTime.UtcNow;
            try
            {
                foreach (string label in labels) _syncLedger.Record(own, label, from, to, now);
                return null;
            }
            catch (InvalidDataException ex)
            {
                string path = Path.Combine(_store.Root, own, "sync.json");
                try
                {
                    string target = path + "." + Guid.NewGuid().ToString("N") + ".corrupt";
                    File.Move(path, target);
                    AppendLog($"⚠️ File mốc đồng bộ bị hỏng, đã đổi tên thành {Path.GetFileName(target)}.");
                    foreach (string label in labels) _syncLedger.Record(own, label, from, to, now);
                    return $"File mốc đồng bộ bị hỏng ({ex.Message}) đã được đổi tên thành .corrupt; các mốc đồng bộ cũ không còn được tính.";
                }
                catch (Exception ex2) when (ex2 is IOException || ex2 is UnauthorizedAccessException || ex2 is InvalidDataException)
                {
                    return "Không ghi được mốc đồng bộ: " + ex2.Message;
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                return "Không ghi được mốc đồng bộ: " + ex.Message;
            }
        }

        #endregion
    }
}
