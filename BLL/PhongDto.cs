using System.ComponentModel.DataAnnotations;

namespace BLL;

public class LocPhong : LocDanhSach
{
    public int? Tang { get; set; }
    public int? LoaiPhongId { get; set; }
    public string? TrangThai { get; set; }
}

public class LuuPhongRequest
{
    [Required, StringLength(10)]
    public string SoPhong { get; set; } = "";

    [Range(0, 100)]
    public byte Tang { get; set; }

    [Range(1, int.MaxValue)]
    public int LoaiPhongId { get; set; }

    [StringLength(300)]
    public string? GhiChu { get; set; }

    public byte[]? PhienBanDong { get; set; }   // bắt buộc khi sửa
}

public class DoiTrangThaiPhongRequest
{
    [Required]
    public string TrangThai { get; set; } = "";

    [Required]
    public byte[]? PhienBanDong { get; set; }
}
