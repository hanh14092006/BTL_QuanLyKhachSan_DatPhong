using Model;

namespace BLL;

// BLL nói "tôi cần những việc này"; DAL sẽ làm.
public interface INguoiDungRepository
{
    Task<NguoiDung?> TimTheoEmailAsync(string email);
    Task<NguoiDung?> TimTheoIdAsync(int id);
    Task<int> TaoKhachAsync(NguoiDung nguoiDung);
    Task LuuMaLamMoiAsync(int nguoiDungId, string maBam, DateTime hetHanUtc);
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
}
