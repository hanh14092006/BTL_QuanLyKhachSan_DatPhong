namespace Model;

public class NguoiDung
{
    public int Id { get; set; }
    public byte VaiTroId { get; set; }
    public string VaiTro { get; set; } = "";      // tên vai trò, lấy từ bảng VaiTro
    public string Email { get; set; } = "";
    public string MatKhauBam { get; set; } = "";  // chỉ lưu bản băm, không lưu mật khẩu
    public string HoTen { get; set; } = "";
    public string? SoDienThoai { get; set; }
    public bool DangHoatDong { get; set; } = true;
}
