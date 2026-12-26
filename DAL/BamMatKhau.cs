using BLL;

namespace DAL;

// BCrypt tự sinh salt ngẫu nhiên và cố ý chạy chậm, nên rất khó dò ngược mật khẩu.
public class BamMatKhau : IBamMatKhau
{
    // Dùng khi email không tồn tại, để thời gian trả lời không khác trường hợp sai mật khẩu
    private static readonly string BamGia = BCrypt.Net.BCrypt.HashPassword("khong-ai-dung");

    public string Bam(string matKhau) => BCrypt.Net.BCrypt.HashPassword(matKhau);

    public bool KiemTra(string matKhau, string? matKhauBam)
    {
        var dung = BCrypt.Net.BCrypt.Verify(matKhau, matKhauBam ?? BamGia);
        return matKhauBam is not null && dung;
    }
}
