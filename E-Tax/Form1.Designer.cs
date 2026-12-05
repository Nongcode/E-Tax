using System.Drawing;
using System.Windows.Forms;

namespace E_Tax
{
    partial class Form1
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        // ==== Các control được khai báo ở đây ====
        private System.Windows.Forms.TextBox txtUser;
        private System.Windows.Forms.TextBox txtPass;
        private System.Windows.Forms.TextBox txtCaptcha;
        private System.Windows.Forms.PictureBox picCaptcha;
        private System.Windows.Forms.Button btnRefreshCaptcha;
        private System.Windows.Forms.Button btnLogin;
        private System.Windows.Forms.CheckBox chkKeepLogin;
        private System.Windows.Forms.Panel panelLogin;
        private System.Windows.Forms.Panel panelSearch;
        private System.Windows.Forms.Label lblVersion;
        private System.Windows.Forms.DataGridView dgvDetails;
        private System.Windows.Forms.DataGridView dgvMua;
        private System.Windows.Forms.DataGridView dgvBan;
        private System.Windows.Forms.DataGridView dgvVatNop;
        private System.Windows.Forms.DataGridView dgvGiamThue;

        private DataGridViewCheckBoxColumn colDgvCheck;
        private DataGridViewTextBoxColumn colDgvSTT;
        private DataGridViewTextBoxColumn colDgvLoaiHD;
        private DataGridViewTextBoxColumn colDgvRuiRo;
        private DataGridViewTextBoxColumn colDgvPhanLoai;
        private Button btnKhoHoaDon;
        private Button btnKiemTraNCC;
        private Button btnKeKhai;
        private DataGridViewTextBoxColumn colDgvMST;
        private DataGridViewTextBoxColumn colDgvKHMauSo;
        private DataGridViewTextBoxColumn colDgvKHHoaDon;
        private DataGridViewTextBoxColumn colDgvSoHoaDon;
        private DataGridViewTextBoxColumn colDgvNgayLap;
        private DataGridViewTextBoxColumn colDgvThongTinHD;
        private DataGridViewTextBoxColumn colDgvTienChuaThue;
        private DataGridViewTextBoxColumn colDgvTienThue;
        private DataGridViewTextBoxColumn colDgvTongTien;
        private DataGridViewButtonColumn colDgvTraCuu;

