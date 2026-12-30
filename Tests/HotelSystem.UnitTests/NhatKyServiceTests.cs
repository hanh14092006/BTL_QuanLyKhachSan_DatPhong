using BLL;
using Model;
using Moq;

namespace HotelSystem.UnitTests;

public class NhatKyServiceTests
{
    private readonly Mock<INhatKyRepository> _repo = new();

    [Fact]
    public async Task Ghi_LuuNguoiGoiVaJsonGiuTiengViet()
    {
        var nguoiGoi = new Mock<INguoiGoi>();
        var service = new NhatKyService(_repo.Object, nguoiGoi.Object);

        await service.GhiAsync("Them", "LoaiPhong", 2, null, new LoaiPhong { Ten = "Phòng đơn" });

        _repo.Verify(r => r.GhiAsync(It.Is<NhatKy>(n => n.DoiTuongId == "2" && n.GiaTriCu == null
            && n.GiaTriMoi!.Contains("\"ten\":\"Phòng đơn\""))), Times.Once);
    }

    [Fact]
    public async Task DanhSach_NgayVietNamDoiSangKhoangUtc()
    {
        var tu = new DateTime(2026, 12, 31, 17, 0, 0);    // 00:00 ngày 01/01 giờ Việt Nam
        var den = new DateTime(2027, 1, 1, 17, 0, 0);
        var dong = new NhatKy { XayRaLucUtc = new DateTime(2027, 1, 1, 3, 0, 0) };
        _repo.Setup(r => r.DanhSachAsync(It.Is<LocNhatKy>(l => true),
                It.Is<DateTime?>(x => x == tu), It.Is<DateTime?>(x => x == den)))
            .ReturnsAsync(new KetQuaPhanTrang<NhatKy>(new[] { dong }, 1, 20, 1));
        var service = new NhatKyService(_repo.Object, Mock.Of<INguoiGoi>());

        var kq = await service.DanhSachAsync(
            new LocNhatKy { TuNgay = new DateOnly(2027, 1, 1), DenNgay = new DateOnly(2027, 1, 1) });

        Assert.Equal(DateTimeKind.Utc, kq.DuLieu.Single().XayRaLucUtc.Kind);
    }

    [Fact]
    public async Task DanhSach_SapXepLa_NemLoi400()
    {
        var service = new NhatKyService(_repo.Object, Mock.Of<INguoiGoi>());

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(
            () => service.DanhSachAsync(new LocNhatKy { SapXep = "hanhDong" }));

        Assert.Equal(400, loi.MaHttp);
    }
}
