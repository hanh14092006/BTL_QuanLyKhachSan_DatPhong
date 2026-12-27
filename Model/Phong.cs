namespace Model;

public class Phong
{
    public int Id { get; set; }
    public int LoaiPhongId { get; set; }
    public string TenLoaiPhong { get; set; } = "";
    public string SoPhong { get; set; } = "";
    public byte Tang { get; set; }
    public string TrangThai { get; set; } = "Trong";
    public string? GhiChu { get; set; }
    public byte[] PhienBanDong { get; set; } = Array.Empty<byte>();   // đổi mỗi lần dòng bị sửa
}
