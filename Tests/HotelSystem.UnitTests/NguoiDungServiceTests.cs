using BLL;
using Model;
using Moq;
using Xunit;

namespace HotelSystem.UnitTests;

public class NguoiDungServiceTests
{
    private readonly Mock<INguoiDungRepository> _repo = new();
    private readonly Mock<IQuanLyNguoiDungRepository> _quanLy = new();

    private NguoiDungService TaoService() =>
        new(_repo.Object, _quanLy.Object, Mock.Of<IBamMatKhau>(), Mock.Of<ITaoToken>(), Mock.Of<INhatKy>());

    private void CoNguoiDung(int id, byte vaiTroId) =>
        _repo.Setup(r => r.TimTheoIdAsync(id))
             .ReturnsAsync(new NguoiDung { Id = id, VaiTroId = vaiTroId, Email = "a@hotel.local" });

    private static LuuNguoiDungRequest YeuCau(byte vaiTroId, bool dangHoatDong = true) =>
        new() { Email = "a@hotel.local", HoTen = "A", VaiTroId = vaiTroId, DangHoatDong = dangHoatDong };

    [Fact]
    public async Task Sua_TuKhoaChinhMinh_NemLoi422()
    {
        CoNguoiDung(1, 1);

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(
            () => TaoService().SuaAsync(1, YeuCau(1, dangHoatDong: false), idNguoiSua: 1));

        Assert.Equal(422, loi.MaHttp);
    }

    [Fact]
    public async Task Sua_DoiVaiTroNguoiKhac_ThuHoiPhien()
    {
        CoNguoiDung(2, 2);

        await TaoService().SuaAsync(2, YeuCau(3), idNguoiSua: 1);

        _quanLy.Verify(r => r.SuaAsync(It.Is<NguoiDung>(n => n.VaiTroId == 3), true), Times.Once);
    }

    [Fact]
    public async Task DanhSach_SapXepLa_NemLoi400()
    {
        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(
            () => TaoService().DanhSachAsync(new LocNguoiDung { SapXep = "MatKhauBam" }));

        Assert.Equal(400, loi.MaHttp);
    }
}
