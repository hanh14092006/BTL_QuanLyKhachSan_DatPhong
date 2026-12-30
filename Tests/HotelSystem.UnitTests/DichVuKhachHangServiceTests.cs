using BLL;
using Model;
using Moq;

namespace HotelSystem.UnitTests;

public class DichVuKhachHangServiceTests
{
    private readonly Mock<IDichVuRepository> _dichVu = new();
    private readonly Mock<IKhachHangRepository> _khach = new();
    private readonly Mock<INhatKy> _nhatKy = new();

    private static LuuDichVuRequest DichVuMoi(decimal gia) =>
        new() { Ma = " nuoc-suoi ", Ten = "Nước suối", NhomDichVu = "Minibar", DonGia = gia };

    [Fact]
    public async Task ThemDichVu_MaDuocVietHoa()
    {
        _dichVu.Setup(r => r.ThemAsync(It.Is<DichVu>(d => d.Ma == "NUOC-SUOI"))).ReturnsAsync(4);
        _dichVu.Setup(r => r.LayTheoIdAsync(4)).ReturnsAsync(new DichVu { Id = 4, Ma = "NUOC-SUOI" });

        var moi = await new DichVuService(_dichVu.Object, _nhatKy.Object).ThemAsync(DichVuMoi(15000));

        Assert.Equal("NUOC-SUOI", moi.Ma);
    }

    [Fact]
    public async Task ThemDichVu_GiaLe_NemLoi400()
    {
        var service = new DichVuService(_dichVu.Object, _nhatKy.Object);

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => service.ThemAsync(DichVuMoi(15000.5m)));

        Assert.Equal("TIEN_KHONG_HOP_LE", loi.MaLoi);
    }

    [Fact]
    public async Task XoaDichVu_KhongTonTai_NemLoi404()
    {
        var service = new DichVuService(_dichVu.Object, _nhatKy.Object);

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => service.XoaAsync(99));

        Assert.Equal(404, loi.MaHttp);
    }

    [Fact]
    public async Task ThemKhach_EmailDuocVietThuong()
    {
        _khach.Setup(r => r.ThemAsync(It.Is<KhachHang>(k => k.Email == "an@test.local"))).ReturnsAsync(7);
        _khach.Setup(r => r.LayTheoIdAsync(7)).ReturnsAsync(new KhachHang { Id = 7 });

        var moi = await new KhachHangService(_khach.Object, _nhatKy.Object)
            .ThemAsync(new LuuKhachHangRequest { HoTen = "An", Email = " An@Test.Local " });

        Assert.Equal(7, moi.Id);
    }

    [Fact]
    public async Task XoaKhach_ConDonChuaXong_NemLoi422()
    {
        _khach.Setup(r => r.LayTheoIdAsync(7)).ReturnsAsync(new KhachHang { Id = 7 });
        var service = new KhachHangService(_khach.Object, _nhatKy.Object);

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => service.XoaAsync(7));

        Assert.Equal(422, loi.MaHttp);
    }
}
