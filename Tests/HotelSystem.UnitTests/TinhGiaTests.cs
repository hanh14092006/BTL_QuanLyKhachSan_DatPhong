using BLL;
using Model;
using Xunit;

namespace HotelSystem.UnitTests;

public class TinhGiaTests
{
    // 08/01/2027 là Thứ Sáu, 09/01/2027 là Thứ Bảy
    private static readonly DateOnly ThuSau = new(2027, 1, 8);
    private static readonly DateOnly ThuBay = new(2027, 1, 9);

    private static BangGia CuoiTuan() => new()
        { Id = 1, Ten = "CuoiTuan", KieuGia = "TheoDem", ThuTrongTuan = 6, Gia = 950000, DoUuTien = 100 };

    private static BangGia Mua(int id, string ten, int uuTien, decimal gia) => new()
    {
        Id = id, Ten = ten, KieuGia = "TheoDem", DoUuTien = uuTien, Gia = gia,
        NgayBatDau = new DateTime(2027, 1, 1), NgayKetThuc = new DateTime(2027, 1, 9)
    };

    [Fact]
    public void MotDem_KhongCoBangGia_DungGiaCoBan()
    {
        var dem = TinhGia.MotDem(new[] { CuoiTuan() }, 800000, ThuSau);

        Assert.Equal(800000m, dem.Gia);
        Assert.Equal("GiaCoBan", dem.NguonGia);
    }

    [Fact]
    public void MotDem_DungThu_DungGiaTheoThu() =>
        Assert.Equal(950000m, TinhGia.MotDem(new[] { CuoiTuan() }, 800000, ThuBay).Gia);

    [Fact]
    public void MotDem_GiaMua_ThangGiaTheoThu_DuUuTienThapHon() =>
        Assert.Equal("Tet", TinhGia.MotDem(new[] { CuoiTuan(), Mua(2, "Tet", 1, 1200000) }, 800000, ThuBay).NguonGia);

    [Fact]
    public void MotDem_HaiMuaChongNhau_UuTienCaoThang()
    {
        var bangGia = new[] { Mua(2, "CaoDiem", 10, 1500000), Mua(3, "Thuong", 5, 1000000) };

        Assert.Equal("CaoDiem", TinhGia.MotDem(bangGia, 800000, ThuSau).NguonGia);
    }

    [Fact]
    public void MotDem_NgayKetThucMua_VanDuocTinh_HomSauThiKhong()
    {
        var bangGia = new[] { Mua(2, "Tet", 1, 1200000) };

        Assert.Equal(1200000m, TinhGia.MotDem(bangGia, 800000, ThuBay).Gia);
        Assert.Equal(800000m, TinhGia.MotDem(bangGia, 800000, ThuBay.AddDays(1)).Gia);
    }

    [Theory]
    [InlineData(60, 1, 100000)]     // tròn 1 giờ
    [InlineData(61, 2, 130000)]     // lẻ 1 phút tính thêm giờ
    [InlineData(1200, 20, 500000)]  // 670.000 nhưng không vượt giá một đêm
    public void TheoGio_LamTronLen_VaKhongQuaGiaDem(int soPhut, int soGioMong, int tienMong)
    {
        var giaGio = new BangGia { KieuGia = "TheoGio", Gia = 100000, GiaGioThem = 30000 };
        var soGio = TinhGia.SoGio(TimeSpan.FromMinutes(soPhut));

        Assert.Equal(soGioMong, soGio);
        Assert.Equal((decimal)tienMong, TinhGia.TheoGio(giaGio, soGio, giaDem: 500000));
    }
}
