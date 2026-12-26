using Model;

namespace BLL;

public class XacThucService
{
    private readonly INguoiDungRepository _repo;
    private readonly IBamMatKhau _bam;
    private readonly ITaoToken _token;
    private readonly IGuiEmail _email;

    public XacThucService(INguoiDungRepository repo, IBamMatKhau bam, ITaoToken token, IGuiEmail email)
    {
        _repo = repo;
        _bam = bam;
        _token = token;
        _email = email;
    }

    public async Task<NguoiDungDto> DangKyAsync(DangKyRequest yeuCau)
    {
        var email = yeuCau.Email.Trim().ToLowerInvariant();
        if (await _repo.TimTheoEmailAsync(email) is not null)
            throw new LoiNghiepVu(409, "TRUNG_EMAIL", "Email này đã được đăng ký.");

        var nguoiDung = new NguoiDung
        {
            VaiTroId = 4,   // tự đăng ký thì luôn là KhachHang, client không được chọn vai trò
            VaiTro = "KhachHang",
            Email = email,
            MatKhauBam = _bam.Bam(yeuCau.MatKhau),
            HoTen = yeuCau.HoTen.Trim(),
            SoDienThoai = yeuCau.SoDienThoai?.Trim()
        };
        nguoiDung.Id = await _repo.TaoKhachAsync(nguoiDung);
        return SangDto(nguoiDung);
    }

    public async Task<DangNhapResponse> DangNhapAsync(DangNhapRequest yeuCau)
    {
        var nguoiDung = await _repo.TimTheoEmailAsync(yeuCau.Email.Trim().ToLowerInvariant());
        var dungMatKhau = _bam.KiemTra(yeuCau.MatKhau, nguoiDung?.MatKhauBam);

        // Một thông báo chung, để người ngoài không dò được email nào có tài khoản
        if (nguoiDung is null || !dungMatKhau || !nguoiDung.DangHoatDong)
            throw new LoiNghiepVu(401, "SAI_DANG_NHAP", "Email hoặc mật khẩu không đúng.");

        var (accessToken, hetHan) = _token.TaoAccessToken(nguoiDung);
        var (maLamMoi, maBam, maHetHan) = _token.TaoMaLamMoi();
        await _repo.LuuMaLamMoiAsync(nguoiDung.Id, maBam, maHetHan);

        return new DangNhapResponse(accessToken, maLamMoi, hetHan, SangDto(nguoiDung));
    }

    public async Task<DangNhapResponse> LamMoiAsync(string maCu)
    {
        var (maMoi, maBamMoi, hetHanMa) = _token.TaoMaLamMoi();
        var id = await _repo.XoayMaLamMoiAsync(_token.BamMa(maCu), maBamMoi, hetHanMa);
        var nguoiDung = id is null ? null : await _repo.TimTheoIdAsync(id.Value);
        if (nguoiDung is null || !nguoiDung.DangHoatDong)
            throw new LoiNghiepVu(401, "PHIEN_HET_HAN", "Phiên đăng nhập không còn hiệu lực.");

        var (accessToken, hetHan) = _token.TaoAccessToken(nguoiDung);
        return new DangNhapResponse(accessToken, maMoi, hetHan, SangDto(nguoiDung));
    }

    public Task DangXuatAsync(string maLamMoi) => _repo.ThuHoiMaLamMoiAsync(_token.BamMa(maLamMoi));

    public async Task QuenMatKhauAsync(string email)
    {
        var nguoiDung = await _repo.TimTheoEmailAsync(email.Trim().ToLowerInvariant());
        // Không có tài khoản thì im lặng, để không lộ email nào đã đăng ký
        if (nguoiDung is null || !nguoiDung.DangHoatDong) return;

        var (ma, maBam, _) = _token.TaoMaLamMoi();   // chuỗi ngẫu nhiên, hạn riêng 30 phút
        await _repo.LuuMaDatLaiAsync(nguoiDung.Id, maBam, DateTime.UtcNow.AddMinutes(30));
        await _email.GuiAsync(nguoiDung.Email, "Đặt lại mật khẩu",
            $"Mã đặt lại mật khẩu (dùng một lần, hết hạn sau 30 phút):\n\n{ma}\n\nNếu bạn không yêu cầu, hãy bỏ qua thư này.");
    }

    public async Task DatLaiMatKhauAsync(DatLaiMatKhauRequest yeuCau)
    {
        var thanhCong = await _repo.DatLaiMatKhauAsync(_token.BamMa(yeuCau.Ma.Trim()), _bam.Bam(yeuCau.MatKhauMoi));
        if (!thanhCong)
            throw new LoiNghiepVu(400, "MA_KHONG_HOP_LE", "Mã đặt lại không đúng, đã dùng hoặc đã hết hạn.");
    }

    public async Task<NguoiDungDto> LayToiAsync(int id) =>
        SangDto(await _repo.TimTheoIdAsync(id)
                ?? throw LoiNghiepVu.KhongTimThay("Tài khoản không còn tồn tại."));

    private static NguoiDungDto SangDto(NguoiDung n) => new(n.Id, n.Email, n.HoTen, n.VaiTro);
}
