namespace Model;

public class NhatKy
{
    public long Id { get; set; }
    public int? NguoiDungId { get; set; }
    public string? TenNguoiDung { get; set; }   // lấy từ bảng NguoiDung khi đọc
    public string HanhDong { get; set; } = "";  // Them, Sua, Xoa, DoiTrangThai
    public string TenDoiTuong { get; set; } = "";
    public string DoiTuongId { get; set; } = "";
    public string? GiaTriCu { get; set; }       // JSON trước khi đổi
    public string? GiaTriMoi { get; set; }      // JSON sau khi đổi
    public string? DiaChiIp { get; set; }
    public string? MaTheoVet { get; set; }
    public DateTime XayRaLucUtc { get; set; }
}
