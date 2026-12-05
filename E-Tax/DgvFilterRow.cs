using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace E_Tax
{
    /// <summary>
    /// Filter row overlay đặt ngay dưới header cột của DataGridView.
    /// Tự add vào grid.Controls và mở rộng ColumnHeadersHeight; không cần parent bên ngoài add thêm.
    /// </summary>
    internal sealed class DgvFilterRow : Panel
    {
        private readonly DataGridView _grid;
        private readonly Dictionary<string, TextBox> _boxes = new(StringComparer.Ordinal);
        private readonly int _normalHeaderH;

        private const int FilterH = 30;
        private static readonly Color BorderColor = Color.FromArgb(0xD0, 0xD5, 0xDD);

        public event EventHandler? FilterChanged;

        /// <param name="grid">DataGridView cần gắn filter row.</param>
        /// <param name="filterableColumns">Tên cột (Name property) cần có ô lọc.</param>
        public DgvFilterRow(DataGridView grid, IEnumerable<string> filterableColumns)
        {
            _grid = grid;
            _normalHeaderH = grid.ColumnHeadersHeight;

            // Mở rộng header để dành chỗ cho filter row (data rows vẫn bắt đầu sau extended header)
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = _normalHeaderH + FilterH;

            Height = FilterH;
            Dock = DockStyle.None;
            Padding = new Padding(0);
            BackColor = Color.FromArgb(0xF7, 0xF8, 0xFA);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);

            foreach (string colName in filterableColumns)
            {
                string placeholder = grid.Columns.Contains(colName)
                    ? (grid.Columns[colName].HeaderText ?? colName)
                    : colName;
                var tb = new TextBox
                {
                    Name = "filter_" + colName,
                    PlaceholderText = placeholder,
                    Font = new Font(grid.Font.FontFamily, 8.5f),
                    BorderStyle = BorderStyle.None,
                    BackColor = Color.White,
                    AutoSize = false,
                    Height = 20,
                };
                tb.TextChanged += (_, _) => FilterChanged?.Invoke(this, EventArgs.Empty);
                _boxes[colName] = tb;
                Controls.Add(tb);
            }

            // Tự add vào grid.Controls — nằm ngay dưới column headers, trên data rows
            grid.Controls.Add(this);
            BringToFront();

            grid.ColumnWidthChanged += (_, _) => UpdateLayout();
            grid.Scroll += (_, e) => { if (e.ScrollOrientation == ScrollOrientation.HorizontalScroll) UpdateLayout(); };
            grid.ColumnDisplayIndexChanged += (_, _) => UpdateLayout();
            grid.ColumnStateChanged += (_, _) => UpdateLayout();
            grid.SizeChanged += (_, _) => UpdateLayout();
        }

        /// <summary>Lấy giá trị filter hiện tại (cột-tên → text, bỏ qua trống).</summary>
        public Dictionary<string, string> GetFilters()
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (col, tb) in _boxes)
            {
                string v = tb.Text.Trim();
                if (v.Length > 0) result[col] = v;
            }
            return result;
        }

        public void ClearAll()
        {
            foreach (var tb in _boxes.Values)
                tb.Clear();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            UpdateLayout();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(BorderColor, 1f);
            foreach (var tb in _boxes.Values)
            {
                if (!tb.Visible) continue;
                var r = new Rectangle(tb.Left - 1, tb.Top - 2, tb.Width + 1, tb.Height + 3);
                DrawRoundRect(g, pen, r, 4);
            }
        }

        private static void DrawRoundRect(Graphics g, Pen pen, Rectangle r, int radius)
        {
            int d = radius * 2;
            using var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            g.DrawPath(pen, path);
        }

        private void UpdateLayout()
        {
            if (_grid.IsDisposed) return;

            // Vị trí trong grid: ngay dưới phần header gốc, trước data rows
            Location = new Point(0, _normalHeaderH);
            Width = _grid.ClientSize.Width;

            SuspendLayout();
            try
            {
                foreach (var (colName, tb) in _boxes)
                {
                    if (!_grid.Columns.Contains(colName) || !_grid.Columns[colName].Visible)
                    {
                        tb.Visible = false;
                        continue;
                    }
                    int colIdx = _grid.Columns[colName].Index;
                    // Coordinate relative to grid client area (parent = grid)
                    Rectangle rect = _grid.GetColumnDisplayRectangle(colIdx, true);
                    if (rect.Width < 14)
                    {
                        tb.Visible = false;
                        continue;
                    }
                    int x = rect.X + 4;
                    int w = rect.Width - 8;
                    int tbH = FilterH - 8;
                    int y = (FilterH - tbH) / 2;
                    tb.SetBounds(x, y, w, tbH);
                    tb.Visible = true;
                }
            }
            finally
            {
                ResumeLayout(false);
                Invalidate();
            }
        }
    }
}
