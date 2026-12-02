using System.Drawing;
using System.Windows.Forms;

namespace E_Tax
{
    /// <summary>Lựa chọn của hộp "Đồng bộ": lấy chi tiết dòng hàng hóa, lấy file gốc XML/PDF, chỉ lấy HĐ chưa có trong máy.</summary>
    public sealed record SyncOptions(bool Details, bool Files, bool OnlyMissing);

    /// <summary>
    /// Hộp "Đồng bộ từ hoadondientu": chọn phần nào lấy từ cổng thuế. Danh sách HĐ luôn lấy (tick + khóa).
    /// "Chỉ lấy HĐ chưa có trong máy" chỉ có nghĩa khi lấy chi tiết hoặc file, nên khóa khi cả hai đều tắt.
    /// Kết quả đọc ở <see cref="Result"/> khi DialogResult = OK.
    /// </summary>
    public sealed class SyncDialog : Form
    {
        private readonly CheckBox _list = new() { Name = "chkSyncList", Text = "Danh sách hóa đơn (luôn lấy)", Checked = true, Enabled = false, AutoSize = true };
        private readonly CheckBox _details = new() { Name = "chkSyncDetails", Text = "Chi tiết dòng hàng hóa", AutoSize = true };
        private readonly CheckBox _files = new() { Name = "chkSyncFiles", Text = "File gốc XML/PDF", AutoSize = true };
        private readonly CheckBox _onlyMissing = new() { Name = "chkSyncOnlyMissing", Text = "Chỉ lấy HĐ chưa có trong máy", AutoSize = true };

        public SyncDialog(string rangeText, SyncOptions initial)
        {
            Text = "Đồng bộ";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(460, 290);
            Font = UiTheme.BaseFont;
            BackColor = UiTheme.Surface;

            var header = new Label
            {
                Name = "lblSyncHeader",
                Text = "Đồng bộ từ hoadondientu — " + rangeText,
                Dock = DockStyle.Top,
                Height = 40,
                Padding = new Padding(16, 14, 16, 0),
                Font = UiTheme.BoldFont
            };

            _details.Checked = initial.Details;
            _files.Checked = initial.Files;
            _onlyMissing.Checked = initial.OnlyMissing;

            var body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                Padding = new Padding(16, 8, 16, 0)
            };
            body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            body.Controls.Add(_list);
            body.Controls.Add(_details);
            body.Controls.Add(Hint("Cần để xem dòng hàng hóa, xuất Excel chi tiết khi không có mạng hoặc cổng thuế lỗi."));
            body.Controls.Add(_files);
            body.Controls.Add(Hint("Cần để xem/in PDF và gộp PDF khi không có mạng hoặc cổng thuế lỗi."));
            body.Controls.Add(_onlyMissing);
            body.Controls.Add(Hint("Chỉ áp dụng cho chi tiết và file gốc; danh sách luôn lấy lại để cập nhật trạng thái HĐ."));

            var start = new Button { Name = "btnSyncStart", Text = "Bắt đầu", Size = new Size(96, 32), DialogResult = DialogResult.OK };
            var cancel = new Button { Name = "btnSyncCancel", Text = "Hủy", Size = new Size(80, 32), DialogResult = DialogResult.Cancel };
            var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8, 10, 8, 0) };
            footer.Controls.AddRange(new Control[] { start, cancel });

            Controls.Add(body);
            Controls.Add(header);
            Controls.Add(footer);
            AcceptButton = start;
            CancelButton = cancel;

            _details.CheckedChanged += (_, _) => UpdateOnlyMissing();
            _files.CheckedChanged += (_, _) => UpdateOnlyMissing();

            UiTheme.ApplyTo(this);
            UpdateOnlyMissing();
        }

        /// <summary>Lựa chọn hiện tại trong hộp thoại.</summary>
        public SyncOptions Result => new(_details.Checked, _files.Checked, _onlyMissing.Checked);

        private void UpdateOnlyMissing() => _onlyMissing.Enabled = _details.Checked || _files.Checked;

        private static Label Hint(string text) => new()
        {
            Text = text,
            AutoSize = true,
            MaximumSize = new Size(410, 0),
            ForeColor = UiTheme.MutedText,
            Font = UiTheme.SmallFont,
            Margin = new Padding(22, 0, 0, 8)
        };
    }
}
