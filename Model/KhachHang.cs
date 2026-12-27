namespace Model;

public class KhachHang
{
    public int Id { get; set; }
    public int? NguoiDungId { get; set; }   // null: khách vãng lai, không có tài khoản
    public string HoTen { get; set; } = "";
    public string? Email { get; set; }
    public string? SoDienThoai { get; set; }
    public string? LoaiGiayTo { get; set; }
    public string? SoGiayTo { get; set; }
    public string? QuocTich { get; set; }
    public string? DiaChi { get; set; }
}
