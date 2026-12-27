using BLL;
using Model;
using Xunit;

namespace HotelSystem.UnitTests;

public class XacThucServiceTests
{
    // Đồ giả: chỉ ghi lại được gọi gì và trả về giá trị đặt sẵn, không cần SQL hay SMTP
    private readonly RepoGia _repo = new();
    private readonly EmailGia _email = new();
    private readonly XacThucService _service;

    public XacThucServiceTests() =>
        _service = new XacThucService(_repo, new BamGia(), new TokenGia(), _email);

    private static NguoiDung Khach(bool dangHoatDong = true) => new()
    {
        Id = 7, VaiTroId = 4, VaiTro = "KhachHang", Email = "a@hotel.local",
        HoTen = "A", MatKhauBam = "bam:Matkhau123", DangHoatDong = dangHoatDong
    };

    private static async Task<LoiNghiepVu> MongLoi(Func<Task> hanhDong, int maHttp)
    {
        var loi = await Assert.ThrowsAsync<LoiNghiepVu>(hanhDong);
        Assert.Equal(maHttp, loi.MaHttp);
        return loi;
    }

    // ----- Đăng ký -----

    [Fact]
    public async Task DangKy_HopLe_LuonLaKhachHang_ChuanHoaEmail_BamMatKhau()
    {
        var kq = await _service.DangKyAsync(new DangKyRequest
            { Email = "  A@Hotel.Local ", MatKhau = "Matkhau123", HoTen = " A " });

        Assert.Equal("KhachHang", kq.VaiTro);
        Assert.Equal("a@hotel.local", kq.Email);
        Assert.Equal(4, _repo.DaTao!.VaiTroId);
        Assert.Equal("bam:Matkhau123", _repo.DaTao.MatKhauBam);
    }

    [Fact]
    public async Task DangKy_TrungEmail_NemLoi409()
    {
        _repo.NguoiDung = Khach();

        await MongLoi(() => _service.DangKyAsync(new DangKyRequest
            { Email = "a@hotel.local", MatKhau = "Matkhau123", HoTen = "B" }), 409);

        Assert.Null(_repo.DaTao);
    }

    // ----- Đăng nhập -----

    [Fact]
    public async Task DangNhap_Dung_TraToken_VaChiLuuBanBam()
    {
        _repo.NguoiDung = Khach();

        var kq = await _service.DangNhapAsync(new DangNhapRequest
            { Email = "a@hotel.local", MatKhau = "Matkhau123" });

        Assert.Equal("access-7", kq.AccessToken);
        Assert.Equal("ma-moi", kq.RefreshToken);
        Assert.Equal("bam(ma-moi)", _repo.MaLamMoiDaLuu);
    }

    [Theory]
    [InlineData("a@hotel.local", "sai-mat-khau", true)]    // sai mật khẩu
    [InlineData("la@hotel.local", "Matkhau123", true)]     // email không tồn tại
    [InlineData("a@hotel.local", "Matkhau123", false)]     // tài khoản bị khoá
    public async Task DangNhap_KhongHopLe_NemCungMotLoi401(string email, string matKhau, bool dangHoatDong)
    {
        _repo.NguoiDung = Khach(dangHoatDong);

        var loi = await MongLoi(() => _service.DangNhapAsync(
            new DangNhapRequest { Email = email, MatKhau = matKhau }), 401);

        Assert.Equal("SAI_DANG_NHAP", loi.MaLoi);
        Assert.Null(_repo.MaLamMoiDaLuu);
    }

    // ----- Làm mới, đăng xuất -----

    [Fact]
    public async Task LamMoi_MaHopLe_TraCapTokenMoi()
    {
        _repo.NguoiDung = Khach();
        _repo.KetQuaXoay = 7;

        var kq = await _service.LamMoiAsync("ma-cu");

        Assert.Equal("bam(ma-cu)", _repo.MaCuDaDung);
        Assert.Equal("ma-moi", kq.RefreshToken);
    }

    [Fact]
    public async Task LamMoi_MaKhongHopLe_NemLoi401()
    {
        _repo.NguoiDung = Khach();
        _repo.KetQuaXoay = null;

        await MongLoi(() => _service.LamMoiAsync("ma-cu"), 401);
    }

    [Fact]
    public async Task LamMoi_TaiKhoanBiKhoa_NemLoi401()
    {
        _repo.NguoiDung = Khach(dangHoatDong: false);
        _repo.KetQuaXoay = 7;

        await MongLoi(() => _service.LamMoiAsync("ma-cu"), 401);
    }

    [Fact]
    public async Task DangXuat_ThuHoiTheoBanBam()
    {
        await _service.DangXuatAsync("ma-cu");

        Assert.Equal("bam(ma-cu)", _repo.MaDaThuHoi);
    }

    // ----- Quên và đặt lại mật khẩu -----

