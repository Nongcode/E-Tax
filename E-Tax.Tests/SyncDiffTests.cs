using E_Tax;

namespace E_Tax.Tests
{
    /// <summary>So dữ liệu vừa lấy từ cổng với dữ liệu đã có trên máy để báo phần thay đổi sau đồng bộ.</summary>
    public sealed class SyncDiffTests
    {
        private static SearchResult Inv(int so, int? tthai = 1, decimal? tien = 100, string loai = "Bán ra") => new()
        {
            Id = "id" + so,
            Ma_so_thue = "0109825288",
            Ky_hieu_ma_so = 1,
            Ky_hieu_hoa_don = "C26TMK",
            So_hoa_don = so,
            Thong_tin_hoa_don = "CÔNG TY A",
            Tong_tien_thanh_toan = tien,
            Trang_thai_hoa_don = tthai,
            Loai_hoa_don = loai,
        };

        [Fact]
        public void NothingOnDisk_AllAdded()
        {
            var r = SyncDiff.Compare(Array.Empty<SearchResult>(), new[] { Inv(1), Inv(2) });
            Assert.Equal(2, r.Added);
            Assert.Equal(0, r.Unchanged);
            Assert.Empty(r.StatusChanges);
        }

        [Fact]
        public void SameData_IsUnchanged()
        {
            var r = SyncDiff.Compare(new[] { Inv(1), Inv(2) }, new[] { Inv(1), Inv(2) });
            Assert.Equal(2, r.Unchanged);
            Assert.Equal(0, r.Added + r.OtherChanged + r.StatusChanges.Count);
        }

        [Fact]
        public void StatusChange_IsListedWithOldAndNewLabel()
        {
            var r = SyncDiff.Compare(new[] { Inv(1, tthai: 1) }, new[] { Inv(1, tthai: 4) });

            var c = Assert.Single(r.StatusChanges);
            Assert.Equal("C26TMK-1", c.Invoice);
            Assert.Equal("Bán ra", c.Type);
            Assert.Equal("Hợp lệ", c.From);
            Assert.Equal("Bị thay thế", c.To);
            Assert.Equal(0, r.OtherChanged);
        }

        [Fact]
        public void OtherFieldChange_CountedSeparately()
        {
            var r = SyncDiff.Compare(new[] { Inv(1, tien: 100) }, new[] { Inv(1, tien: 200) });
            Assert.Equal(1, r.OtherChanged);
            Assert.Empty(r.StatusChanges);
        }

        [Fact]
        public void SameNumber_DifferentType_AreDifferentInvoices()
        {
            var r = SyncDiff.Compare(new[] { Inv(1, loai: "Bán ra") }, new[] { Inv(1, loai: "Mua vào") });
            Assert.Equal(1, r.Added);
        }

        [Theory]
        [InlineData(1, "Hợp lệ")]
        [InlineData(2, "Thay thế")]
        [InlineData(3, "Điều chỉnh")]
        [InlineData(4, "Bị thay thế")]
        [InlineData(5, "Bị điều chỉnh")]
        [InlineData(6, "Đã hủy")]
        [InlineData(null, "Không rõ")]
        public void StatusLabels(int? code, string label) => Assert.Equal(label, SyncDiff.StatusLabel(code));
    }
}
