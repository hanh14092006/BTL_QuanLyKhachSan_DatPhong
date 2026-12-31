using BLL;
using Model;
using Moq;

namespace HotelSystem.UnitTests;

public class LuuTruServiceTests
{
    private readonly DatPhongServiceTests.RepoGia _repo = new() { SoPhong = 2 };
    private readonly DatPhongServiceTests.DongHoGia _dongHo = new();
    private readonly Mock<IPhongRepository> _phong = new();
    private readonly Mock<IDichVuRepository> _dichVu = new();
    private readonly DatPhongService _datPhong;
    private readonly LuuTruService _service;

    public LuuTruServiceTests()
    {
        _phong.Setup(r => r.LayTheoIdAsync(10)).ReturnsAsync(new Phong { Id = 10, LoaiPhongId = 1, SoPhong = "101" });
        _phong.Setup(r => r.LayTheoIdAsync(11)).ReturnsAsync(new Phong { Id = 11, LoaiPhongId = 1, SoPhong = "102" });
        _dichVu.Setup(r => r.LayTheoIdAsync(3)).ReturnsAsync(new DichVu
        {
            Id = 3, Ten = "Nước suối", NhomDichVu = "Minibar", DonGia = 15000, DangHoatDong = true
        });
        var giaMock = new Mock<IBangGiaRepository>();
        giaMock.Setup(r => r.LayApDungAsync(It.Is<int>(x => x > 0))).ReturnsAsync(new List<BangGia>());
        var bangGia = giaMock.Object;
        _datPhong = new DatPhongService(_repo, bangGia, Mock.Of<IKhachHangRepository>(), Mock.Of<INguoiDungRepository>(),
            Mock.Of<INhatKy>(), Mock.Of<INguoiGoi>(), Mock.Of<IThongBaoDatPhong>(), _dongHo);
        _service = new LuuTruService(_repo, _repo, _datPhong, _phong.Object, _dichVu.Object, bangGia,
            Mock.Of<INhatKy>(), Mock.Of<INguoiGoi>(), Mock.Of<IThongBaoDatPhong>(), _dongHo);
    }

    private static DateTimeOffset Luc(int ngay, int gio) => new(2027, 1, ngay, gio, 0, 0, TimeSpan.FromHours(7));

    // Đặt phòng 10→12/01, chưa nhận
    private Task<DatPhongChiTiet> DatAsync() => _datPhong.TaoAsync(new TaoDatPhongRequest
    {
        KhachHang = new KhachDatRequest { HoTen = "A", SoDienThoai = "09" }, KenhId = 1,
        NgayNhanPhong = Luc(10, 14), NgayTraPhong = Luc(12, 12), SoNguoiLon = 2,
        CacPhong = new() { new PhongDatRequest { LoaiPhongId = 1 } }
    }, null, null);

    private static NhanPhongRequest Gan(DatPhongChiTiet don, int phongId = 10) => new()
    {
        LoaiGiayTo = "CCCD", SoGiayTo = "0123",
        CacPhong = new() { new GanPhongRequest { ChiTietId = don.CacPhong[0].Id, PhongId = phongId } }
    };

    private async Task<DatPhongChiTiet> DangOAsync()
    {
        var don = await DatAsync();
        _dongHo.Luc = Luc(10, 14);
        return await _service.NhanPhongAsync(don.Id, Gan(don));
    }

    [Fact]
    public async Task NhanPhong_DonChuyenDangO_PhongChuyenDangO()
    {
        var don = await DangOAsync();

        Assert.Equal("DaNhanPhong", don.TrangThai);
        Assert.Equal("DangO", _repo.TrangThaiPhong[10]);
    }

    [Fact]
    public async Task NhanPhong_TruocNgay_NemLoi422()
    {
        var don = await DatAsync();

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => _service.NhanPhongAsync(don.Id, Gan(don)));

