using E_Tax;

namespace E_Tax.Tests
{
    public class DetailStoreTests : IDisposable
    {
        private const string Own = "0101234567";
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "etax-detail-" + Guid.NewGuid());
        private readonly DetailStore _store;

        public DetailStoreTests()
        {
            Directory.CreateDirectory(_dir);
            _store = new DetailStore(Path.Combine(_dir, "store"));
        }

        public void Dispose()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private static SearchResult Inv(int number = 1, string date = "2026-03-15T00:00:00") => new()
        {
            Id = "id-" + number,
            Ma_so_thue = "0300000001",
            Ky_hieu_ma_so = 1,
            Ky_hieu_hoa_don = "C26TAA",
            So_hoa_don = number,
            Ngay_lap = date
        };

        private string DetailFile(string name) => Path.Combine(_dir, "store", Own, "details", name + ".json");

        [Fact]
        public void Save_ThenTryGet_RoundTripsPagesInOrder()
        {
            var pages = new[] { "{\"a\":\"Đồng Nai\"}", "{\"b\":2}" };
            _store.Save(Own, Inv(), pages);

            Assert.True(_store.TryGet(Own, Inv(), out var got));
            Assert.Equal(pages, got);
            Assert.True(_store.Has(Own, Inv()));
            Assert.True(File.Exists(DetailFile("2026-03")));
        }

        [Fact]
        public void TryGet_SurvivesNewInstance()
        {
            _store.Save(Own, Inv(), new[] { "{}" });

            var other = new DetailStore(Path.Combine(_dir, "store"));
            Assert.True(other.TryGet(Own, Inv(), out var got));
            Assert.Single(got);
        }

        [Fact]
        public void OtherTaxCode_DoesNotSee()
        {
            _store.Save(Own, Inv(), new[] { "{}" });

            Assert.False(_store.Has("0999999999", Inv()));
        }

        [Fact]
        public void OtherInvoice_NotFound()
        {
            _store.Save(Own, Inv(1), new[] { "{}" });

            Assert.False(_store.Has(Own, Inv(2)));
        }

        [Fact]
        public void Save_NullOrEmptyPages_NotStored()
        {
            _store.Save(Own, Inv(), null!);
            _store.Save(Own, Inv(), Array.Empty<string>());

            Assert.False(_store.Has(Own, Inv()));
            Assert.False(File.Exists(DetailFile("2026-03")));
        }

        [Fact]
        public void Save_InvoiceWithoutLookupKeys_NotStored()
        {
            var inv = new SearchResult { Id = "x", Ngay_lap = "2026-03-15T00:00:00" };
            _store.Save(Own, inv, new[] { "{}" });

            Assert.False(_store.Has(Own, inv));
            Assert.False(Directory.Exists(Path.Combine(_dir, "store", Own, "details")));
        }

        [Fact]
        public void Save_Overwrites_AndKeepsOthersInSameMonth()
        {
            _store.Save(Own, Inv(1), new[] { "{\"v\":1}" });
            _store.Save(Own, Inv(2), new[] { "{\"v\":2}" });
            _store.Save(Own, Inv(1), new[] { "{\"v\":3}" });

            Assert.True(_store.TryGet(Own, Inv(1), out var one));
            Assert.Equal("{\"v\":3}", Assert.Single(one));
            Assert.True(_store.TryGet(Own, Inv(2), out var two));
            Assert.Equal("{\"v\":2}", Assert.Single(two));
        }

        [Fact]
        public void UnknownDate_GoesToUnknownDateFile()
        {
            _store.Save(Own, Inv(1, ""), new[] { "{}" });

            Assert.True(File.Exists(DetailFile("unknown-date")));
            Assert.True(_store.Has(Own, Inv(1, "")));
        }

        [Fact]
        public void InvalidTaxCode_Throws()
        {
            Assert.Throws<ArgumentException>(() => _store.Save("..\\x", Inv(), new[] { "{}" }));
            Assert.Throws<ArgumentException>(() => _store.Has("abc", Inv()));
        }

