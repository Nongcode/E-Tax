using E_Tax;

namespace E_Tax.Tests
{
    /// <summary>Hồ sơ giao diện v2: mỗi hồ sơ trỏ tới tài khoản vừa đồng bộ gần nhất; lưu ở profiles.json.</summary>
    public sealed class ProfileStoreTests : IDisposable
    {
        private static readonly DateTime Now = new(2026, 12, 4, 8, 0, 0, DateTimeKind.Utc);
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "etax-profiles-" + Guid.NewGuid().ToString("N"));
        private string FilePath => Path.Combine(_dir, "profiles.json");
        private int _ids;

        public void Dispose()
        {
            try { Directory.Delete(_dir, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        private ProfileStore Store(DateTime? now = null) => new(FilePath, () => now ?? Now, () => "p" + (++_ids));

        [Fact]
        public void NoFile_IsEmpty()
        {
            var store = Store();
            Assert.False(store.Exists);
            Assert.Empty(store.List());
            Assert.Null(store.LastProfileId);
        }

        [Fact]
        public void Create_PersistsAndTrimsName()
        {
            var created = Store().Create("  Công ty A  ");

            var reloaded = Store().List();
            var p = Assert.Single(reloaded);
            Assert.Equal(created.Id, p.Id);
            Assert.Equal("Công ty A", p.Name);
            Assert.Equal("gdt", p.Source);
            Assert.Null(p.GdtTaxCode);
            Assert.Null(p.LastSyncUtc);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void Create_BlankName_Throws(string? name)
        {
            Assert.Throws<ArgumentException>(() => Store().Create(name!));
        }

        [Fact]
        public void Create_LongName_IsCut()
        {
            var p = Store().Create(new string('x', 200));
            Assert.Equal(ProfileStore.MaxNameLength, p.Name.Length);
        }

        [Fact]
        public void Rename_ChangesName()
        {
            var store = Store();
            var p = store.Create("A");
            store.Rename(p.Id, "B");
            Assert.Equal("B", Store().Get(p.Id)!.Name);
        }

        [Fact]
        public void Rename_Unknown_Throws()
        {
            Assert.Throws<KeyNotFoundException>(() => Store().Rename("khong-co", "B"));
        }

        [Fact]
        public void Delete_RemovesProfile_AndClearsLastIfItWasLast()
        {
            var store = Store();
            var a = store.Create("A");
            var b = store.Create("B");
            store.SetLast(a.Id);

            store.Delete(a.Id);

            var reloaded = Store();
            Assert.Equal(new[] { b.Id }, reloaded.List().Select(p => p.Id));
            Assert.Null(reloaded.LastProfileId);
        }

        [Fact]
        public void SetLast_Persists_UnknownThrows()
        {
            var store = Store();
            var a = store.Create("A");
            store.SetLast(a.Id);
            Assert.Equal(a.Id, Store().LastProfileId);
            Assert.Throws<KeyNotFoundException>(() => store.SetLast("khong-co"));
        }

        [Fact]
        public void BindAccount_Gdt_SetsTaxCodeSourceAndSyncTime()
        {
            var store = Store();
            var p = store.Create("A");

            store.BindAccount(p.Id, "gdt", "0109825288");

            var r = Store().Get(p.Id)!;
            Assert.Equal("0109825288", r.GdtTaxCode);
            Assert.Equal("gdt", r.Source);
            Assert.Equal(Now, r.LastSyncUtc);
        }

        [Fact]
        public void BindAccount_Viettel_KeepsGdtTaxCode()
        {
            var store = Store();
            var p = store.Create("A");
            store.BindAccount(p.Id, "gdt", "0109825288");

            store.BindAccount(p.Id, "viettel", "0109825288");

            var r = Store().Get(p.Id)!;
            Assert.Equal("0109825288", r.GdtTaxCode);
            Assert.Equal("0109825288", r.VinTaxCode);
            Assert.Equal("viettel", r.Source);
        }

        [Fact]
        public void BindAccount_UnknownSource_Throws()
        {
            var store = Store();
            var p = store.Create("A");
            Assert.Throws<ArgumentException>(() => store.BindAccount(p.Id, "khac", "0109825288"));
        }

        [Fact]
        public void SetSource_ChangesSourceOnly()
        {
            var store = Store();
            var p = store.Create("A");
            store.SetSource(p.Id, "viettel");
            var r = Store().Get(p.Id)!;
            Assert.Equal("viettel", r.Source);
            Assert.Null(r.LastSyncUtc);
        }

        [Fact]
        public void CorruptFile_IsKeptAside_AndStoreStartsEmpty()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(FilePath, "{ hỏng");

            var store = Store();

            Assert.Empty(store.List());
            Assert.Single(Directory.GetFiles(_dir, "profiles.json.*.corrupt"));
        }

        [Fact]
        public void Seed_CreatesOneProfilePerCompany_NamedBySeller_AndPicksLast()
        {
            var store = Store();
            var companies = new[]
            {
                ("0109825288", "CÔNG TY CỔ PHẦN CÔNG NGHỆ A"),
                ("0110443702", (string?)null),
            };

            int n = store.SeedFromCompanies(companies, lastTaxCode: "0110443702");

            Assert.Equal(2, n);
            var list = Store().List();
            Assert.Equal("CÔNG TY CỔ PHẦN CÔNG NGHỆ A", list[0].Name);
            Assert.Equal("0109825288", list[0].GdtTaxCode);
            Assert.Equal("0110443702", list[1].Name);
            Assert.Equal(list[1].Id, Store().LastProfileId);
        }

        [Fact]
        public void Seed_DoesNothing_WhenFileExists()
        {
            var store = Store();
            store.Create("A");

            int n = store.SeedFromCompanies(new[] { ("0109825288", (string?)"X") }, null);

            Assert.Equal(0, n);
            Assert.Single(Store().List());
        }

        [Fact]
        public void Seed_NoCompanies_StillCreatesFile_SoItRunsOnce()
        {
            var store = Store();
            Assert.Equal(0, store.SeedFromCompanies(Array.Empty<(string, string?)>(), null));
            Assert.True(Store().Exists);
        }
    }
}
