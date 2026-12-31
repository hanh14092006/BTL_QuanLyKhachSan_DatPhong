using BLL;
using Model;
using Moq;

namespace HotelSystem.UnitTests;

public class DatPhongServiceTests
{
    // Đồng hồ giả: "bây giờ" là 10:00 ngày 01/01/2027 giờ Việt Nam
    internal class DongHoGia : TimeProvider
    {
        public DateTimeOffset Luc = new(2027, 1, 1, 3, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Luc;
    }

    // CSDL giả trong bộ nhớ: 1 loại phòng, 1 phòng
    internal class RepoGia : IDatPhongRepository, ILuuTruRepository
    {
        public readonly List<DatPhong> Don = new();
        public readonly List<DongPhong> Dong = new();
        public readonly List<KhoanPhieu> Khoan = new();
        public readonly List<ThanhToan> Thu = new();
        public readonly List<string> Khoa = new();
        private int _id;
        private int _khoanId;
        public readonly Dictionary<int, string> TrangThaiPhong = new() { [10] = "Trong", [11] = "Trong" };

        // Phần dùng cho nhận, trả phòng
        public Task<PhieuCuaDon?> LayPhieuTheoIdAsync(int phieuId) => Task.FromResult<PhieuCuaDon?>(
            Don.Any(d => d.Id == phieuId) ? new PhieuCuaDon(phieuId, phieuId, "DangMo") : null);
        public Task<bool> DoiTrangThaiDonAsync(int id, string tu, string sang)
        {
            var don = Don.First(d => d.Id == id);
            if (don.TrangThai != tu) return Task.FromResult(false);
            don.TrangThai = sang;
            return Task.FromResult(true);
        }
        public Task<bool> DoiTrangThaiPhongAsync(int phongId, string tu, string sang)
        {
            if (TrangThaiPhong[phongId] != tu) return Task.FromResult(false);
            TrangThaiPhong[phongId] = sang;
            return Task.FromResult(true);
        }
        public Task CapNhatGiayToAsync(int khachHangId, string loai, string so) => Task.CompletedTask;
        public Task GanPhongAsync(int chiTietId, int phongId, DateTime tu)
        {
            var dong = Dong.First(d => d.Id == chiTietId);
            (dong.PhongId, dong.TuNgay) = (phongId, tu);
            return Task.CompletedTask;
        }
        public Task DongDongPhongAsync(int chiTietId, DateTime? den)
        {
            var dong = Dong.First(d => d.Id == chiTietId);
            if (den is null) dong.DangHoatDong = false; else dong.DenNgay = den.Value;
            return Task.CompletedTask;
        }
        public Task ChuyenTienPhongAsync(int khoanId, int dongMoi, decimal gia, string moTa)
        {
            var k = Khoan.First(x => x.Id == khoanId);
            (k.ChiTietDatPhongId, k.DonGia, k.MoTa) = (dongMoi, gia, moTa);
            return Task.CompletedTask;
        }
        public Task CapNhatTongTienPhongAsync(int id, decimal tong) { Don.First(d => d.Id == id).TongTamTinh = tong; return Task.CompletedTask; }
        public Task<int?> ThemKhoanDichVuAsync(KhoanPhieu k) { k.Id = ++_khoanId; Khoan.Add(k); return Task.FromResult<int?>(k.Id); }
        public Task<bool> XoaKhoanAsync(int phieuId, int khoanId) => Task.FromResult(Khoan.RemoveAll(k => k.Id == khoanId) > 0);
        public bool PhienBanCu;
        public int SoPhong = 1;

