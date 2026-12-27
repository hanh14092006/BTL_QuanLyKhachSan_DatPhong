using BLL;
using Model;
using Moq;
using Xunit;

namespace HotelSystem.UnitTests;

public class DanhMucServiceTests
{
    [Theory]
    [InlineData("DangO", "Trong")]     // đang có khách: chỉ trả phòng mới được đổi
    [InlineData("Trong", "DangO")]     // muốn có khách phải qua nhận phòng
    [InlineData("Trong", "Trong")]
    public async Task DoiTrangThaiPhong_KhongHopLe_NemLoi422(string tu, string sang)
    {
        var repo = new Mock<IPhongRepository>();
        repo.Setup(r => r.LayTheoIdAsync(1)).ReturnsAsync(new Phong { Id = 1, TrangThai = tu });
        var service = new PhongService(repo.Object, Mock.Of<ILoaiPhongRepository>());

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => service.DoiTrangThaiAsync(1,
            new DoiTrangThaiPhongRequest { TrangThai = sang, PhienBanDong = new byte[8] }));

        Assert.Equal(422, loi.MaHttp);
    }

    [Fact]
    public async Task DoiTrangThaiPhong_PhienBanCu_NemLoi409()
    {
        var repo = new Mock<IPhongRepository>();
        repo.Setup(r => r.LayTheoIdAsync(1)).ReturnsAsync(new Phong { Id = 1, TrangThai = "DangDon" });
        // Không Setup DoiTrangThaiAsync: mặc định trả false, tức là phiên bản không khớp
        var service = new PhongService(repo.Object, Mock.Of<ILoaiPhongRepository>());

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => service.DoiTrangThaiAsync(1,
            new DoiTrangThaiPhongRequest { TrangThai = "Trong", PhienBanDong = new byte[8] }));

        Assert.Equal(409, loi.MaHttp);
    }

    [Fact]
    public async Task KhachHang_XemHoSoNguoiKhac_NemLoi404()
    {
        var repo = new Mock<IKhachHangRepository>();
        repo.Setup(r => r.LayTheoIdAsync(5)).ReturnsAsync(new KhachHang { Id = 5, NguoiDungId = 2 });
        var service = new KhachHangService(repo.Object);

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => service.LayTheoIdAsync(5, chiCuaNguoiDung: 3));

        Assert.Equal(404, loi.MaHttp);
    }
}
