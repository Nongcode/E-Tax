using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace E_Tax
{
    /// <summary>
    /// Đọc mã captcha SVG của cổng thuế ngay trên máy, không gửi ảnh đi đâu.
    /// Mỗi ký tự là một &lt;path fill&gt; vẽ bằng cùng một font: chuỗi lệnh vẽ (M/L/Q/Z…) của một ký tự luôn giống nhau,
    /// chỉ toạ độ bị xê dịch. Băm chuỗi lệnh đó rồi tra bảng; các đường nhiễu (fill="none") bị bỏ qua.
    /// Gặp ký tự chưa biết thì trả null để người dùng tự gõ; đăng nhập đúng thì <see cref="Learn"/> ghi thêm ký tự mới.
    /// </summary>
    internal static class GdtCaptchaSolver
    {
        // Lập từ 27 ảnh captcha thật (2026-12-07), mỗi ký tự đã đối chiếu bằng mắt
        private static readonly Dictionary<string, char> BuiltIn = new()
        {
            ["ec14083f83f583be"] = '2',
            ["4f306dd3fdd851d9"] = '3',
            ["74d684273d272e15"] = '4',
            ["0e0a76111c99d1d8"] = '5',
            ["fa80057a623f5219"] = '6',
            ["c99ed5e112ae7277"] = '7',
            ["75e7f23d8f0a5a7f"] = '8',
            ["2313913c46c3cd8d"] = '9',
            ["30916dd828676ba3"] = 'A',
            ["39caafdbc59865b0"] = 'B',
            ["7c99d4a1c394385c"] = 'C',
            ["20a7225212b7062e"] = 'D',
            ["5c782e4349aa94ad"] = 'E',
            ["32d539f2776cf78e"] = 'F',
            ["701ea7b38b0eca08"] = 'G',
            ["6f666b7336f02726"] = 'H',
            ["a1499014710eda9b"] = 'J',
            ["e41b9a1300d7c9e5"] = 'K',
            ["f91e5ca857927f2a"] = 'M',
            ["6db1038fa027f89f"] = 'N',
            ["d6492bf540026046"] = 'P',
            ["842f574b0ee706d2"] = 'Q',
            ["3570f45f9fe097f9"] = 'R',
            ["0b4d11db58ac0482"] = 'S',
            ["105213cac992d100"] = 'T',
            ["b9dc9bd20445b466"] = 'V',
            ["eaeb913be41ea1ef"] = 'W',
            ["9e43188f42fd82ec"] = 'X',
            ["2dc4154e02d2ed2c"] = 'Y',
            ["ec24e827a5898693"] = 'Z',
        };

        private static readonly Regex GlyphPath = new(@"<path\b(?=[^>]*\bfill=""(?!none)[^""]*"")[^>]*\bd=""([^""]+)""", RegexOptions.Compiled);
        private static readonly Regex Number = new(@"-?\d+(?:\.\d+)?", RegexOptions.Compiled);
        private static readonly object Gate = new();
        private static Dictionary<string, char>? _learned;

        /// <summary>Nơi lưu ký tự học thêm (chỉ hình dạng ký tự, không có gì bí mật).</summary>
        internal static string LearnedPath { get; set; } =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "E-Tax", "captcha-glyphs.json");

        /// <summary>Đọc mã; null nếu không chắc chắn (không có ký tự, hoặc có ký tự chưa biết).</summary>
        public static string? Solve(string? svg)
        {
            var glyphs = Glyphs(svg);
            if (glyphs.Count == 0) return null;
            var sb = new StringBuilder(glyphs.Count);
            foreach (var (_, key) in glyphs)
            {
                if (Lookup(key) is not char c) return null;
                sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>Ghi nhớ ký tự mới từ một lần đăng nhập thành công với mã người dùng gõ.</summary>
        public static void Learn(string? svg, string? answer)
        {
            answer = answer?.Trim().ToUpperInvariant();
            var glyphs = Glyphs(svg);
            if (string.IsNullOrEmpty(answer) || glyphs.Count != answer.Length || !answer.All(char.IsLetterOrDigit)) return;
            lock (Gate)
            {
                var learned = LoadLearned();
                bool changed = false;
                for (int i = 0; i < glyphs.Count; i++)
                {
                    string key = glyphs[i].Key;
                    if (BuiltIn.ContainsKey(key) || learned.TryGetValue(key, out var old) && old == answer[i]) continue;
                    learned[key] = answer[i];
                    changed = true;
                }
                if (!changed) return;
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(LearnedPath)!);
                    File.WriteAllText(LearnedPath, JsonSerializer.Serialize(learned.ToDictionary(k => k.Key, k => k.Value.ToString())));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }

        /// <summary>Các ký tự (vị trí x, khóa hình dạng) xếp từ trái sang phải.</summary>
        internal static List<(double X, string Key)> Glyphs(string? svg)
        {
            var list = new List<(double, string)>();
            if (string.IsNullOrEmpty(svg)) return list;
            foreach (Match m in GlyphPath.Matches(svg))
            {
                string d = m.Groups[1].Value;
                double minX = double.MaxValue;
                int i = 0;
                foreach (Match n in Number.Matches(d))
                {
                    if (i++ % 2 == 0 && double.TryParse(n.Value, System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out double x) && x < minX)
                        minX = x;
                }
                if (minX == double.MaxValue) continue;
                list.Add((minX, KeyOf(d)));
            }
            list.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            return list;
        }

        internal static string KeyOf(string pathData)
        {
            var letters = new StringBuilder();
            foreach (char ch in pathData) if (char.IsLetter(ch)) letters.Append(ch);
            byte[] hash = SHA256.HashData(Encoding.ASCII.GetBytes(letters.ToString()));
            return Convert.ToHexString(hash, 0, 8).ToLowerInvariant();
        }

        private static char? Lookup(string key)
        {
            if (BuiltIn.TryGetValue(key, out char c)) return c;
            lock (Gate) return LoadLearned().TryGetValue(key, out c) ? c : null;
        }

        private static Dictionary<string, char> LoadLearned()
        {
            if (_learned != null) return _learned;
            _learned = new Dictionary<string, char>();
            try
            {
                if (File.Exists(LearnedPath))
                {
                    var raw = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(LearnedPath));
                    if (raw != null)
                        foreach (var (k, v) in raw)
                            if (k.Length == 16 && v.Length == 1 && char.IsLetterOrDigit(v[0])) _learned[k] = v[0];
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
            return _learned;
        }

        /// <summary>Cho test: quên bảng học thêm đã nạp.</summary>
        internal static void ResetLearnedCache() { lock (Gate) _learned = null; }
    }
}