        public Task<IReadOnlyDictionary<string, string>> LayCauHinhAsync() =>
            Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>());
        public Task<IReadOnlyList<LoaiPhong>> LayCacLoaiAsync() => Task.FromResult<IReadOnlyList<LoaiPhong>>(new[]
        {
            new LoaiPhong { Id = 1, Ten = "Deluxe", SoNguoiLonToiDa = 2, SoTreEmToiDa = 1, GiaCoBan = 800000 }
        });
        public Task<IReadOnlyList<Phong>> LayPhongBanDuocAsync(int loaiPhongId) =>
            Task.FromResult<IReadOnlyList<Phong>>(Enumerable.Range(0, SoPhong)
                .Select(i => new Phong { Id = 10 + i, LoaiPhongId = 1, SoPhong = $"10{i + 1}" }).ToList());
        public Task<IReadOnlyList<DongDangGiu>> LayDongDangGiuAsync(int loaiPhongId, DateTime tuUtc, DateTime denUtc) =>
            Task.FromResult<IReadOnlyList<DongDangGiu>>(Dong.Where(d => d.DangHoatDong && d.TuNgay < denUtc && d.DenNgay > tuUtc)
                .Select(d => new DongDangGiu(d.PhongId, d.TuNgay, d.DenNgay)).ToList());
        public Task<bool> KhoaLoaiPhongAsync(int loaiPhongId) { Khoa.Add($"loaiphong:{loaiPhongId}"); return Task.FromResult(true); }
        public Task<bool> KenhHopLeAsync(byte kenhId) => Task.FromResult(kenhId is >= 1 and <= 5);
        public Task<int?> TimTheoKhoaAsync(string k) => Task.FromResult(Don.FirstOrDefault(d => d.KhoaChongTrung == k)?.Id);
        public Task<KhachHang?> TimKhachTheoNguoiDungAsync(int nguoiDungId) => Task.FromResult<KhachHang?>(new KhachHang { Id = 5 });
        public Task<KhachHang?> TimKhachTheoTenSdtAsync(string hoTen, string sdt) => Task.FromResult<KhachHang?>(null);
        public Task<int> TaoKhachAsync(KhachHang k) => Task.FromResult(9);
        public Task<KetQuaPhanTrang<DatPhong>> DanhSachAsync(LocDatPhong loc, DateTime? tu, DateTime? den, int? chiCua) =>
            Task.FromResult(new KetQuaPhanTrang<DatPhong>(Don, 1, 20, Don.Count));
        public Task<DatPhong?> LayTheoIdAsync(int id)
        {
            var d = Don.FirstOrDefault(x => x.Id == id);
            if (d is not null) d.NguoiDungIdCuaKhach = d.KhachHangId == 5 ? 100 : null;
            // trả bản sao như CSDL thật
            return Task.FromResult(d is null ? null : (DatPhong?)new DatPhong
            {
                Id = d.Id, Ma = d.Ma, KhachHangId = d.KhachHangId, NguoiDungIdCuaKhach = d.NguoiDungIdCuaKhach,
                TrangThai = d.TrangThai, KieuDat = d.KieuDat, NgayNhanPhong = d.NgayNhanPhong,
                NgayTraPhong = d.NgayTraPhong, TienCoc = d.TienCoc, TongTamTinh = d.TongTamTinh
            });
        }
        public Task<IReadOnlyList<DongPhong>> LayDongPhongAsync(int id) =>
            Task.FromResult<IReadOnlyList<DongPhong>>(Dong.Where(d => d.DatPhongId == id).ToList());
        public Task<PhieuTinhTien?> LayPhieuAsync(int id) => Task.FromResult<PhieuTinhTien?>(new PhieuTinhTien { Id = id });
        public Task<IReadOnlyList<KhoanPhieu>> LayKhoanAsync(int phieuId) =>
            Task.FromResult<IReadOnlyList<KhoanPhieu>>(Khoan.Where(k => k.PhieuId == phieuId).ToList());
        public Task<IReadOnlyList<ThanhToan>> LayThanhToanAsync(int phieuId) =>
            Task.FromResult<IReadOnlyList<ThanhToan>>(Thu.Where(t => t.PhieuId == phieuId).ToList());
        public Task<int> ThemAsync(DatPhong don, int nam)
        {
            don.Id = ++_id;
            don.Ma = $"DP{nam}{don.Id:000000}";
            Don.Add(don);
            return Task.FromResult(don.Id);
        }
        public Task<int> ThemPhieuAsync(int datPhongId) => Task.FromResult(datPhongId);
        public Task<int> ThemDongPhongAsync(DongPhong d) { d.Id = Dong.Count + 1; Dong.Add(d); return Task.FromResult(d.Id); }
        public Task ThemKhoanAsync(KhoanPhieu k) { k.Id = ++_khoanId; k.LoaiPhongId = k.LoaiKhoan == "TienPhong" ? 1 : null; Khoan.Add(k); return Task.CompletedTask; }
        public Task ThemThanhToanAsync(ThanhToan t) { Thu.Add(t); return Task.CompletedTask; }
        public Task<bool> SuaAsync(DatPhong don)
        {
            var d = Don.First(x => x.Id == don.Id);
            (d.NgayNhanPhong, d.NgayTraPhong, d.TongTamTinh) = (don.NgayNhanPhong, don.NgayTraPhong, don.TongTamTinh);
            return Task.FromResult(!PhienBanCu);
        }
        public Task NgungDongPhongAsync(int id) { Dong.Where(d => d.DatPhongId == id).ToList().ForEach(d => d.DangHoatDong = false); return Task.CompletedTask; }
        public Task XoaKhoanTienPhongAsync(int phieuId) { Khoan.RemoveAll(k => k.PhieuId == phieuId && k.LoaiKhoan == "TienPhong"); return Task.CompletedTask; }
        public Task<bool> HuyAsync(int id, string lyDo, decimal phi) { Don.First(d => d.Id == id).TrangThai = "DaHuy"; return Task.FromResult(true); }
        public Task DongPhieuAsync(int phieuId) => Task.CompletedTask;
    }

