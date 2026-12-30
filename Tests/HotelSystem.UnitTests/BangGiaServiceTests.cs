using BLL;
using Model;
using Moq;

namespace HotelSystem.UnitTests;

public class BangGiaServiceTests
{
    private readonly Mock<IBangGiaRepository> _repo = new();
    private readonly Mock<ILoaiPhongRepository> _loaiPhong = new();
    private readonly Mock<INhatKy> _nhatKy = new();

    public BangGiaServiceTests()
    {
        _loaiPhong.Setup(r => r.LayTheoIdAsync(1)).ReturnsAsync(new LoaiPhong { Id = 1, GiaCoBan = 800000 });
    }

    private BangGiaService TaoService() =>
        new(_repo.Object, _loaiPhong.Object, _nhatKy.Object, Mock.Of<INguoiGoi>());

    private void CoBangGia(params BangGia[] bangGia) =>
        _repo.Setup(r => r.LayApDungAsync(1)).ReturnsAsync(bangGia);

    private static LuuBangGiaRequest HopLe() => new()
    {
        LoaiPhongId = 1, Ten = "Cuối tuần", KieuGia = "TheoDem", Gia = 950000, ThuTrongTuan = 6, DangHoatDong = true
    };

    private static DateTimeOffset Luc(int ngay, int gio) => new(2027, 1, ngay, gio, 0, 0, TimeSpan.FromHours(7));

    private static TraGiaRequest Tra(string kieu, DateTimeOffset tu, DateTimeOffset den) =>
        new() { LoaiPhongId = 1, KieuGia = kieu, TuNgay = tu, DenNgay = den };

    [Fact]
    public async Task Them_HopLe_LuuLichSuVaNhatKy()
    {
        _repo.Setup(r => r.ThemAsync(It.Is<BangGia>(g => g.Gia == 950000))).ReturnsAsync(3);
        _repo.Setup(r => r.LayTheoIdAsync(3)).ReturnsAsync(new BangGia { Id = 3, LoaiPhongId = 1, PhienBan = 1 });

        await TaoService().ThemAsync(HopLe());

        _repo.Verify(r => r.LuuLichSuAsync(3, 1, It.Is<string>(s => s.Length > 0), It.Is<int?>(x => true)), Times.Once);
        _nhatKy.Verify(n => n.GhiAsync("Them", "BangGia", 3, null, It.Is<object?>(x => x != null)), Times.Once);
    }

    [Fact]
    public async Task Them_GiaTheoGioThieuGiaGioThem_NemLoi400()
    {
        var yeuCau = HopLe();
        yeuCau.KieuGia = "TheoGio";

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => TaoService().ThemAsync(yeuCau));

        Assert.Equal("THIEU_GIA_GIO_THEM", loi.MaLoi);
    }

    [Fact]
    public async Task Them_GiaMuaThieuNgayKetThuc_NemLoi400()
    {
        var yeuCau = HopLe();
        yeuCau.NgayBatDau = new DateOnly(2027, 2, 1);

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => TaoService().ThemAsync(yeuCau));

        Assert.Equal("KHOANG_NGAY_SAI", loi.MaLoi);
    }

    [Fact]
    public async Task Them_LoaiPhongKhongTonTai_NemLoi422()
    {
        var yeuCau = HopLe();
        yeuCau.LoaiPhongId = 99;

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => TaoService().ThemAsync(yeuCau));

        Assert.Equal(422, loi.MaHttp);
    }

    [Fact]
    public async Task TraGia_HaiDem_DemThuBayLayGiaCuoiTuan()
    {
        CoBangGia(new BangGia
        {
            Id = 1, LoaiPhongId = 1, Ten = "Cuối tuần", KieuGia = "TheoDem", ThuTrongTuan = 6, Gia = 950000, DangHoatDong = true
        });

        var kq = await TaoService().TraGiaAsync(Tra("TheoDem", Luc(8, 14), Luc(10, 12)));   // Thứ Sáu, thứ Bảy

        Assert.Equal(1750000m, kq.TongTien);
    }

    [Fact]
    public async Task TraGia_TheoGio_GioDauCongGioThem()
    {
        CoBangGia(new BangGia
        {
            Id = 1, LoaiPhongId = 1, Ten = "Giờ", KieuGia = "TheoGio", Gia = 100000, GiaGioThem = 30000, DangHoatDong = true
        });

        var kq = await TaoService().TraGiaAsync(Tra("TheoGio", Luc(8, 10), Luc(8, 13)));

        Assert.Equal(160000m, kq.TongTien);
    }

    [Theory]
    [InlineData("TheoDem", 10, 8, "KHOANG_NGAY_SAI")]   // trả trước khi nhận
    [InlineData("TheoGio", 8, 10, "QUA_24_GIO")]
    [InlineData("TheoGio", 8, 9, "CHUA_CO_GIA_GIO")]
    public async Task TraGia_YeuCauSai_NemDungMaLoi(string kieu, int ngayNhan, int ngayTra, string maLoi)
    {
        CoBangGia();

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(
            () => TaoService().TraGiaAsync(Tra(kieu, Luc(ngayNhan, 12), Luc(ngayTra, 12))));

        Assert.Equal(maLoi, loi.MaLoi);
    }
}
