using Model;

namespace BLL;

// BLL nói "tôi cần những việc này"; DAL sẽ làm.
public interface INguoiDungRepository
{
    Task<NguoiDung?> TimTheoEmailAsync(string email);
    Task<NguoiDung?> TimTheoIdAsync(int id);
    Task<int> TaoKhachAsync(NguoiDung nguoiDung);
    Task LuuMaLamMoiAsync(int nguoiDungId, string maBam, DateTime hetHanUtc);

    // Dùng mã làm mới cũ (chỉ một lần) và lưu mã mới. Trả null nếu mã cũ không hợp lệ.
    Task<int?> XoayMaLamMoiAsync(string maBamCu, string maBamMoi, DateTime hetHanUtc);
    Task ThuHoiMaLamMoiAsync(string maBam);
    Task LuuMaDatLaiAsync(int nguoiDungId, string maBam, DateTime hetHanUtc);
    // Đổi mật khẩu bằng mã đặt lại. Trả false nếu mã sai, hết hạn hoặc đã dùng.
    Task<bool> DatLaiMatKhauAsync(string maBam, string matKhauBam);
}

public interface IBamMatKhau
{
    string Bam(string matKhau);
    bool KiemTra(string matKhau, string? matKhauBam);
}

public interface ITaoToken
{
    (string Token, DateTime HetHanUtc) TaoAccessToken(NguoiDung nguoiDung);
    (string Ma, string MaBam, DateTime HetHanUtc) TaoMaLamMoi();
    string BamMa(string ma);
}

public interface IGuiEmail
{
    Task GuiAsync(string nguoiNhan, string tieuDe, string noiDung);
}
