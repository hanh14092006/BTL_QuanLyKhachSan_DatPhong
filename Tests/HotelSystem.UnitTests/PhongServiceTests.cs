using BLL;
using Model;
using Moq;

namespace HotelSystem.UnitTests;

public class PhongServiceTests
{
    private readonly Mock<IPhongRepository> _repo = new();
    private readonly Mock<ILoaiPhongRepository> _loaiPhong = new();
    private readonly Mock<INhatKy> _nhatKy = new();

    public PhongServiceTests()
    {
        _loaiPhong.Setup(r => r.LayTheoIdAsync(1)).ReturnsAsync(new LoaiPhong { Id = 1 });
        _repo.Setup(r => r.LayTheoIdAsync(5)).ReturnsAsync(new Phong { Id = 5, LoaiPhongId = 1, TrangThai = "DangDon" });
    }

    private PhongService TaoService() => new(_repo.Object, _loaiPhong.Object, _nhatKy.Object);

    private static LuuPhongRequest YeuCau(int loaiPhongId = 1) =>
        new() { SoPhong = " 101 ", Tang = 1, LoaiPhongId = loaiPhongId, PhienBanDong = new byte[8] };

    [Fact]
    public async Task Them_CatKhoangTrangSoPhong()
    {
        _repo.Setup(r => r.ThemAsync(It.Is<Phong>(p => p.SoPhong == "101"))).ReturnsAsync(5);

        var moi = await TaoService().ThemAsync(YeuCau());

        Assert.Equal(5, moi.Id);
    }

    [Fact]
    public async Task Them_LoaiPhongKhongTonTai_NemLoi422()
    {
        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => TaoService().ThemAsync(YeuCau(99)));

        Assert.Equal(422, loi.MaHttp);
    }

    [Fact]
    public async Task Sua_ThieuPhienBan_NemLoi400()
    {
        var yeuCau = YeuCau();
        yeuCau.PhienBanDong = null;

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => TaoService().SuaAsync(5, yeuCau));

        Assert.Equal(400, loi.MaHttp);
    }

    [Fact]
    public async Task Sua_PhienBanCu_NemLoi409()
    {
        // Không Setup SuaAsync: mặc định trả false
        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => TaoService().SuaAsync(5, YeuCau()));

        Assert.Equal(409, loi.MaHttp);
    }

    [Fact]
    public async Task DoiTrangThai_DonXong_GhiNhatKy()
    {
        _repo.Setup(r => r.DoiTrangThaiAsync(5, "Trong", It.Is<byte[]>(b => true))).ReturnsAsync(true);

        await TaoService().DoiTrangThaiAsync(5,
            new DoiTrangThaiPhongRequest { TrangThai = "Trong", PhienBanDong = new byte[8] });

        _nhatKy.Verify(n => n.GhiAsync("DoiTrangThai", "Phong", 5,
            It.Is<object?>(x => true), It.Is<object?>(x => true)), Times.Once);
    }

    [Fact]
    public async Task Xoa_PhongConDonDat_NemLoi422_KhongGhiNhatKy()
    {
        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => TaoService().XoaAsync(5));

        Assert.Equal("DANG_DUOC_DUNG", loi.MaLoi);
        _nhatKy.Verify(n => n.GhiAsync("Xoa", "Phong", 5, It.Is<object?>(x => true), null), Times.Never);
    }
}