        Assert.Equal("CHUA_DEN_NGAY", loi.MaLoi);
    }

    [Fact]
    public async Task NhanPhong_PhongDangDon_NemLoi409()
    {
        var don = await DatAsync();
        _dongHo.Luc = Luc(10, 14);
        _repo.TrangThaiPhong[10] = "DangDon";

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => _service.NhanPhongAsync(don.Id, Gan(don)));

        Assert.Equal("PHONG_CHUA_SAN_SANG", loi.MaLoi);
    }

    [Fact]
    public async Task ChuyenPhong_PhongCuChoDon_DongCuDongLai()
    {
        var don = await DangOAsync();
        _dongHo.Luc = Luc(11, 9);

        var moi = await _service.ChuyenPhongAsync(don.Id,
            new ChuyenPhongRequest { ChiTietId = don.CacPhong[0].Id, PhongMoiId = 11 });

        Assert.Equal("DangDon", _repo.TrangThaiPhong[10]);
        Assert.Equal("DangO", _repo.TrangThaiPhong[11]);
        Assert.Equal(2, moi.CacPhong.Count);
        Assert.Equal(1600000m, moi.TongTamTinh);   // cùng loại phòng nên giá không đổi
    }

    [Fact]
    public async Task Minibar_CongVaoPhieu_XoaDuoc_NhungKhongXoaTienPhong()
    {
        var don = await DangOAsync();

        var kq = await _service.ThemKhoanAsync(don.PhieuId, new ThemKhoanRequest { DichVuId = 3, SoLuong = 2 });
        Assert.Equal(1630000m, kq.TongCacKhoanChuaVat);

        var tienPhong = _repo.Khoan.First(k => k.LoaiKhoan == "TienPhong").Id;
        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(
            () => _service.XoaKhoanAsync(don.PhieuId, tienPhong, new XoaKhoanRequest { LyDo = "nhầm" }));
        Assert.Equal("KHONG_XOA_TIEN_PHONG", loi.MaLoi);

        await _service.XoaKhoanAsync(don.PhieuId, kq.KhoanId, new XoaKhoanRequest { LyDo = "nhầm" });
        Assert.Equal(2, _repo.Khoan.Count);
    }

    [Fact]
    public async Task Minibar_ChuaNhanPhong_NemLoi422()
    {
        var don = await DatAsync();

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(
            () => _service.ThemKhoanAsync(don.PhieuId, new ThemKhoanRequest { DichVuId = 3, SoLuong = 1 }));

        Assert.Equal(422, loi.MaHttp);
    }

    [Fact]
    public async Task TraPhong_DungGio_TinhVatVaPhongChoDon()
    {
        var don = await DangOAsync();
        _dongHo.Luc = Luc(12, 12);

        var kq = await _service.TraPhongAsync(don.Id, new TraPhongRequest());

        Assert.Equal(0m, kq.PhuThuTraMuon);
        Assert.Equal(1760000m, kq.TongTien);      // 1.600.000 + VAT 10%
        Assert.Equal("DangDon", _repo.TrangThaiPhong[10]);
    }

    [Theory]
    [InlineData(14, 200000)]   // muộn 2 giờ
    [InlineData(23, 800000)]   // muộn 11 giờ, không quá một đêm
    public async Task TraPhong_Muon_CoPhuThu(int gio, int phuThu)
    {
        var don = await DangOAsync();
        _dongHo.Luc = Luc(12, gio);

        var kq = await _service.TraPhongAsync(don.Id, new TraPhongRequest());

        Assert.Equal((decimal)phuThu, kq.PhuThuTraMuon);
    }

    [Fact]
    public async Task TraPhong_Som_NhaPhongTuLucTra()
    {
        var don = await DangOAsync();
        _dongHo.Luc = Luc(11, 8);

        await _service.TraPhongAsync(don.Id, new TraPhongRequest());

        Assert.Equal(Luc(11, 8).UtcDateTime, _repo.Dong[0].DenNgay);
    }

    [Fact]
    public async Task VangLai_TaoDonVaNhanPhongLuon()
    {
        _dongHo.Luc = Luc(10, 10);
        var don = await _service.NhanVangLaiAsync(new NhanPhongVangLaiRequest
        {
            KhachHang = new KhachDatRequest { HoTen = "B", SoDienThoai = "08" },
            NgayNhanPhong = Luc(10, 14), NgayTraPhong = Luc(11, 12), SoNguoiLon = 1,
            CacPhong = new() { new PhongDatRequest { LoaiPhongId = 1, PhongId = 11 } },
            LoaiGiayTo = "CCCD", SoGiayTo = "1"
        }, null);

        Assert.Equal("DaNhanPhong", don.TrangThai);
        Assert.Equal("DangO", _repo.TrangThaiPhong[11]);
    }

    [Fact]
    public async Task VangLai_DenSauGioNhan_GiuPhongTuLucVao()
    {
        _dongHo.Luc = Luc(10, 17);

        await _service.NhanVangLaiAsync(new NhanPhongVangLaiRequest
        {
            KhachHang = new KhachDatRequest { HoTen = "C", SoDienThoai = "07" },
            NgayNhanPhong = Luc(10, 14), NgayTraPhong = Luc(11, 12), SoNguoiLon = 1,
            CacPhong = new() { new PhongDatRequest { LoaiPhongId = 1, PhongId = 10 } },
            LoaiGiayTo = "CCCD", SoGiayTo = "2"
        }, null);

        Assert.Equal(Luc(10, 17).UtcDateTime, _repo.Dong[0].TuNgay);
    }
}