    private readonly RepoGia _repo = new();
    private readonly DongHoGia _dongHo = new();
    private readonly List<BangGia> _bangGia = new();
    private readonly Mock<IThongBaoDatPhong> _thongBao = new();

    private DatPhongService TaoService()
    {
        var bangGia = new Mock<IBangGiaRepository>();
        bangGia.Setup(r => r.LayApDungAsync(It.Is<int>(x => x > 0))).ReturnsAsync(_bangGia);
        return new DatPhongService(_repo, bangGia.Object, Mock.Of<IKhachHangRepository>(), Mock.Of<INguoiDungRepository>(),
            Mock.Of<INhatKy>(), Mock.Of<INguoiGoi>(), _thongBao.Object, _dongHo);
    }

    private static DateTimeOffset Ngay(int ngay) => new(2027, 1, ngay, 14, 0, 0, TimeSpan.FromHours(7));

    private static TaoDatPhongRequest YeuCau(int tu = 10, int den = 12, decimal coc = 0) => new()
    {
        KhachHang = new KhachDatRequest { HoTen = "Nguyễn Văn A", SoDienThoai = "0900000000" },
        KenhId = 1, NgayNhanPhong = Ngay(tu), NgayTraPhong = Ngay(den), SoNguoiLon = 2,
        CacPhong = new() { new PhongDatRequest { LoaiPhongId = 1 } },
        TienCoc = coc, PhuongThucCoc = coc > 0 ? "TienMat" : null
    };

    [Fact]
    public void Don_tra_truoc_va_don_nhan_sau_cung_ngay_khong_tinh_la_trung()
    {
        var goc = new DateTime(2027, 1, 1);
        var dong = new[]
        {
            new DongDangGiu(null, goc, goc.AddHours(5)),
            new DongDangGiu(null, goc.AddHours(7), goc.AddHours(10))
        };
        Assert.Equal(1, TinhPhongTrong.SoBanCungLuc(dong, goc, goc.AddHours(12)));
        Assert.Equal(0, TinhPhongTrong.SoBanCungLuc(dong, goc.AddHours(5), goc.AddHours(7)));
    }

    [Fact]
    public async Task Dat_thanh_cong_chot_gia_tung_dem_va_ghi_tien_coc()
    {
        var don = await TaoService().TaoAsync(YeuCau(coc: 500000), null, null);

        Assert.Equal("DP2027000001", don.Ma);
        Assert.Equal(1600000m, don.TongTamTinh);
        Assert.Equal(2, don.CacDem.Count);
        Assert.Equal(500000m, don.Phieu.DaThu);
        Assert.Equal(12, don.NgayTraPhong.Hour);   // giờ trả chuẩn
        Assert.Contains("loaiphong:1", string.Join(",", _repo.Khoa));
    }

