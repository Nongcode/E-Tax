using E_Tax;

namespace E_Tax.Tests
{
    public class SyncLedgerTests : IDisposable
    {
        private const string Own = "0101234567";
        private const string Ban = "Bán ra";
        private const string Mua = "Mua vào";
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "etax-sync-" + Guid.NewGuid());
        private readonly SyncLedger _ledger;

        public SyncLedgerTests()
        {
            Directory.CreateDirectory(_dir);
            _ledger = new SyncLedger(Path.Combine(_dir, "store"));
        }

        public void Dispose()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private static DateTime D(int m, int d) => new DateTime(2026, m, d);
        private static DateTime Utc(int d, int h = 0) => new DateTime(2026, 11, d, h, 0, 0, DateTimeKind.Utc);
        private string LedgerFile => Path.Combine(_dir, "store", Own, "sync.json");

        [Fact]
        public void Empty_AllMissing_NoOldest()
        {
            var c = _ledger.Coverage(Own, Ban, D(10, 1), D(10, 31));

            Assert.Equal(new[] { (D(10, 1), D(10, 31)) }, c.Missing);
            Assert.Null(c.OldestUtc);
        }

        [Fact]
        public void FullyCovered_NoMissing_OldestIsSyncTime()
        {
            _ledger.Record(Own, Ban, D(10, 1), D(10, 31), Utc(5));

            var c = _ledger.Coverage(Own, Ban, D(10, 1), D(10, 31));

            Assert.Empty(c.Missing);
            Assert.Equal(Utc(5), c.OldestUtc);
        }

        [Fact]
        public void SubRange_OfCoveredSegment_IsCovered()
        {
            _ledger.Record(Own, Ban, D(10, 1), D(10, 31), Utc(5));

            var c = _ledger.Coverage(Own, Ban, D(10, 10), D(10, 12));

            Assert.Empty(c.Missing);
        }

        [Fact]
        public void GapInMiddle_ReportsMissingRun()
        {
            _ledger.Record(Own, Ban, D(10, 1), D(10, 10), Utc(5));
            _ledger.Record(Own, Ban, D(10, 20), D(10, 31), Utc(6));

            var c = _ledger.Coverage(Own, Ban, D(10, 1), D(10, 31));

            Assert.Equal(new[] { (D(10, 11), D(10, 19)) }, c.Missing);
            Assert.Equal(Utc(5), c.OldestUtc);
        }

        [Fact]
        public void MissingAtBothEnds()
        {
            _ledger.Record(Own, Ban, D(10, 10), D(10, 20), Utc(5));

            var c = _ledger.Coverage(Own, Ban, D(10, 1), D(10, 31));

            Assert.Equal(new[] { (D(10, 1), D(10, 9)), (D(10, 21), D(10, 31)) }, c.Missing);
        }

        [Fact]
        public void Overlap_NewestPerDay_ThenOldestAcrossDays()
        {
            _ledger.Record(Own, Ban, D(10, 1), D(10, 31), Utc(1));
            _ledger.Record(Own, Ban, D(10, 1), D(10, 15), Utc(10));
            _ledger.Record(Own, Ban, D(10, 1), D(10, 10), Utc(12));

            // Ngày 16-31 chỉ có lần đồng bộ ngày 1: cũ nhất
            Assert.Equal(Utc(1), _ledger.Coverage(Own, Ban, D(10, 1), D(10, 31)).OldestUtc);
            // Ngày 1-15: mới nhất mỗi ngày là 12 (1-10) và 10 (11-15) -> cũ nhất 10
            Assert.Equal(Utc(10), _ledger.Coverage(Own, Ban, D(10, 1), D(10, 15)).OldestUtc);
            Assert.Equal(Utc(12), _ledger.Coverage(Own, Ban, D(10, 1), D(10, 10)).OldestUtc);
        }

        [Fact]
        public void OtherType_NotCounted()
        {
            _ledger.Record(Own, Mua, D(10, 1), D(10, 31), Utc(5));

            var c = _ledger.Coverage(Own, Ban, D(10, 1), D(10, 31));

            Assert.Single(c.Missing);
            Assert.Null(c.OldestUtc);
        }

        [Fact]
        public void OtherTaxCode_NotCounted()
        {
            _ledger.Record("0999999999", Ban, D(10, 1), D(10, 31), Utc(5));

            Assert.Single(_ledger.Coverage(Own, Ban, D(10, 1), D(10, 31)).Missing);
        }

        [Fact]
        public void TimeOfDay_IsIgnored_WholeDates()
        {
            _ledger.Record(Own, Ban, D(10, 1).AddHours(15), D(10, 3).AddHours(9), Utc(5));

            var c = _ledger.Coverage(Own, Ban, D(10, 1).AddHours(2), D(10, 3).AddHours(23));

            Assert.Empty(c.Missing);
        }

        [Fact]
        public void PersistsAcrossInstances()
        {
            _ledger.Record(Own, Ban, D(10, 1), D(10, 31), Utc(5, 7));

            var c = new SyncLedger(Path.Combine(_dir, "store")).Coverage(Own, Ban, D(10, 1), D(10, 31));

            Assert.Empty(c.Missing);
            Assert.Equal(Utc(5, 7), c.OldestUtc);
        }

        [Theory]
        [InlineData("{broken")]
        [InlineData("null")]
        [InlineData("[{\"loai\":\"Bán ra\",\"tu\":\"khong-phai-ngay\",\"den\":\"2026-10-31\",\"utc\":\"2026-11-05T00:00:00Z\"}]")]
        public void CorruptFile_Throws(string content)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LedgerFile)!);
            File.WriteAllText(LedgerFile, content);

            var ex = Assert.Throws<InvalidDataException>(() => _ledger.Coverage(Own, Ban, D(10, 1), D(10, 31)));
            Assert.Equal("sync.json", LocalInvoiceStore.CorruptFileOf(ex));
            Assert.Throws<InvalidDataException>(() => _ledger.Record(Own, Ban, D(10, 1), D(10, 2), Utc(5)));
        }

        [Fact]
        public void InvalidTaxCode_Throws()
        {
            Assert.Throws<ArgumentException>(() => _ledger.Record("..\\x", Ban, D(10, 1), D(10, 2), Utc(5)));
            Assert.Throws<ArgumentException>(() => _ledger.Coverage("abc", Ban, D(10, 1), D(10, 2)));
        }

        [Fact]
        public void Record_ToBeforeFrom_Throws()
        {
            Assert.Throws<ArgumentException>(() => _ledger.Record(Own, Ban, D(10, 5), D(10, 1), Utc(5)));
        }
    }
}
