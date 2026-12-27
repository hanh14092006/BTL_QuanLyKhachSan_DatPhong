using System.ComponentModel.DataAnnotations;

namespace BLL;

public class LocLoaiPhong : LocDanhSach
{
    [Range(1, 50)]
    public int? SoNguoi { get; set; }   // chỉ lấy loại chứa được từ ngần này người lớn
}

public class LuuLoaiPhongRequest
{
    [Required, StringLength(100)]
    public string Ten { get; set; } = "";

    [StringLength(500)]
    public string? MoTa { get; set; }

    [Range(1, 20)]
    public byte SoNguoiLonToiDa { get; set; }

    [Range(0, 20)]
    public byte SoTreEmToiDa { get; set; }

    [Range(0, 1000000000)]
    public decimal GiaCoBan { get; set; }

    [StringLength(500)]
    public string? TienNghi { get; set; }
}
