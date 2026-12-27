using BLL;
using Model;
using Moq;
using Xunit;

namespace HotelSystem.UnitTests;

public class LoaiPhongServiceTests
{
    [Fact]
    public async Task LayTheoId_KhongCo_NemLoi404()
    {
        // Repository giả: không cần SQL Server
        var repo = new Mock<ILoaiPhongRepository>();
        repo.Setup(r => r.LayTheoIdAsync(99)).ReturnsAsync((LoaiPhong?)null);
        var service = new LoaiPhongService(repo.Object, Mock.Of<INhatKy>());

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => service.LayTheoIdAsync(99));

        Assert.Equal(404, loi.MaHttp);
    }
}