    [Fact]
    public async Task Phong_cuoi_cung_da_co_nguoi_dat_thi_bao_het_phong()
    {
        var service = TaoService();
        await service.TaoAsync(YeuCau(10, 12), null, null);

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => service.TaoAsync(YeuCau(11, 13), null, null));

        Assert.Equal("HET_PHONG", loi.MaLoi);
        Assert.Single(_repo.Don);
    }

    [Fact]
    public async Task Dat_noi_tiep_ngay_tra_van_duoc()
    {
        var service = TaoService();
        await service.TaoAsync(YeuCau(10, 12), null, null);

        await service.TaoAsync(YeuCau(12, 13), null, null);

        Assert.Equal(2, _repo.Don.Count);
    }

    [Fact]
    public async Task Gui_lai_cung_Idempotency_Key_chi_tao_mot_don()
    {
        var service = TaoService();
        var lan1 = await service.TaoAsync(YeuCau(), "abc", null);
        var lan2 = await service.TaoAsync(YeuCau(), "abc", null);

        Assert.Equal(lan1.Id, lan2.Id);
        Assert.Single(_repo.Don);
    }

    [Fact]
    public async Task Qua_suc_chua_thi_422()
    {
        var yeuCau = YeuCau();
        yeuCau.SoNguoiLon = 3;

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => TaoService().TaoAsync(yeuCau, null, null));

        Assert.Equal("QUA_SUC_CHUA", loi.MaLoi);
    }

    [Fact]
    public async Task Khach_tu_dat_khong_duoc_tu_ghi_tien_coc()
    {
        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => TaoService().TaoAsync(YeuCau(coc: 500000), null, 100));

        Assert.Equal("KHONG_DUOC_GHI_COC", loi.MaLoi);
    }

    [Fact]
    public async Task Khach_xem_don_cua_nguoi_khac_thi_404()
    {
        var service = TaoService();
        var don = await service.TaoAsync(YeuCau(), null, null);

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => service.LayTheoIdAsync(don.Id, 100));

        Assert.Equal(404, loi.MaHttp);
    }

    [Fact]
    public async Task Huy_som_khong_mat_phi_va_duoc_hoan_coc()
    {
        var service = TaoService();
        var don = await service.TaoAsync(YeuCau(coc: 500000), null, null);

        var kq = await service.HuyAsync(don.Id, new HuyDatPhongRequest { LyDo = "Đổi lịch" }, null);

        Assert.Equal(0m, kq.PhiHuy);
        Assert.Equal(500000m, kq.TienHoan);
    }

    [Fact]
    public async Task Huy_sat_gio_mat_phi_dem_dau()
    {
        var service = TaoService();
        var don = await service.TaoAsync(YeuCau(coc: 1000000), null, null);
        _dongHo.Luc = Ngay(9);   // còn 24 giờ

        var kq = await service.HuyAsync(don.Id, new HuyDatPhongRequest { LyDo = "Bận" }, null);

        Assert.Equal(800000m, kq.PhiHuy);
        Assert.Equal(200000m, kq.TienHoan);
    }

    [Fact]
    public async Task Sua_don_giu_gia_dem_cu_chi_dem_moi_tinh_gia_moi()
    {
        var service = TaoService();
        var don = await service.TaoAsync(YeuCau(10, 12), null, null);
        _bangGia.Add(new BangGia
        {
            Id = 1, LoaiPhongId = 1, Ten = "Giá mới", KieuGia = "TheoDem", Gia = 1000000, DangHoatDong = true
        });

        var moi = await service.SuaAsync(don.Id, new SuaDatPhongRequest
        {
            NgayNhanPhong = Ngay(10), NgayTraPhong = Ngay(13), SoNguoiLon = 2,
            CacPhong = new() { new PhongDatRequest { LoaiPhongId = 1 } }, PhienBanDong = new byte[8]
        }, null);

        Assert.Equal(800000m * 2 + 1000000m, moi.TongTamTinh);
    }

    private static SuaDatPhongRequest Sua(int tu, int den) => new()
    {
        NgayNhanPhong = Ngay(tu), NgayTraPhong = Ngay(den), SoNguoiLon = 2,
        CacPhong = new() { new PhongDatRequest { LoaiPhongId = 1 } }, PhienBanDong = new byte[8]
    };

    private void KiemTraDaGui(SuKienDatPhong suKien) =>
        _thongBao.Verify(t => t.GuiAsync(It.Is<DatPhongChiTiet>(d => true), suKien), Times.Once);

    [Fact]
    public async Task Dat_Sua_Huy_DeuGuiEmail()
    {
        var service = TaoService();
        var don = await service.TaoAsync(YeuCau(), null, null);
        await service.SuaAsync(don.Id, Sua(10, 13), null);
        await service.HuyAsync(don.Id, new HuyDatPhongRequest { LyDo = "Bận" }, null);

        KiemTraDaGui(SuKienDatPhong.XacNhan);
        KiemTraDaGui(SuKienDatPhong.CapNhat);
        KiemTraDaGui(SuKienDatPhong.Huy);
    }

    [Theory]
    [InlineData(10, 10, 0, "KHOANG_NGAY_SAI")]       // không có đêm nào
    [InlineData(10, 12, 1700000, "COC_QUA_LON")]     // cọc hơn tiền phòng
    public async Task Dat_DuLieuSai_NemDungMaLoi(int tu, int den, int coc, string maLoi)
    {
        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => TaoService().TaoAsync(YeuCau(tu, den, coc), null, null));

        Assert.Equal(maLoi, loi.MaLoi);
        Assert.Empty(_repo.Don);
    }

    [Fact]
    public async Task Dat_NgayDaQua_NemLoi422()
    {
        _dongHo.Luc = Ngay(20);

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => TaoService().TaoAsync(YeuCau(), null, null));

        Assert.Equal("NGAY_DA_QUA", loi.MaLoi);
    }

    [Fact]
    public async Task Dat_TheoGioChuaCoGia_NemLoi422()
    {
        var yeuCau = YeuCau();
        yeuCau.KieuDat = "TheoGio";
        yeuCau.NgayTraPhong = Ngay(10).AddHours(3);

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => TaoService().TaoAsync(yeuCau, null, null));

        Assert.Equal("CHUA_CO_GIA_GIO", loi.MaLoi);
    }

    [Fact]
    public async Task Dat_PhongCuTheDangCoNguoi_BiTuChoi()
    {
        _repo.SoPhong = 2;   // loại phòng còn chỗ, nhưng đúng phòng 101 thì đã bị giữ
        var service = TaoService();
        var yeuCau = YeuCau();
        yeuCau.CacPhong[0].PhongId = 10;
        await service.TaoAsync(yeuCau, null, null);

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => service.TaoAsync(yeuCau, null, null));

        Assert.Equal("TRUNG_PHONG", loi.MaLoi);
    }

    [Fact]
    public async Task TimPhongTrong_HetPhongThiKhongTraLoaiDo()
    {
        var service = TaoService();
        var tim = new TimPhongRequest { TuNgay = Ngay(10), DenNgay = Ngay(12), SoNguoiLon = 2 };
        var truoc = await service.TimPhongTrongAsync(tim);
        await service.TaoAsync(YeuCau(), null, null);

        var sau = await service.TimPhongTrongAsync(tim);

        Assert.Equal(1, truoc.Single().SoPhongTrong);
        Assert.Empty(sau);
    }

    [Fact]
    public async Task Sua_PhienBanCu_NemLoi409()
    {
        var service = TaoService();
        var don = await service.TaoAsync(YeuCau(), null, null);
        _repo.PhienBanCu = true;

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(() => service.SuaAsync(don.Id, Sua(10, 13), null));

        Assert.Equal("DA_BI_SUA", loi.MaLoi);
    }

    [Theory]
    [InlineData("DaNhanPhong")]
    [InlineData("DaHuy")]
    public async Task Huy_DonKhongConHuyDuoc_NemLoi422(string trangThai)
    {
        var service = TaoService();
        var don = await service.TaoAsync(YeuCau(), null, null);
        _repo.Don[0].TrangThai = trangThai;

        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(
            () => service.HuyAsync(don.Id, new HuyDatPhongRequest { LyDo = "Bận" }, null));

        Assert.Equal(422, loi.MaHttp);
    }
}