        /// <summary>
        /// Khởi tạo các control trên form.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            txtUser = new TextBox();
            txtPass = new TextBox();
            txtCaptcha = new TextBox();
            btnRefreshCaptcha = new Button();
            btnLogin = new Button();
            chkKeepLogin = new CheckBox();
            panelLogin = new Panel();
            panel3 = new Panel();
            panelActivation = new Panel();
            panel4 = new Panel();
            btnActivate = new Button();
            label6 = new Label();
            txtActivationKey = new TextBox();
            label5 = new Label();
            lblMachineId = new Label();
            txtMachineId = new TextBox();
            btnCopyMachineId = new Button();
            panel2 = new Panel();
            panel1 = new Panel();
            picCaptcha = new PictureBox();
            panelSearch = new Panel();
            mainSplitContainer = new SplitContainer();
            label1 = new Label();
            dtpFromDate = new DateTimePicker();
            label2 = new Label();
            dtpToDate = new DateTimePicker();
            lblPeriod = new Label();
            cbPeriodKind = new ComboBox();
            cbPeriodNumber = new ComboBox();
            nudPeriodYear = new NumericUpDown();
            btnTaiHDGoc = new Button();
            btnCnKoPdf = new Button();
            btnGopPdf = new Button();
            btnXemHD = new Button();
            gbInvoiceType = new GroupBox();
            rbAllInvoices = new RadioButton();
            rbBought = new RadioButton();
            rbSold = new RadioButton();
            btnLeftSearch = new Button();
            btnExportChiTiet = new Button();
            btnExportDS = new Button();
            btnExportBangKeMua = new Button();
            btnExportBangKeBan = new Button();
            tabControlMain = new TabControl();
            tabTongHop = new TabPage();
            dgvMain = new DataGridView();
            colDgvCheck = new DataGridViewCheckBoxColumn();
            colDgvSTT = new DataGridViewTextBoxColumn();
            colDgvTraCuu = new DataGridViewButtonColumn();
            colDgvMST = new DataGridViewTextBoxColumn();
            colDgvKHMauSo = new DataGridViewTextBoxColumn();
            colDgvKHHoaDon = new DataGridViewTextBoxColumn();
            colDgvSoHoaDon = new DataGridViewTextBoxColumn();
            colDgvNgayLap = new DataGridViewTextBoxColumn();
            colDgvThongTinHD = new DataGridViewTextBoxColumn();
            colDgvTienChuaThue = new DataGridViewTextBoxColumn();
            colDgvTienThue = new DataGridViewTextBoxColumn();
            colDgvTongTien = new DataGridViewTextBoxColumn();
            tabChiTiet = new TabPage();
            dgvDetails = new DataGridView();
            tabDkMua = new TabPage();
            dgvMua = new DataGridView();
            tabBKBan = new TabPage();
            dgvBan = new DataGridView();
            tabVATNop = new TabPage();
            dgvVatNop = new DataGridView();
            tabGiamThue = new TabPage();
            dgvGiamThue = new DataGridView();
            gbNguoiBan = new GroupBox();
            txtKtraMaDoanhNghiep = new TextBox();
            btnKtraDNMuaLe = new Button();
            lblGhiChu = new Label();
            txtGhiChu = new TextBox();
            btnMoGhiChu = new Button();
            txtLocSoHD = new TextBox();
            txtLocNCC = new TextBox();
            cboLocLoai = new ComboBox();
            chkChiCoGhiChu = new CheckBox();
            btnRightSearch = new Button();
            downloadProgressBar = new ProgressBar();
            lblDownloadStatus = new Label();
            lblLoginTitle = new Label();
            lblLoginSubtitle = new Label();
            colDgvLoaiHD = new DataGridViewTextBoxColumn();
            colDgvRuiRo = new DataGridViewTextBoxColumn();
            colDgvPhanLoai = new DataGridViewTextBoxColumn();
            btnKhoHoaDon = new Button();
            btnKiemTraNCC = new Button();
            btnKeKhai = new Button();
            lblVersion = new Label();
            lblStatusMessage = new Label();
            statusTimer = new System.Windows.Forms.Timer(components);
            statusBar = new StatusStrip();
            lblStatusInvoices = new ToolStripStatusLabel();
            lblStatusUser = new ToolStripStatusLabel();
            lblLogout = new ToolStripStatusLabel();
            lblStatusLicense = new ToolStripStatusLabel();
            panelLogin.SuspendLayout();
            statusBar.SuspendLayout();
            panelActivation.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)picCaptcha).BeginInit();
            panelSearch.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)mainSplitContainer).BeginInit();
            mainSplitContainer.Panel1.SuspendLayout();
            mainSplitContainer.SuspendLayout();
            gbInvoiceType.SuspendLayout();
            tabControlMain.SuspendLayout();
            tabTongHop.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvMain).BeginInit();
            tabChiTiet.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvDetails).BeginInit();
            tabDkMua.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvMua).BeginInit();
            tabBKBan.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvBan).BeginInit();
            tabVATNop.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvVatNop).BeginInit();
            tabGiamThue.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvGiamThue).BeginInit();
            gbNguoiBan.SuspendLayout();
            SuspendLayout();
            // 
            // txtUser
            // 
            txtUser.BorderStyle = BorderStyle.None;
            txtUser.Font = new Font("Segoe UI", 12F, FontStyle.Italic, GraphicsUnit.Point, 0);
            txtUser.ForeColor = Color.FromArgb(0, 117, 214);
            txtUser.Location = new Point(60, 88);
            txtUser.Multiline = true;
            txtUser.Name = "txtUser";
            txtUser.PlaceholderText = "Nhập tài khoản...";
            txtUser.Size = new Size(350, 30);
            txtUser.TabIndex = 3;
            // 
            // txtPass
            // 
            txtPass.BorderStyle = BorderStyle.None;
            txtPass.Font = new Font("Segoe UI", 12F, FontStyle.Italic, GraphicsUnit.Point, 0);
            txtPass.ForeColor = Color.FromArgb(0, 117, 214);
            txtPass.Location = new Point(60, 144);
            txtPass.Multiline = true;
            txtPass.Name = "txtPass";
            txtPass.PasswordChar = '*';
            txtPass.PlaceholderText = "Nhập mật khẩu...";
            txtPass.Size = new Size(350, 30);
            txtPass.TabIndex = 4;
            // 
            // txtCaptcha
            // 
            txtCaptcha.BorderStyle = BorderStyle.None;
            txtCaptcha.Font = new Font("Segoe UI", 12F, FontStyle.Italic, GraphicsUnit.Point, 0);
            txtCaptcha.ForeColor = Color.FromArgb(0, 117, 214);
            txtCaptcha.Location = new Point(60, 200);
            txtCaptcha.Multiline = true;
            txtCaptcha.Name = "txtCaptcha";
            txtCaptcha.PlaceholderText = "Nhập mã bên dưới...";
            txtCaptcha.Size = new Size(350, 30);
            txtCaptcha.TabIndex = 5;
            // 
            // btnRefreshCaptcha
            // 
            btnRefreshCaptcha.BackColor = Color.Transparent;
            btnRefreshCaptcha.Font = new Font("Segoe UI", 27.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            btnRefreshCaptcha.ForeColor = Color.FromArgb(0, 117, 214);
            btnRefreshCaptcha.Location = new Point(343, 254);
            btnRefreshCaptcha.Name = "btnRefreshCaptcha";
            btnRefreshCaptcha.Size = new Size(67, 66);
            btnRefreshCaptcha.TabIndex = 7;
            btnRefreshCaptcha.Text = "↻";
            btnRefreshCaptcha.UseVisualStyleBackColor = false;
            btnRefreshCaptcha.Click += btnRefreshCaptcha_Click;
            //
            // chkKeepLogin
            //
            chkKeepLogin.AutoSize = true;
            chkKeepLogin.Font = new Font("Segoe UI", 9.75F, FontStyle.Regular, GraphicsUnit.Point, 0);
            chkKeepLogin.ForeColor = Color.FromArgb(55, 65, 81);
            chkKeepLogin.Location = new Point(60, 328);
            chkKeepLogin.Name = "chkKeepLogin";
            chkKeepLogin.TabIndex = 9;
            chkKeepLogin.Text = "Duy trì đăng nhập trên máy này";
            chkKeepLogin.UseVisualStyleBackColor = true;
            //
            // btnLogin
            // 
            btnLogin.BackColor = Color.FromArgb(0, 117, 214);
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.FlatStyle = FlatStyle.Flat;
            btnLogin.Font = new Font("Segoe UI Emoji", 14.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
            btnLogin.ForeColor = Color.White;
            btnLogin.Location = new Point(60, 360);
            btnLogin.Name = "btnLogin";
            btnLogin.Size = new Size(350, 54);
            btnLogin.TabIndex = 8;
            btnLogin.Text = "ĐĂNG NHẬP";
            btnLogin.UseVisualStyleBackColor = false;
            btnLogin.Click += btnLogin_Click;
            // 
            // panelLogin
            // 
            panelLogin.Controls.Add(lblLoginTitle);
            panelLogin.Controls.Add(lblLoginSubtitle);
            panelLogin.Controls.Add(panel3);
            panelLogin.Controls.Add(panelActivation);
            panelLogin.Controls.Add(panel2);
            panelLogin.Controls.Add(panel1);
            panelLogin.Controls.Add(txtUser);
            panelLogin.Controls.Add(txtPass);
            panelLogin.Controls.Add(txtCaptcha);
            panelLogin.Controls.Add(picCaptcha);
            panelLogin.Controls.Add(btnRefreshCaptcha);
            panelLogin.Controls.Add(btnLogin);
            panelLogin.Controls.Add(chkKeepLogin);
            panelLogin.Location = new Point(289, 26);
            panelLogin.Name = "panelLogin";
            panelLogin.Size = new Size(471, 394);
            panelLogin.TabIndex = 0;
            // 
            // lblLoginTitle
            // 
            lblLoginTitle.Font = new Font("Segoe UI", 20F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblLoginTitle.ForeColor = Color.FromArgb(0, 117, 214);
            lblLoginTitle.Location = new Point(60, 0);
            lblLoginTitle.Name = "lblLoginTitle";
            lblLoginTitle.Size = new Size(350, 42);
            lblLoginTitle.TabIndex = 20;
            lblLoginTitle.Text = "Đăng nhập";
            lblLoginTitle.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lblLoginSubtitle
            // 
            lblLoginSubtitle.Font = new Font("Segoe UI", 9.75F, FontStyle.Regular, GraphicsUnit.Point, 0);
            lblLoginSubtitle.ForeColor = Color.FromArgb(107, 114, 128);
            lblLoginSubtitle.Location = new Point(60, 42);
            lblLoginSubtitle.Name = "lblLoginSubtitle";
            lblLoginSubtitle.Size = new Size(350, 22);
            lblLoginSubtitle.TabIndex = 21;
            lblLoginSubtitle.Text = "Tài khoản hoadondientu.gdt.gov.vn";
            lblLoginSubtitle.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // panel3
            // 
            panel3.BackColor = Color.FromArgb(0, 117, 214);
            panel3.Location = new Point(60, 233);
            panel3.Name = "panel3";
            panel3.Size = new Size(350, 1);
            panel3.TabIndex = 19;
            // 
            // panelActivation
            // 
            panelActivation.Controls.Add(panel4);
            panelActivation.Controls.Add(btnActivate);
            panelActivation.Controls.Add(label6);
            panelActivation.Controls.Add(txtActivationKey);
            panelActivation.Controls.Add(label5);
            panelActivation.Controls.Add(lblMachineId);
            panelActivation.Controls.Add(txtMachineId);
            panelActivation.Controls.Add(btnCopyMachineId);
            panelActivation.Font = new Font("Segoe UI", 9.75F, FontStyle.Italic, GraphicsUnit.Point, 0);
            panelActivation.Location = new Point(16, 430);
            panelActivation.Name = "panelActivation";
            panelActivation.Size = new Size(439, 142);
            panelActivation.TabIndex = 17;
            panelActivation.Visible = false;
            // 
            // panel4
            // 
            panel4.BackColor = Color.FromArgb(0, 117, 214);
            panel4.Location = new Point(64, 67);
            panel4.Name = "panel4";
            panel4.Size = new Size(236, 1);
            panel4.TabIndex = 19;
            // 
            // btnActivate
            // 
            btnActivate.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            btnActivate.ForeColor = Color.FromArgb(0, 117, 214);
            btnActivate.Location = new Point(320, 34);
            btnActivate.Name = "btnActivate";
            btnActivate.Size = new Size(75, 38);
            btnActivate.TabIndex = 3;
            btnActivate.Text = "Kích hoạt";
            btnActivate.UseVisualStyleBackColor = true;
            btnActivate.Click += btnActivate_Click;
            // 
            // label6
            // 
            label6.AutoSize = true;
            label6.Font = new Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point, 0);
            label6.ForeColor = Color.FromArgb(0, 117, 214);
            label6.Location = new Point(21, 41);
            label6.Name = "label6";
            label6.Size = new Size(34, 21);
            label6.TabIndex = 2;
            label6.Text = "Mã";
            // 
            // txtActivationKey
            // 
            txtActivationKey.Location = new Point(64, 42);
            txtActivationKey.Multiline = true;
            txtActivationKey.Name = "txtActivationKey";
            txtActivationKey.Size = new Size(232, 23);
            txtActivationKey.TabIndex = 1;
            // 
            // label5
            // 
            label5.AutoSize = true;
            label5.Font = new Font("Segoe UI", 12F, FontStyle.Italic, GraphicsUnit.Point, 0);
            label5.Location = new Point(3, 0);
            label5.Name = "label5";
            label5.Size = new Size(377, 21);
            label5.TabIndex = 0;
            label5.Text = "Bản dùng thử đã hết hạn. Vui lòng liên hệ chủ sở hữu";
            //
            // lblMachineId
            //
            lblMachineId.AutoSize = true;
            lblMachineId.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblMachineId.ForeColor = Color.FromArgb(0, 117, 214);
            lblMachineId.Location = new Point(3, 97);
            lblMachineId.Name = "lblMachineId";
            lblMachineId.Size = new Size(55, 17);
            lblMachineId.TabIndex = 4;
            lblMachineId.Text = "Mã máy";
            //
            // txtMachineId
            //
            txtMachineId.Font = new Font("Consolas", 11.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            txtMachineId.Location = new Point(64, 93);
            txtMachineId.Name = "txtMachineId";
            txtMachineId.ReadOnly = true;
            txtMachineId.Size = new Size(232, 25);
            txtMachineId.TabIndex = 5;
            //
            // btnCopyMachineId
            //
            btnCopyMachineId.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            btnCopyMachineId.ForeColor = Color.FromArgb(0, 117, 214);
            btnCopyMachineId.Location = new Point(320, 90);
            btnCopyMachineId.Name = "btnCopyMachineId";
            btnCopyMachineId.Size = new Size(75, 30);
            btnCopyMachineId.TabIndex = 6;
            btnCopyMachineId.Text = "Sao chép";
            btnCopyMachineId.UseVisualStyleBackColor = true;
            btnCopyMachineId.Click += btnCopyMachineId_Click;
            //
            // panel2
            // 
            panel2.BackColor = Color.FromArgb(0, 117, 214);
            panel2.Location = new Point(60, 177);
            panel2.Name = "panel2";
            panel2.Size = new Size(350, 1);
            panel2.TabIndex = 18;
            // 
            // panel1
            // 
            panel1.BackColor = Color.FromArgb(0, 117, 214);
            panel1.Location = new Point(60, 121);
            panel1.Name = "panel1";
            panel1.Size = new Size(350, 1);
            panel1.TabIndex = 17;
            // 
            // picCaptcha
            // 
            picCaptcha.BorderStyle = BorderStyle.FixedSingle;
            picCaptcha.Location = new Point(60, 254);
            picCaptcha.Name = "picCaptcha";
            picCaptcha.Size = new Size(276, 66);
            picCaptcha.SizeMode = PictureBoxSizeMode.StretchImage;
            picCaptcha.TabIndex = 6;
            picCaptcha.TabStop = false;
            // 
            // panelSearch
            // 
            panelSearch.Controls.Add(mainSplitContainer);
            panelSearch.Controls.Add(downloadProgressBar);
            panelSearch.Controls.Add(lblDownloadStatus);
            panelSearch.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            panelSearch.ForeColor = Color.FromArgb(0, 117, 214);
            panelSearch.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            panelSearch.Location = new Point(10, 29);
            panelSearch.Name = "panelSearch";
            panelSearch.Size = new Size(962, 627);
            panelSearch.TabIndex = 1;
            // 
            // mainSplitContainer
            // 
            mainSplitContainer.Dock = DockStyle.Fill;
            mainSplitContainer.Location = new Point(0, 0);
            mainSplitContainer.Name = "mainSplitContainer";
            // 
            // mainSplitContainer.Panel1
            // 
            mainSplitContainer.Panel1.Controls.Add(label1);
            mainSplitContainer.Panel1.Controls.Add(dtpFromDate);
            mainSplitContainer.Panel1.Controls.Add(label2);
            mainSplitContainer.Panel1.Controls.Add(dtpToDate);
            mainSplitContainer.Panel1.Controls.Add(lblPeriod);
            mainSplitContainer.Panel1.Controls.Add(cbPeriodKind);
            mainSplitContainer.Panel1.Controls.Add(cbPeriodNumber);
            mainSplitContainer.Panel1.Controls.Add(nudPeriodYear);
            mainSplitContainer.Panel1.Controls.Add(btnTaiHDGoc);
            mainSplitContainer.Panel1.Controls.Add(btnCnKoPdf);
            mainSplitContainer.Panel1.Controls.Add(btnGopPdf);
            mainSplitContainer.Panel1.Controls.Add(btnXemHD);
            mainSplitContainer.Panel1.Controls.Add(gbInvoiceType);
            mainSplitContainer.Panel1.Controls.Add(btnLeftSearch);
            mainSplitContainer.Panel1.Controls.Add(btnExportChiTiet);
            mainSplitContainer.Panel1.Controls.Add(btnExportDS);
            mainSplitContainer.Panel1.Controls.Add(btnExportBangKeMua);
            mainSplitContainer.Panel1.Controls.Add(btnExportBangKeBan);
            mainSplitContainer.Panel1.Controls.Add(btnKiemTraNCC);
            mainSplitContainer.Panel1.Controls.Add(btnKeKhai);
            mainSplitContainer.Panel1.Controls.Add(tabControlMain);
            mainSplitContainer.Panel1.Controls.Add(gbNguoiBan);
            mainSplitContainer.Panel1.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            mainSplitContainer.Panel1.ForeColor = SystemColors.ControlText;
            mainSplitContainer.Panel2Collapsed = true;
            mainSplitContainer.Size = new Size(962, 649);
            mainSplitContainer.SplitterDistance = 650;
            mainSplitContainer.TabIndex = 30;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Font = new Font("Segoe UI", 11.25F, FontStyle.Italic, GraphicsUnit.Point, 0);
            label1.ForeColor = Color.FromArgb(0, 117, 214);
            label1.Location = new Point(10, 27);
            label1.Name = "label1";
            label1.Size = new Size(61, 20);
            label1.TabIndex = 22;
            label1.Text = "Từ ngày";
            // 
            // dtpFromDate
            // 
            dtpFromDate.CustomFormat = "dd/MM/yyyy";
            dtpFromDate.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            dtpFromDate.Format = DateTimePickerFormat.Custom;
            dtpFromDate.Location = new Point(10, 63);
            dtpFromDate.Name = "dtpFromDate";
            dtpFromDate.Size = new Size(156, 23);
            dtpFromDate.TabIndex = 24;
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Font = new Font("Segoe UI", 11.25F, FontStyle.Italic, GraphicsUnit.Point, 0);
            label2.ForeColor = Color.FromArgb(0, 117, 214);
            label2.Location = new Point(225, 27);
            label2.Name = "label2";
            label2.Size = new Size(70, 20);
            label2.TabIndex = 23;
            label2.Text = "Đến ngày";
            // 
            // dtpToDate
            // 
            dtpToDate.CustomFormat = "dd/MM/yyyy";
            dtpToDate.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            dtpToDate.Format = DateTimePickerFormat.Custom;
            dtpToDate.Location = new Point(225, 63);
            dtpToDate.Name = "dtpToDate";
            dtpToDate.Size = new Size(156, 23);
            dtpToDate.TabIndex = 25;
            // 
            // lblPeriod
            // 
            lblPeriod.AutoSize = true;
            lblPeriod.Font = new Font("Segoe UI", 11.25F, FontStyle.Italic, GraphicsUnit.Point, 0);
            lblPeriod.ForeColor = Color.FromArgb(0, 117, 214);
            lblPeriod.Location = new Point(400, 27);
            lblPeriod.Name = "lblPeriod";
            lblPeriod.Size = new Size(54, 20);
            lblPeriod.TabIndex = 26;
            lblPeriod.Text = "Kỳ thuế";
            // 
            // cbPeriodKind
            // 
            cbPeriodKind.DropDownStyle = ComboBoxStyle.DropDownList;
            cbPeriodKind.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            cbPeriodKind.Items.AddRange(new object[] { "Tùy chọn", "Tháng", "Quý", "Năm" });
            cbPeriodKind.Location = new Point(400, 62);
            cbPeriodKind.Name = "cbPeriodKind";
            cbPeriodKind.Size = new Size(82, 23);
            cbPeriodKind.TabIndex = 27;
            cbPeriodKind.SelectedIndexChanged += cbPeriodKind_SelectedIndexChanged;
            // 
            // cbPeriodNumber
            // 
            cbPeriodNumber.DropDownStyle = ComboBoxStyle.DropDownList;
            cbPeriodNumber.Enabled = false;
            cbPeriodNumber.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            cbPeriodNumber.Location = new Point(488, 62);
            cbPeriodNumber.Name = "cbPeriodNumber";
            cbPeriodNumber.Size = new Size(46, 23);
            cbPeriodNumber.TabIndex = 28;
            cbPeriodNumber.SelectedIndexChanged += PeriodValue_Changed;
            // 
            // nudPeriodYear
            // 
            nudPeriodYear.Enabled = false;
            nudPeriodYear.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            nudPeriodYear.Location = new Point(540, 62);
            nudPeriodYear.Maximum = new decimal(new int[] { 2100, 0, 0, 0 });
            nudPeriodYear.Minimum = new decimal(new int[] { 2000, 0, 0, 0 });
            nudPeriodYear.Name = "nudPeriodYear";
            nudPeriodYear.Size = new Size(62, 23);
            nudPeriodYear.TabIndex = 29;
            nudPeriodYear.Value = new decimal(new int[] { 2026, 0, 0, 0 });
            nudPeriodYear.ValueChanged += PeriodValue_Changed;
            // 
            // btnTaiHDGoc
            // 
            btnTaiHDGoc.BackColor = SystemColors.GradientActiveCaption;
            btnTaiHDGoc.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnTaiHDGoc.Location = new Point(505, 180);
            btnTaiHDGoc.Name = "btnTaiHDGoc";
            btnTaiHDGoc.Size = new Size(130, 30);
            btnTaiHDGoc.TabIndex = 10;
            btnTaiHDGoc.Text = "Tải tất cả HĐ Gốc";
            btnTaiHDGoc.UseVisualStyleBackColor = false;
            btnTaiHDGoc.Click += btnTaiHDGoc_Click;
            // 
            // btnCnKoPdf
            // 
            btnCnKoPdf.BackColor = SystemColors.GradientActiveCaption;
            btnCnKoPdf.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnCnKoPdf.Location = new Point(113, 181);
            btnCnKoPdf.Name = "btnCnKoPdf";
            btnCnKoPdf.Size = new Size(76, 30);
            btnCnKoPdf.TabIndex = 8;
            btnCnKoPdf.Text = "In pdf";
            btnCnKoPdf.UseVisualStyleBackColor = false;
            btnCnKoPdf.Click += btnCnKoPdf_Click;
            //
            // btnGopPdf
            //
            btnGopPdf.BackColor = SystemColors.GradientActiveCaption;
            btnGopPdf.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnGopPdf.Location = new Point(195, 181);
            btnGopPdf.Name = "btnGopPdf";
            btnGopPdf.Size = new Size(76, 30);
            btnGopPdf.TabIndex = 39;
            btnGopPdf.Text = "Gộp PDF";
            btnGopPdf.UseVisualStyleBackColor = false;
            btnGopPdf.Click += btnGopPdf_Click;
            // 
            // btnXemHD
            // 
            btnXemHD.BackColor = SystemColors.GradientActiveCaption;
            btnXemHD.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnXemHD.Location = new Point(10, 181);
            btnXemHD.Name = "btnXemHD";
            btnXemHD.Size = new Size(97, 30);
            btnXemHD.TabIndex = 7;
            btnXemHD.Text = "Xem HĐ";
            btnXemHD.UseVisualStyleBackColor = false;
            btnXemHD.Click += btnXemHD_Click;
            // 
            // gbInvoiceType
            // 
            gbInvoiceType.Controls.Add(rbAllInvoices);
            gbInvoiceType.Controls.Add(rbBought);
            gbInvoiceType.Controls.Add(rbSold);
            gbInvoiceType.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            gbInvoiceType.Location = new Point(7, 105);
            gbInvoiceType.Name = "gbInvoiceType";
            gbInvoiceType.Size = new Size(522, 60);
            gbInvoiceType.TabIndex = 29;
            gbInvoiceType.TabStop = false;
            gbInvoiceType.Text = "Chọn loại hóa đơn";
            // 
            // rbAllInvoices
            // 
            rbAllInvoices.AutoSize = true;
            rbAllInvoices.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            rbAllInvoices.Location = new Point(374, 25);
            rbAllInvoices.Name = "rbAllInvoices";
            rbAllInvoices.Size = new Size(104, 19);
            rbAllInvoices.TabIndex = 2;
            rbAllInvoices.Text = "Tất cả hoá đơn";
            rbAllInvoices.UseVisualStyleBackColor = true;
            // 
            // rbBought
            // 
            rbBought.AutoSize = true;
            rbBought.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            rbBought.Location = new Point(198, 24);
            rbBought.Name = "rbBought";
            rbBought.Size = new Size(120, 19);
            rbBought.TabIndex = 1;
            rbBought.Text = "Hóa đơn mua vào";
            rbBought.UseVisualStyleBackColor = true;
            // 
            // rbSold
            // 
            rbSold.AutoSize = true;
            rbSold.Checked = true;
            rbSold.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            rbSold.Location = new Point(20, 25);
            rbSold.Name = "rbSold";
            rbSold.Size = new Size(107, 19);
            rbSold.TabIndex = 0;
            rbSold.TabStop = true;
            rbSold.Text = "Hóa đơn bán ra";
            rbSold.UseVisualStyleBackColor = true;
            // 
            // btnLeftSearch
            // 
            btnLeftSearch.BackColor = SystemColors.ScrollBar;
            btnLeftSearch.Location = new Point(535, 112);
            btnLeftSearch.Name = "btnLeftSearch";
            btnLeftSearch.Size = new Size(96, 54);
            btnLeftSearch.TabIndex = 35;
            btnLeftSearch.Text = "Tìm kiếm";
            btnLeftSearch.UseVisualStyleBackColor = false;
            btnLeftSearch.Click += btnLeftSearch_Click;
            // 
            // btnExportChiTiet
            // 
            btnExportChiTiet.BackColor = SystemColors.GradientActiveCaption;
            btnExportChiTiet.Location = new Point(277, 180);
            btnExportChiTiet.Name = "btnExportChiTiet";
            btnExportChiTiet.Size = new Size(102, 30);
            btnExportChiTiet.TabIndex = 36;
            btnExportChiTiet.Text = "Tải chi tiết HĐ";
            btnExportChiTiet.UseVisualStyleBackColor = false;
            btnExportChiTiet.Click += btnExportChiTiet_Click;
            // 
            // btnExportDS
            // 
            btnExportDS.BackColor = SystemColors.GradientActiveCaption;
            btnExportDS.Location = new Point(385, 180);
            btnExportDS.Name = "btnExportDS";
            btnExportDS.Size = new Size(114, 30);
            btnExportDS.TabIndex = 37;
            btnExportDS.Text = "Tải danh sách HĐ";
            btnExportDS.UseVisualStyleBackColor = false;
            btnExportDS.Click += btnExportDS_Click;
            //
            // btnExportBangKeMua
            //
            btnExportBangKeMua.BackColor = SystemColors.GradientActiveCaption;
            btnExportBangKeMua.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnExportBangKeMua.Location = new Point(10, 220);
            btnExportBangKeMua.Name = "btnExportBangKeMua";
            btnExportBangKeMua.Size = new Size(140, 30);
            btnExportBangKeMua.TabIndex = 40;
            btnExportBangKeMua.Text = "Xuất bảng kê mua";
            btnExportBangKeMua.UseVisualStyleBackColor = false;
            btnExportBangKeMua.Click += btnExportBangKeMua_Click;
            //
            // btnExportBangKeBan
            //
            btnExportBangKeBan.BackColor = SystemColors.GradientActiveCaption;
            btnExportBangKeBan.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnExportBangKeBan.Location = new Point(156, 220);
            btnExportBangKeBan.Name = "btnExportBangKeBan";
            btnExportBangKeBan.Size = new Size(140, 30);
            btnExportBangKeBan.TabIndex = 41;
            btnExportBangKeBan.Text = "Xuất bảng kê bán";
            btnExportBangKeBan.UseVisualStyleBackColor = false;
            btnExportBangKeBan.Click += btnExportBangKeBan_Click;
            // 
            // tabControlMain
            // 
            tabControlMain.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            tabControlMain.Controls.Add(tabTongHop);
            tabControlMain.Controls.Add(tabChiTiet);
            tabControlMain.Controls.Add(tabDkMua);
            tabControlMain.Controls.Add(tabBKBan);
            tabControlMain.Controls.Add(tabVATNop);
            tabControlMain.Controls.Add(tabGiamThue);
            tabControlMain.ItemSize = new Size(300, 30);
            tabControlMain.Location = new Point(10, 262);
            tabControlMain.Name = "tabControlMain";
            tabControlMain.SelectedIndex = 0;
            tabControlMain.Size = new Size(943, 381);
            tabControlMain.TabIndex = 38;
            // 
            // tabTongHop
            // 
            tabTongHop.Controls.Add(dgvMain);
            tabTongHop.Location = new Point(4, 34);
            tabTongHop.Name = "tabTongHop";
            tabTongHop.Padding = new Padding(3);
            tabTongHop.Size = new Size(935, 374);
            tabTongHop.TabIndex = 0;
            tabTongHop.Text = "Tổng hợp";
            tabTongHop.UseVisualStyleBackColor = true;
            // 
            // dgvMain
            // 
            dgvMain.AllowUserToAddRows = false;
            dgvMain.AllowUserToDeleteRows = false;
            dgvMain.BackgroundColor = SystemColors.ButtonHighlight;
            dgvMain.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvMain.Columns.AddRange(new DataGridViewColumn[] { colDgvCheck, colDgvSTT, colDgvTraCuu, colDgvMST, colDgvKHMauSo, colDgvKHHoaDon, colDgvSoHoaDon, colDgvNgayLap, colDgvThongTinHD, colDgvTienChuaThue, colDgvTienThue, colDgvTongTien, colDgvRuiRo, colDgvPhanLoai });
            dgvMain.Dock = DockStyle.Fill;
            dgvMain.Location = new Point(3, 3);
            dgvMain.Name = "dgvMain";
            dgvMain.ReadOnly = true;
            dgvMain.RowHeadersVisible = false;
            dgvMain.Size = new Size(929, 368);
            dgvMain.TabIndex = 0;
            dgvMain.CellContentClick += dgvMain_CellContentClick;
            dgvMain.SelectionChanged += dgvMain_SelectionChanged;
            //
            // colDgvCheck
            //
            colDgvCheck.Frozen = true;
            colDgvCheck.HeaderText = "";
            colDgvCheck.Name = "colDgvCheck";
            colDgvCheck.Width = 36;
            colDgvCheck.MinimumWidth = 36;
            colDgvCheck.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            colDgvCheck.Resizable = DataGridViewTriState.False;
            colDgvCheck.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // colDgvSTT
            //
            colDgvSTT.Frozen = true;
            colDgvSTT.HeaderText = "STT";
            colDgvSTT.Name = "colDgvSTT";
            colDgvSTT.ReadOnly = true;
            colDgvSTT.Width = 40;
            // 
            // colDgvTraCuu
            // 
            colDgvTraCuu.HeaderText = "Tra cứu";
            colDgvTraCuu.Name = "colDgvTraCuu";
            colDgvTraCuu.ReadOnly = true;
            colDgvTraCuu.Text = "Tải";
            colDgvTraCuu.UseColumnTextForButtonValue = true;
            colDgvTraCuu.Width = 90;
            // 
            // colDgvMST
            // 
            colDgvMST.DataPropertyName = "Ma_so_thue";
            colDgvMST.HeaderText = "MST";
            colDgvMST.Name = "colDgvMST";
            colDgvMST.ReadOnly = true;
            // 
            // colDgvKHMauSo
            // 
            colDgvKHMauSo.DataPropertyName = "Ky_hieu_ma_so";
            colDgvKHMauSo.HeaderText = "Ký hiệu Mẫu số";
            colDgvKHMauSo.Name = "colDgvKHMauSo";
            colDgvKHMauSo.ReadOnly = true;
            colDgvKHMauSo.Width = 80;
            // 
            // colDgvKHHoaDon
            // 
            colDgvKHHoaDon.DataPropertyName = "Ky_hieu_hoa_don";
            colDgvKHHoaDon.HeaderText = "Ký hiệu HĐ";
            colDgvKHHoaDon.Name = "colDgvKHHoaDon";
            colDgvKHHoaDon.ReadOnly = true;
            colDgvKHHoaDon.Width = 80;
            // 
            // colDgvSoHoaDon
            // 
            colDgvSoHoaDon.DataPropertyName = "So_hoa_don";
            colDgvSoHoaDon.HeaderText = "Số HĐ";
            colDgvSoHoaDon.Name = "colDgvSoHoaDon";
            colDgvSoHoaDon.ReadOnly = true;
            colDgvSoHoaDon.Width = 80;
            // 
            // colDgvNgayLap
            // 
            colDgvNgayLap.DataPropertyName = "Ngay_lap";
            colDgvNgayLap.HeaderText = "Ngày lập";
            colDgvNgayLap.Name = "colDgvNgayLap";
            colDgvNgayLap.ReadOnly = true;
            // 
            // colDgvThongTinHD
            // 
            colDgvThongTinHD.DataPropertyName = "Thong_tin_hoa_don";
            colDgvThongTinHD.HeaderText = "Thông tin HĐ";
            colDgvThongTinHD.Name = "colDgvThongTinHD";
            colDgvThongTinHD.ReadOnly = true;
            colDgvThongTinHD.Width = 200;
            // 
            // colDgvTienChuaThue
            // 
            colDgvTienChuaThue.DataPropertyName = "Tong_tien_chua_thue";
            colDgvTienChuaThue.HeaderText = "Tiền chưa thuế";
            colDgvTienChuaThue.Name = "colDgvTienChuaThue";
            colDgvTienChuaThue.ReadOnly = true;
            colDgvTienChuaThue.Width = 120;
            // 
            // colDgvTienThue
            // 
            colDgvTienThue.DataPropertyName = "Tong_tien_thue";
            colDgvTienThue.HeaderText = "Tiền thuế";
            colDgvTienThue.Name = "colDgvTienThue";
            colDgvTienThue.ReadOnly = true;
            // 
            // colDgvTongTien
            // 
            colDgvTongTien.DataPropertyName = "Tong_tien_thanh_toan";
            colDgvTongTien.HeaderText = "Tổng tiền";
            colDgvTongTien.Name = "colDgvTongTien";
            colDgvTongTien.ReadOnly = true;
            colDgvTongTien.Width = 120;
            // 
            // tabChiTiet
            // 
            tabChiTiet.Controls.Add(dgvDetails);
            tabChiTiet.Location = new Point(4, 34);
            tabChiTiet.Name = "tabChiTiet";
            tabChiTiet.Padding = new Padding(3);
            tabChiTiet.Size = new Size(935, 374);
            tabChiTiet.TabIndex = 1;
            tabChiTiet.Text = "Chi tiết";
            tabChiTiet.UseVisualStyleBackColor = true;
            // 
            // dgvDetails
            // 
            dgvDetails.AllowUserToAddRows = false;
            dgvDetails.AllowUserToDeleteRows = false;
            dgvDetails.BackgroundColor = SystemColors.Window;
            dgvDetails.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvDetails.Dock = DockStyle.Fill;
            dgvDetails.Location = new Point(3, 3);
            dgvDetails.Name = "dgvDetails";
            dgvDetails.ReadOnly = true;
            dgvDetails.RowHeadersVisible = false;
            dgvDetails.Size = new Size(929, 368);
            dgvDetails.TabIndex = 0;
            // 
            // tabDkMua
            // 
            tabDkMua.Controls.Add(dgvMua);
            tabDkMua.Location = new Point(4, 34);
            tabDkMua.Name = "tabDkMua";
            tabDkMua.Size = new Size(935, 374);
            tabDkMua.TabIndex = 2;
            tabDkMua.Text = "Bk mua";
            tabDkMua.UseVisualStyleBackColor = true;
            // 
            // dgvMua
            // 
            dgvMua.AllowUserToAddRows = false;
            dgvMua.AllowUserToDeleteRows = false;
            dgvMua.BackgroundColor = SystemColors.Window;
            dgvMua.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvMua.Dock = DockStyle.Fill;
            dgvMua.Location = new Point(0, 0);
            dgvMua.Name = "dgvMua";
            dgvMua.ReadOnly = true;
            dgvMua.RowHeadersVisible = false;
            dgvMua.Size = new Size(935, 374);
            dgvMua.TabIndex = 0;
            // 
            // tabBKBan
            // 
            tabBKBan.Controls.Add(dgvBan);
            tabBKBan.Location = new Point(4, 34);
            tabBKBan.Name = "tabBKBan";
            tabBKBan.Size = new Size(935, 374);
            tabBKBan.TabIndex = 3;
            tabBKBan.Text = "BK bán";
            tabBKBan.UseVisualStyleBackColor = true;
            // 
            // dgvBan
            // 
            dgvBan.AllowUserToAddRows = false;
            dgvBan.AllowUserToDeleteRows = false;
            dgvBan.BackgroundColor = SystemColors.Window;
            dgvBan.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvBan.Dock = DockStyle.Fill;
            dgvBan.Location = new Point(0, 0);
            dgvBan.Name = "dgvBan";
            dgvBan.ReadOnly = true;
            dgvBan.RowHeadersVisible = false;
            dgvBan.Size = new Size(935, 374);
            dgvBan.TabIndex = 0;
            // 
            // tabVATNop
            // 
            tabVATNop.Controls.Add(dgvVatNop);
            tabVATNop.Location = new Point(4, 34);
            tabVATNop.Name = "tabVATNop";
            tabVATNop.Size = new Size(935, 374);
            tabVATNop.TabIndex = 5;
            tabVATNop.Text = "Bảng kê Thuế";
            tabVATNop.UseVisualStyleBackColor = true;
            // 
            // dgvVatNop
            // 
            dgvVatNop.AllowUserToAddRows = false;
            dgvVatNop.AllowUserToDeleteRows = false;
            dgvVatNop.BackgroundColor = SystemColors.Window;
            dgvVatNop.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvVatNop.Dock = DockStyle.Fill;
            dgvVatNop.Location = new Point(0, 0);
            dgvVatNop.Name = "dgvVatNop";
            dgvVatNop.ReadOnly = true;
            dgvVatNop.RowHeadersVisible = false;
            dgvVatNop.Size = new Size(935, 374);
            dgvVatNop.TabIndex = 0;
            // 
            // tabGiamThue
            // 
            tabGiamThue.Controls.Add(dgvGiamThue);
            tabGiamThue.Location = new Point(4, 34);
            tabGiamThue.Name = "tabGiamThue";
            tabGiamThue.Size = new Size(935, 374);
            tabGiamThue.TabIndex = 6;
            tabGiamThue.Text = "VAT nộp";
            tabGiamThue.UseVisualStyleBackColor = true;
            // 
            // dgvGiamThue
            // 
            dgvGiamThue.AllowUserToAddRows = false;
            dgvGiamThue.AllowUserToDeleteRows = false;
            dgvGiamThue.BackgroundColor = SystemColors.Window;
            dgvGiamThue.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvGiamThue.Dock = DockStyle.Fill;
            dgvGiamThue.Location = new Point(0, 0);
            dgvGiamThue.Name = "dgvGiamThue";
            dgvGiamThue.ReadOnly = true;
            dgvGiamThue.RowHeadersVisible = false;
            dgvGiamThue.Size = new Size(935, 374);
            dgvGiamThue.TabIndex = 0;
            // 
            // gbNguoiBan
            // 
            gbNguoiBan.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            gbNguoiBan.Controls.Add(txtKtraMaDoanhNghiep);
            gbNguoiBan.Controls.Add(btnKtraDNMuaLe);
            gbNguoiBan.Controls.Add(lblGhiChu);
            gbNguoiBan.Controls.Add(txtGhiChu);
            gbNguoiBan.Controls.Add(btnMoGhiChu);
            gbNguoiBan.Controls.Add(txtLocSoHD);
            gbNguoiBan.Controls.Add(txtLocNCC);
            gbNguoiBan.Controls.Add(cboLocLoai);
            gbNguoiBan.Controls.Add(chkChiCoGhiChu);
            gbNguoiBan.Controls.Add(btnRightSearch);
            gbNguoiBan.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            gbNguoiBan.Location = new Point(642, 10);
            gbNguoiBan.Name = "gbNguoiBan";
            gbNguoiBan.Size = new Size(290, 249);
            gbNguoiBan.TabIndex = 0;
            gbNguoiBan.TabStop = false;
            gbNguoiBan.Text = "Thông tin ng bán";
            // 
            // txtKtraMaDoanhNghiep
            // 
            txtKtraMaDoanhNghiep.BackColor = SystemColors.Window;
            txtKtraMaDoanhNghiep.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold | FontStyle.Italic, GraphicsUnit.Point, 0);
            txtKtraMaDoanhNghiep.ForeColor = Color.FromArgb(0, 117, 214);
            txtKtraMaDoanhNghiep.Location = new Point(15, 27);
            txtKtraMaDoanhNghiep.Name = "txtKtraMaDoanhNghiep";
            txtKtraMaDoanhNghiep.PlaceholderText = "Nhập mã doanh nghiệp";
            txtKtraMaDoanhNghiep.Size = new Size(260, 24);
            txtKtraMaDoanhNghiep.TabIndex = 7;
            // 
            // btnKtraDNMuaLe
            // 
            btnKtraDNMuaLe.BackColor = Color.LightGray;
            btnKtraDNMuaLe.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnKtraDNMuaLe.Location = new Point(14, 58);
            btnKtraDNMuaLe.Name = "btnKtraDNMuaLe";
            btnKtraDNMuaLe.Size = new Size(260, 30);
            btnKtraDNMuaLe.TabIndex = 0;
            btnKtraDNMuaLe.Text = "Ktra DN Mua Lẻ";
            btnKtraDNMuaLe.UseVisualStyleBackColor = false;
            btnKtraDNMuaLe.Click += btnKtraDNMuaLe_Click;
            // 
            // lblGhiChu
            // 
            lblGhiChu.AutoSize = true;
            lblGhiChu.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            lblGhiChu.Location = new Point(14, 91);
            lblGhiChu.Name = "lblGhiChu";
            lblGhiChu.Size = new Size(102, 15);
            lblGhiChu.TabIndex = 1;
            lblGhiChu.Text = "Thông tin ghi chú";
            // 
            // txtGhiChu
            // 
            txtGhiChu.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            txtGhiChu.Location = new Point(14, 109);
            txtGhiChu.Multiline = true;
            txtGhiChu.Name = "txtGhiChu";
            txtGhiChu.PlaceholderText = "Nhập ghi chú";
            txtGhiChu.Size = new Size(210, 47);
            txtGhiChu.TabIndex = 2;
            // 
            // btnMoGhiChu
            // 
            btnMoGhiChu.BackColor = Color.LightGray;
            btnMoGhiChu.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnMoGhiChu.Location = new Point(230, 109);
            btnMoGhiChu.Name = "btnMoGhiChu";
            btnMoGhiChu.Size = new Size(54, 50);
            btnMoGhiChu.TabIndex = 3;
            btnMoGhiChu.Text = "Ghi chú";
            btnMoGhiChu.TextImageRelation = TextImageRelation.TextBeforeImage;
            btnMoGhiChu.UseVisualStyleBackColor = false;
            btnMoGhiChu.Click += btnMoGhiChu_Click;
            // 
            // txtLocSoHD
            //
            txtLocSoHD.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            txtLocSoHD.Location = new Point(14, 165);
            txtLocSoHD.Name = "txtLocSoHD";
            txtLocSoHD.PlaceholderText = "Số HĐ";
            txtLocSoHD.Size = new Size(80, 23);
            txtLocSoHD.TabIndex = 4;
            //
            // txtLocNCC
            //
            txtLocNCC.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            txtLocNCC.Location = new Point(100, 165);
            txtLocNCC.Name = "txtLocNCC";
            txtLocNCC.PlaceholderText = "NCC (tên/MST)";
            txtLocNCC.Size = new Size(174, 23);
            txtLocNCC.TabIndex = 5;
            //
            // cboLocLoai
            //
            cboLocLoai.DropDownStyle = ComboBoxStyle.DropDownList;
            cboLocLoai.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            cboLocLoai.Items.AddRange(new object[] { "Tất cả", "Mua vào", "Bán ra" });
            cboLocLoai.Location = new Point(14, 193);
            cboLocLoai.Name = "cboLocLoai";
            cboLocLoai.SelectedIndex = 0;
            cboLocLoai.Size = new Size(95, 23);
            cboLocLoai.TabIndex = 8;
            //
            // chkChiCoGhiChu
            //
            chkChiCoGhiChu.AutoSize = true;
            chkChiCoGhiChu.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            chkChiCoGhiChu.Location = new Point(118, 195);
            chkChiCoGhiChu.Name = "chkChiCoGhiChu";
            chkChiCoGhiChu.Size = new Size(120, 19);
            chkChiCoGhiChu.TabIndex = 9;
            chkChiCoGhiChu.Text = "Chỉ HĐ có ghi chú";
            chkChiCoGhiChu.UseVisualStyleBackColor = true;
            //
            // btnRightSearch
            // 
            btnRightSearch.BackColor = Color.LightGray;
            btnRightSearch.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnRightSearch.Location = new Point(14, 219);
            btnRightSearch.Name = "btnRightSearch";
            btnRightSearch.Size = new Size(260, 27);
            btnRightSearch.TabIndex = 6;
            btnRightSearch.Text = "Lọc";
            btnRightSearch.UseVisualStyleBackColor = false;
            btnRightSearch.Click += btnRightSearch_Click;
            // 
            // downloadProgressBar
            // 
            downloadProgressBar.Location = new Point(54, 443);
            downloadProgressBar.Name = "downloadProgressBar";
            downloadProgressBar.Size = new Size(350, 23);
            downloadProgressBar.TabIndex = 27;
            downloadProgressBar.Visible = false;
            // 
            // lblDownloadStatus
            // 
            lblDownloadStatus.AutoSize = true;
            lblDownloadStatus.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            lblDownloadStatus.Location = new Point(54, 469);
            lblDownloadStatus.Name = "lblDownloadStatus";
            lblDownloadStatus.Size = new Size(80, 15);
            lblDownloadStatus.TabIndex = 28;
            lblDownloadStatus.Text = "Đang tải 0/0...";
            lblDownloadStatus.Visible = false;
            // 
            // colDgvLoaiHD
            // 
            colDgvLoaiHD.Name = "colDgvLoaiHD";
            //
            // colDgvRuiRo (cột không bind: nhãn và màu tính trong CellFormatting)
            //
            colDgvRuiRo.HeaderText = "Rủi ro NCC";
            colDgvRuiRo.Name = "colDgvRuiRo";
            colDgvRuiRo.ReadOnly = true;
            colDgvRuiRo.SortMode = DataGridViewColumnSortMode.NotSortable;
            colDgvRuiRo.Width = 130;
            //
            // colDgvPhanLoai (cột không bind, đặt cuối lưới: nhãn tính trong CellFormatting)
            //
            colDgvPhanLoai.HeaderText = "Phân loại";
            colDgvPhanLoai.Name = "colDgvPhanLoai";
            colDgvPhanLoai.ReadOnly = true;
            colDgvPhanLoai.SortMode = DataGridViewColumnSortMode.NotSortable;
            colDgvPhanLoai.Width = 170;
            //
            // btnKhoHoaDon
            //
            btnKhoHoaDon.BackColor = SystemColors.GradientActiveCaption;
            btnKhoHoaDon.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnKhoHoaDon.Location = new Point(860, 1);
            btnKhoHoaDon.Name = "btnKhoHoaDon";
            btnKhoHoaDon.Size = new Size(115, 24);
            btnKhoHoaDon.TabIndex = 43;
            btnKhoHoaDon.Text = "Kho hóa đơn";
            btnKhoHoaDon.UseVisualStyleBackColor = false;
            btnKhoHoaDon.Click += btnKhoHoaDon_Click;
            //
            // btnKiemTraNCC
            //
            btnKiemTraNCC.BackColor = SystemColors.GradientActiveCaption;
            btnKiemTraNCC.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnKiemTraNCC.Location = new Point(302, 220);
            btnKiemTraNCC.Name = "btnKiemTraNCC";
            btnKiemTraNCC.Size = new Size(140, 30);
            btnKiemTraNCC.TabIndex = 42;
            btnKiemTraNCC.Text = "Kiểm tra NCC";
            btnKiemTraNCC.UseVisualStyleBackColor = false;
            btnKiemTraNCC.Click += btnKiemTraNCC_Click;
            //
            // btnKeKhai
            //
            btnKeKhai.BackColor = SystemColors.GradientActiveCaption;
            btnKeKhai.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnKeKhai.Location = new Point(448, 220);
            btnKeKhai.Name = "btnKeKhai";
            btnKeKhai.Size = new Size(140, 30);
            btnKeKhai.TabIndex = 44;
            btnKeKhai.Text = "Lập tờ khai / Kế toán";
            btnKeKhai.UseVisualStyleBackColor = false;
            btnKeKhai.Click += btnKeKhai_Click;
            // 
            // lblVersion
            // 
            lblVersion.AutoSize = true;
            lblVersion.Font = new Font("Segoe UI", 12F, FontStyle.Italic, GraphicsUnit.Point, 0);
            lblVersion.ForeColor = Color.FromArgb(0, 117, 214);
            lblVersion.Location = new Point(10, 5);
            lblVersion.Name = "lblVersion";
            lblVersion.Size = new Size(286, 21);
            lblVersion.TabIndex = 17;
            lblVersion.Text = "Phiên bản dùng thử trong vòng 1 tháng";
            // 
            // lblStatusMessage
            // 
            lblStatusMessage.Font = new Font("Segoe UI", 9.75F, FontStyle.Regular, GraphicsUnit.Point, 0);
            lblStatusMessage.AutoEllipsis = true;
            lblStatusMessage.Location = new Point(300, 5);
            lblStatusMessage.Name = "lblStatusMessage";
            lblStatusMessage.Size = new Size(555, 21);
            lblStatusMessage.TabIndex = 30;
            lblStatusMessage.Text = "Status message here";
            lblStatusMessage.TextAlign = ContentAlignment.MiddleCenter;
            lblStatusMessage.Visible = false;
            // 
            // statusTimer
            // 
            statusTimer.Interval = 2000;
            statusTimer.Tick += statusTimer_Tick;
            // 
            // statusBar
            // 
            statusBar.BackColor = Color.FromArgb(243, 244, 246);
            statusBar.Font = new Font("Segoe UI", 9F);
            statusBar.Items.AddRange(new ToolStripItem[] { lblStatusInvoices, lblStatusUser, lblLogout, lblStatusLicense });
            statusBar.Location = new Point(0, 664);
            statusBar.Name = "statusBar";
            statusBar.Size = new Size(984, 22);
            statusBar.SizingGrip = true;
            statusBar.TabIndex = 18;
            // 
            // lblStatusInvoices
            // 
            lblStatusInvoices.ForeColor = Color.FromArgb(55, 65, 81);
            lblStatusInvoices.Name = "lblStatusInvoices";
            lblStatusInvoices.Spring = true;
            lblStatusInvoices.Text = "Chưa có dữ liệu";
            lblStatusInvoices.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // lblStatusUser
            // 
            lblStatusUser.ForeColor = Color.FromArgb(55, 65, 81);
            lblStatusUser.Name = "lblStatusUser";
            //
            // lblLogout
            //
            lblLogout.IsLink = true;
            lblLogout.Name = "lblLogout";
            lblLogout.Text = "Đăng xuất";
            lblLogout.Visible = false;
            lblLogout.Click += lblLogout_Click;
            //
            // lblStatusLicense
            // 
            lblStatusLicense.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblStatusLicense.Name = "lblStatusLicense";
            // 
            // Form1
            // 
            BackColor = Color.White;
            ClientSize = new Size(984, 686);
            Controls.Add(statusBar);
            Controls.Add(btnKhoHoaDon);
            Controls.Add(lblStatusMessage);
            Controls.Add(lblVersion);
            Controls.Add(panelSearch);
            Controls.Add(panelLogin);
            FormBorderStyle = FormBorderStyle.Sizable;
            Name = "Form1";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "E-Tax Invoice Downloader";
            Load += Form1_Load;
            statusBar.ResumeLayout(false);
            statusBar.PerformLayout();
            panelLogin.ResumeLayout(false);
            panelLogin.PerformLayout();
            panelActivation.ResumeLayout(false);
            panelActivation.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)picCaptcha).EndInit();
            panelSearch.ResumeLayout(false);
            panelSearch.PerformLayout();
            mainSplitContainer.Panel1.ResumeLayout(false);
            mainSplitContainer.Panel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)mainSplitContainer).EndInit();
            mainSplitContainer.ResumeLayout(false);
            gbInvoiceType.ResumeLayout(false);
            gbInvoiceType.PerformLayout();
            tabControlMain.ResumeLayout(false);
            tabTongHop.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgvMain).EndInit();
            tabChiTiet.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgvDetails).EndInit();
            tabDkMua.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgvMua).EndInit();
            tabBKBan.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgvBan).EndInit();
            tabVATNop.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgvVatNop).EndInit();
            tabGiamThue.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgvGiamThue).EndInit();
            gbNguoiBan.ResumeLayout(false);
            gbNguoiBan.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        private Panel panelActivation;
        private TextBox txtActivationKey;
        private Label label5;
        private Label label6;
        private Button btnActivate;
        private Label lblMachineId;
        private TextBox txtMachineId;
        private Button btnCopyMachineId;
        private Panel panel1;
        private Panel panel2;
        private Panel panel3;
        private Panel panel4;
        private Label lblLoginTitle;
        private Label lblLoginSubtitle;
        private Label label1;
        private Label label2;
        private DateTimePicker dtpToDate;
        private DateTimePicker dtpFromDate;
        private Label lblPeriod;
        private ComboBox cbPeriodKind;
        private ComboBox cbPeriodNumber;
        private NumericUpDown nudPeriodYear;
        private System.Windows.Forms.ProgressBar downloadProgressBar;
        private System.Windows.Forms.Label lblDownloadStatus;
        private GroupBox gbInvoiceType;
        private RadioButton rbBought;
        private RadioButton rbSold;
        private System.Windows.Forms.Label lblStatusMessage;
        private System.Windows.Forms.Timer statusTimer;


        private System.Windows.Forms.SplitContainer mainSplitContainer;
        private System.Windows.Forms.RadioButton rbAllInvoices;
        private System.Windows.Forms.Button btnLeftSearch;
        private System.Windows.Forms.Button btnExportChiTiet;
        private System.Windows.Forms.Button btnExportDS;
        private System.Windows.Forms.Button btnExportBangKeMua;
        private System.Windows.Forms.Button btnExportBangKeBan;
        private System.Windows.Forms.GroupBox gbNguoiBan;
        private System.Windows.Forms.Button btnKtraDNMuaLe;
        private System.Windows.Forms.Label lblGhiChu;
        private System.Windows.Forms.TextBox txtGhiChu;
        private System.Windows.Forms.Button btnMoGhiChu;
        private System.Windows.Forms.TextBox txtLocSoHD;
        private System.Windows.Forms.TextBox txtLocNCC;
        private System.Windows.Forms.ComboBox cboLocLoai;
        private System.Windows.Forms.CheckBox chkChiCoGhiChu;
        private System.Windows.Forms.Button btnRightSearch;
        private System.Windows.Forms.Button btnXemHD;
        private System.Windows.Forms.Button btnCnKoPdf;
        private System.Windows.Forms.Button btnGopPdf;
        private System.Windows.Forms.Button btnTaiHDGoc;
        private TabControl tabControlMain;
        private TabPage tabTongHop;
        private DataGridView dgvMain;
        private TabPage tabChiTiet;
        private TabPage tabDkMua;
        private TabPage tabBKBan;
        private TabPage tabVATNop;
        private TabPage tabGiamThue;

        private TextBox txtKtraMaDoanhNghiep;
        private StatusStrip statusBar;
        private ToolStripStatusLabel lblStatusInvoices;
        private ToolStripStatusLabel lblStatusUser;
        private ToolStripStatusLabel lblLogout;
        private ToolStripStatusLabel lblStatusLicense;
    }
}