        [Fact]
        public void CorruptFile_ThrowsInvalidDataWithFileName()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(DetailFile("2026-03"))!);
            File.WriteAllText(DetailFile("2026-03"), "{not json");

            var ex = Assert.Throws<InvalidDataException>(() => _store.TryGet(Own, Inv(), out _));
            Assert.Contains("2026-03.json", LocalInvoiceStore.CorruptFileOf(ex));
        }

        // Lưu vào file tháng hỏng: cách ly file hỏng (đổi tên .corrupt, giữ nội dung) rồi ghi file mới, báo một lần
        [Fact]
        public void CorruptFile_Save_QuarantinesAndWritesFresh_ReportsOnce()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(DetailFile("2026-03"))!);
            File.WriteAllText(DetailFile("2026-03"), "[1,2]");

            _store.Save(Own, Inv(), new[] { "{}" });

            Assert.True(_store.Has(Own, Inv()));
            var quarantined = Directory.GetFiles(Path.GetDirectoryName(DetailFile("2026-03"))!, "2026-03.json*.corrupt");
            Assert.Equal("[1,2]", File.ReadAllText(Assert.Single(quarantined)));
            Assert.Contains(_store.TakeProblems(), p => p.Contains("2026-03.json"));
            Assert.Empty(_store.TakeProblems());
        }

        // Đọc file hỏng: vẫn ném lỗi mỗi lần, nhưng chỉ báo một lần cho cùng một bản file
        [Fact]
        public void CorruptFile_Read_ReportedOnce()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(DetailFile("2026-03"))!);
            File.WriteAllText(DetailFile("2026-03"), "{bad");

            Assert.Throws<InvalidDataException>(() => _store.Has(Own, Inv(1)));
            Assert.Throws<InvalidDataException>(() => _store.Has(Own, Inv(2)));

            Assert.Single(_store.TakeProblems());
            Assert.Empty(_store.TakeProblems());
        }

        [Fact]
        public void SaveMany_StoresAll_AndKeepsExisting()
        {
            _store.Save(Own, Inv(1), new[] { "{\"a\":1}" });
            _store.SaveMany(Own, new (SearchResult, IReadOnlyList<string>)[]
            {
                (Inv(2), new[] { "{\"b\":2}" }),
                (Inv(3, "2026-04-02T00:00:00"), new[] { "{\"c\":3}" }),
                (new SearchResult { Id = "nokey" }, new[] { "{}" })
            });

            Assert.True(_store.Has(Own, Inv(1)));
            Assert.True(_store.Has(Own, Inv(2)));
            Assert.True(_store.Has(Own, Inv(3, "2026-04-02T00:00:00")));
            Assert.True(new DetailStore(Path.Combine(_dir, "store")).Has(Own, Inv(2)));
        }

        // Sau khi ghi, cache vẫn nhận ra file bị thay đổi từ bên ngoài (khôi phục sao lưu...)
        [Fact]
        public void AfterSave_ExternalChange_IsSeen()
        {
            _store.Save(Own, Inv(1), new[] { "{\"a\":1}" });
            Assert.True(_store.Has(Own, Inv(1)));

            File.WriteAllText(DetailFile("2026-03"), "{\"0300000001|1|C26TAA|9\":[\"{}\",\"{}\"]}");
            File.SetLastWriteTimeUtc(DetailFile("2026-03"), DateTime.UtcNow.AddMinutes(1));

            Assert.False(_store.Has(Own, Inv(1)));
            Assert.True(_store.Has(Own, Inv(9)));
        }

        [Fact]
        public async Task ConcurrentSaves_AllKept()
        {
            await Task.WhenAll(Enumerable.Range(1, 20).Select(i => Task.Run(() => _store.Save(Own, Inv(i), new[] { "{\"n\":" + i + "}" }))));

            for (int i = 1; i <= 20; i++) Assert.True(_store.Has(Own, Inv(i)));
        }

        [Fact]
        public void LocalInvoiceStore_IgnoresDetailsDirAndSyncFile()
        {
            var invoices = new LocalInvoiceStore(Path.Combine(_dir, "store"));
            var inv = Inv();
            inv.Loai_hoa_don = "Mua vào";
            invoices.Upsert(Own, new[] { inv });
            _store.Save(Own, inv, new[] { "{}" });
            File.WriteAllText(Path.Combine(_dir, "store", Own, "sync.json"), "not a month file");

            var found = invoices.Query(Own, new StoreQuery(null, null, null, null, null, null));

            Assert.Single(found);
            Assert.Equal(new[] { Own }, invoices.Companies());
        }
    }
}
