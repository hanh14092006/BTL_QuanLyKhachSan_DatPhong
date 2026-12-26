using Model;

namespace BLL;

public class XacThucService
{
    private readonly INguoiDungRepository _repo;
    private readonly IBamMatKhau _bam;
    private readonly ITaoToken _token;

    public XacThucService(INguoiDungRepository repo, IBamMatKhau bam, ITaoToken token)
    {
        _repo = repo;
        _bam = bam;
        _token = token;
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

    public async Task<NguoiDungDto> LayToiAsync(int id) =>
        SangDto(await _repo.TimTheoIdAsync(id)
                ?? throw LoiNghiepVu.KhongTimThay("Tài khoản không còn tồn tại."));

    private static NguoiDungDto SangDto(NguoiDung n) => new(n.Id, n.Email, n.HoTen, n.VaiTro);
}
