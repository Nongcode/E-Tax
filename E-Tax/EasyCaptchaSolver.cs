using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace E_Tax
{
    /// <summary>
    /// Đọc mã CAPTCHA PNG của cổng EasyInvoice ngay trên máy, không gửi ảnh đi đâu.
    /// Mã luôn là 4 chữ số màu trắng (2 kiểu font: có chân cao 16px, không chân cao 18px) trên nền xám chuyển màu,
    /// nét nhiễu là đường xám mảnh (độ sáng ≤ ~170). Lấy các cột có điểm sáng ≥ 200 để tách 4 chữ số,
    /// thu mỗi chữ về lưới 10×14 rồi so với mẫu trung bình gần nhất. Không chắc thì trả null để người dùng tự gõ.
    /// </summary>
    internal static class EasyCaptchaSolver
    {
        private const int GW = 10, GH = 14, Digits = 4;
        private const double TextLevel = 200, NoiseLevel = 170, MaxDistance = 30;

        // Lập từ 80 ảnh captcha thật (2026-12-10), mỗi ảnh đã đối chiếu bằng mắt; mỗi ký tự hex = độ đậm 0–15 của một ô
        private static readonly (char Digit, string Grid)[] Templates =
        {
            ('0', "0009ff600002d6006b2009b0000c904f300008f18f100003f5bf000001f8cf000000fccf000000fcbf000002f98f100003f52f500008e109a0000c9002c4006d20000cff7000"), // cao 16px, 12 mẫu
            ('0', "02aeffb31018dbaacb405d51002b90ba000008d1e9000006d2e9000005c6e8000004c7e8000004c7e8000005c5e9000006d2ba000008d15d51002c9118dbaacb4002aeffb310"), // cao 18px, 14 mẫu
            ('1', "0009ee900099adee90000008be900000069e900000069e900000069e900000069e90000007ae900000069e900000069e900000069e900000069e90000008bfa0009bffffffee"), // cao 16px, 13 mẫu
            ('1', "0002be10003559fe1000affffe10000000de10000000de10000000de10000000de10000000de10000000de10000000de10000000de10000000de10006aaaefaaa59ffffffff7"), // cao 18px, 17 mẫu
            ('2', "006fff60000aaaaafd20380001bf802000001ec00000000ea00000000f300000006900000000c00000001700000001410000000520000000620000050adaaaaaa3ffffffffc0"), // cao 16px, 11 mẫu
            ('2', "37effeb4109ebaabdb405410015da10000001ad10000001ab10000003d800000028c5000002bd40000019d70000039f4000003de1000007da3000000eebaaaaaa5effffffff8"), // cao 18px, 17 mẫu
            ('3', "004cffa100069aaacd901100005de000000028b000000037300000147200000afffa00000004dff000000029f700000005e800000004c400000004c18a300037406ffffc4000"), // cao 16px, 10 mẫu
            ('3', "16bffff9502fdaaaade325300005cb00000000ac00000017c400039ab8500004dffc4000000007d5000000009e000000008f000000009f84100015c9cebaaabeb148efffe830"), // cao 18px, 15 mẫu
            ('4', "0000009900000006f90000003af900000071f900000620f900004300f900006000f900080000f900410000f900a55555fb54555555fb54000000fa00000000fa00000000f900"), // cao 16px, 18 mẫu
            ('4', "000002db10000018fb1000005cab100000e47b10003e606b1002b6006b1017b1006b108b20006b10da55559c65dffffffffe0000006b100000007b100000006b100000006b10"), // cao 18px, 28 mẫu
            ('5', "0004cffffe0017aaaaa1005300000001ab84000009dfec83000455bee9400000017ff000000016f9000000027c000000012b000000025400000003814a400024300efffd6000"), // cao 16px, 24 mẫu
            ('5', "0dffffffff0ddaaaaaaa0d900000000d900000000d900000000ddaaaa4000dfffffca000000017dd000000009f000000006f000000008f32000014cb9caaaabeb23bffffe830"), // cao 18px, 12 mẫu
            ('6', "0000009ff200039b9000003ba1000001d90000000ad20000001f80aaa6009ff7007fc0ce000009f2cc000001fabd000000eb4f000000e81d600001e204d4000b50000effc000"), // cao 16px, 16 mẫu
            ('6', "0035dfff5001aeaaaa3029d80000005f50000000bb10000000d917aa9300fdaefffb50fb20002be2e8000004c7e9000001bbda000001b97d61001ae117ebaabd70027dffc510"), // cao 18px, 14 mẫu
            ('7', "9ffffffffc9aaaaaacf410000005d000000027800000004820000000470000000371000000048000000035500000007710000001770000000553000000084000000017300000"), // cao 16px, 19 mẫu
            ('7', "effffffff99aaaaaaad900000004c40000000ad00000004c50000003b710000006d40000000d900000005c40000003f600000009e00000006d40000002cb00000015e6000000"), // cao 18px, 9 mẫu
            ('8', "00afffa0006b40003990e2100016d1e7200027c0bda30049403deb876300006dfb1000007adfd7005b4003bda0e520003bf3f2100004d7f7200004d39d7200389000afffa000"), // cao 16px, 25 mẫu
            ('8', "13bfffc5203bcaaace70bc20002bd0da000008e0bc300009c03bca604c6014cfda95107c3009be80c900003ce2d7000006d9e8000004caec30002ae17ecaaace7014cfffc510"), // cao 18px, 8 mẫu
            ('9', "000fffc0000690006d402e000009d1ac000001f5cc000000e9ce000000eb6f600000f90cf2000cf6006aaa8be00000002e90000001c91000001bb2000009b630006ff7000000"), // cao 16px, 28 mẫu
            ('9', "015effd30016eaaacc205d70002aa27c300004e5ac200003d78d400002c96ea00007e904cfffdbe8003aaa64d600000005d40000000c920110039d3004aaadf30005eff85000"), // cao 18px, 10 mẫu
        };

        private static readonly (char Digit, double[] Grid)[] Parsed =
            Templates.Select(t => (t.Digit, t.Grid.Select(h => Convert.ToInt32(h.ToString(), 16) / 15.0).ToArray())).ToArray();

        /// <summary>Đọc mã từ ảnh PNG; null nếu không tách được đúng 4 chữ số hoặc có chữ không giống mẫu nào.</summary>
        public static string? Solve(byte[]? png)
        {
            if (png == null || png.Length == 0) return null;
            try
            {
                using var ms = new MemoryStream(png);
                using var bmp = new Bitmap(ms);
                return Solve(ReadLuma(bmp, out int w, out int h), w, h);
            }
            catch (Exception ex) when (ex is ArgumentException or ExternalException or OutOfMemoryException) { return null; }
        }

        /// <summary>Đọc mã từ data URL "data:image/png;base64,…" (dạng app gửi lên giao diện).</summary>
        public static string? SolveDataUrl(string? dataUrl)
        {
            int comma = dataUrl?.IndexOf(',') ?? -1;
            if (comma < 0) return null;
            try { return Solve(Convert.FromBase64String(dataUrl![(comma + 1)..])); }
            catch (FormatException) { return null; }
        }

        private static double[,] ReadLuma(Bitmap bmp, out int w, out int h)
        {
            w = bmp.Width; h = bmp.Height;
            var luma = new double[w, h];
            var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                var row = new byte[w * 4];
                for (int y = 0; y < h; y++)
                {
                    Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, row.Length);
                    for (int x = 0; x < w; x++)
                        luma[x, y] = (row[x * 4] + row[x * 4 + 1] + row[x * 4 + 2]) / 3.0; // B, G, R
                }
            }
            finally { bmp.UnlockBits(data); }
            return luma;
        }

        private static string? Solve(double[,] luma, int w, int h)
        {
            var segs = Segments(luma, w, h);
            if (segs == null) return null;
            var sb = new System.Text.StringBuilder(Digits);
            foreach (var (a, b) in segs)
            {
                var grid = Grid(luma, a, b, h);
                if (grid == null) return null;
                double best = double.MaxValue; char digit = '?';
                foreach (var (d, t) in Parsed)
                {
                    double s = 0;
                    for (int i = 0; i < t.Length; i++) s += (grid[i] - t[i]) * (grid[i] - t[i]);
                    if (s < best) { best = s; digit = d; }
                }
                if (best > MaxDistance) return null;
                sb.Append(digit);
            }
            return sb.ToString();
        }

        private static double Ink(double[,] luma, int x, int y) =>
            Math.Clamp((luma[x, y] - NoiseLevel) / (255 - NoiseLevel), 0, 1);

        /// <summary>Tách các cột có chữ thành đúng 4 đoạn (gộp đoạn sát nhau, chẻ đoạn rộng nhất nếu thiếu).</summary>
        internal static List<(int A, int B)>? Segments(double[,] luma, int w, int h)
        {
            int Bright(int x0, int x1)
            {
                int n = 0;
                for (int x = x0; x <= x1; x++) for (int y = 0; y < h; y++) if (luma[x, y] >= TextLevel) n++;
                return n;
            }

            var segs = new List<(int A, int B)>();
            int start = -1;
            for (int x = 0; x <= w; x++)
            {
                bool on = x < w && Bright(x, x) > 0;
                if (on && start < 0) start = x;
                if (!on && start >= 0) { segs.Add((start, x - 1)); start = -1; }
            }
            segs.RemoveAll(s => Bright(s.A, s.B) < 4); // đốm lẻ

            while (segs.Count > Digits)
            {
                int i = Enumerable.Range(0, segs.Count - 1).MinBy(k => segs[k + 1].A - segs[k].B);
                segs[i] = (segs[i].A, segs[i + 1].B);
                segs.RemoveAt(i + 1);
            }
            while (segs.Count is > 0 and < Digits)
            {
                int i = Enumerable.Range(0, segs.Count).MaxBy(k => segs[k].B - segs[k].A);
                var (a, b) = segs[i];
                if (b - a < 6) break;
                int cut = Enumerable.Range(a + 3, b - 2 - (a + 3)).MinBy(x =>
                {
                    double s = 0;
                    for (int y = 0; y < h; y++) s += Ink(luma, x, y);
                    return s;
                });
                segs[i] = (a, cut - 1);
                segs.Insert(i + 1, (cut + 1, b));
            }
            return segs.Count == Digits ? segs : null;
        }

        private static double[]? Grid(double[,] luma, int a, int b, int h)
        {
            int top = -1, bottom = -1;
            for (int y = 0; y < h; y++)
            {
                bool any = false;
                for (int x = a; x <= b && !any; x++) any = luma[x, y] >= TextLevel;
                if (!any) continue;
                if (top < 0) top = y;
                bottom = y;
            }
            if (top < 0) return null;
            double cw = b - a + 1, ch = bottom - top + 1;
            var v = new double[GW * GH];
            for (int gy = 0; gy < GH; gy++)
            for (int gx = 0; gx < GW; gx++)
            {
                double x0 = a + gx * cw / GW, x1 = a + (gx + 1) * cw / GW;
                double y0 = top + gy * ch / GH, y1 = top + (gy + 1) * ch / GH;
                double acc = 0;
                for (int sy = 0; sy < 3; sy++)
                for (int sx = 0; sx < 3; sx++)
                {
                    int x = Math.Min((int)(x0 + (sx + .5) * (x1 - x0) / 3), b);
                    int y = Math.Min((int)(y0 + (sy + .5) * (y1 - y0) / 3), bottom);
                    acc += Ink(luma, x, y);
                }
                v[gy * GW + gx] = acc / 9;
            }
            return v;
        }
    }
}