    [Fact]
    public async Task QuenMatKhau_CoTaiKhoan_GuiThu_MaHetHanSau30Phut()
    {
        _repo.NguoiDung = Khach();

        await _service.QuenMatKhauAsync("A@hotel.local");

        Assert.Equal("a@hotel.local", _email.NguoiNhan);
        Assert.Contains("ma-moi", _email.NoiDung);
        Assert.Equal("bam(ma-moi)", _repo.MaDatLaiDaLuu);
        Assert.InRange((_repo.HanDatLai - DateTime.UtcNow).TotalMinutes, 29, 30);
    }

    [Fact]
    public async Task QuenMatKhau_EmailKhongTonTai_KhongGuiGi()
    {
        await _service.QuenMatKhauAsync("la@hotel.local");

        Assert.Null(_email.NguoiNhan);
        Assert.Null(_repo.MaDatLaiDaLuu);
    }

    [Fact]
    public async Task DatLaiMatKhau_MaDung_LuuMatKhauDaBam()
    {
        _repo.KetQuaDatLai = true;

        await _service.DatLaiMatKhauAsync(new DatLaiMatKhauRequest { Ma = " ma-cu ", MatKhauMoi = "Matkhau456" });

        Assert.Equal(("bam(ma-cu)", "bam:Matkhau456"), _repo.DaDatLai);
    }

    [Fact]
    public async Task DatLaiMatKhau_MaSai_NemLoi400()
    {
        _repo.KetQuaDatLai = false;

        await MongLoi(() => _service.DatLaiMatKhauAsync(
            new DatLaiMatKhauRequest { Ma = "sai", MatKhauMoi = "Matkhau456" }), 400);
    }

    [Fact]
    public async Task LayToi_KhongConTaiKhoan_NemLoi404() =>
        await MongLoi(() => _service.LayToiAsync(99), 404);

    // ----- Đồ giả -----

    private class RepoGia : INguoiDungRepository
    {
        public NguoiDung? NguoiDung;
        public int? KetQuaXoay;
        public bool KetQuaDatLai;

        public NguoiDung? DaTao;
        public string? MaLamMoiDaLuu, MaCuDaDung, MaDaThuHoi, MaDatLaiDaLuu;
        public DateTime HanDatLai;
        public (string, string) DaDatLai;

        public Task<NguoiDung?> TimTheoEmailAsync(string email) =>
            Task.FromResult(NguoiDung?.Email == email ? NguoiDung : null);
        public Task<NguoiDung?> TimTheoIdAsync(int id) =>
            Task.FromResult(NguoiDung?.Id == id ? NguoiDung : null);
        public Task<int> TaoKhachAsync(NguoiDung nguoiDung)
        {
            DaTao = nguoiDung;
            return Task.FromResult(10);
        }
        public Task LuuMaLamMoiAsync(int nguoiDungId, string maBam, DateTime hetHanUtc)
        {
            MaLamMoiDaLuu = maBam;
            return Task.CompletedTask;
        }
        public Task<int?> XoayMaLamMoiAsync(string maBamCu, string maBamMoi, DateTime hetHanUtc)
        {
            MaCuDaDung = maBamCu;
            return Task.FromResult(KetQuaXoay);
        }
        public Task ThuHoiMaLamMoiAsync(string maBam)
        {
            MaDaThuHoi = maBam;
            return Task.CompletedTask;
        }
        public Task LuuMaDatLaiAsync(int nguoiDungId, string maBam, DateTime hetHanUtc)
        {
            MaDatLaiDaLuu = maBam;
            HanDatLai = hetHanUtc;
            return Task.CompletedTask;
        }
        public Task<bool> DatLaiMatKhauAsync(string maBam, string matKhauBam)
        {
            DaDatLai = (maBam, matKhauBam);
            return Task.FromResult(KetQuaDatLai);
        }
    }

    private class BamGia : IBamMatKhau
    {
        public string Bam(string matKhau) => "bam:" + matKhau;
        public bool KiemTra(string matKhau, string? matKhauBam) => matKhauBam == "bam:" + matKhau;
    }

    private class TokenGia : ITaoToken
    {
        public (string Token, DateTime HetHanUtc) TaoAccessToken(NguoiDung n) =>
            ($"access-{n.Id}", DateTime.UtcNow.AddMinutes(15));
        public (string Ma, string MaBam, DateTime HetHanUtc) TaoMaLamMoi() =>
            ("ma-moi", "bam(ma-moi)", DateTime.UtcNow.AddDays(7));
        public string BamMa(string ma) => $"bam({ma})";
    }

    private class EmailGia : IGuiEmail
    {
        public string? NguoiNhan;
        public string NoiDung = "";

        public Task GuiAsync(string nguoiNhan, string tieuDe, string noiDung)
        {
            NguoiNhan = nguoiNhan;
            NoiDung = noiDung;
            return Task.CompletedTask;
        }
    }
}
