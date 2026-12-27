using System.ComponentModel.DataAnnotations;

namespace BLL;

public class LocDichVu : LocDanhSach
{
    public string? NhomDichVu { get; set; }
}

public class LuuDichVuRequest
{
    [Required, StringLength(30), RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ không dấu, số, _ và -.")]
    public string Ma { get; set; } = "";

    [Required, StringLength(150)]
    public string Ten { get; set; } = "";

    [Required, RegularExpression("^(Minibar|DichVu|PhuThu)$", ErrorMessage = "nhomDichVu: Minibar, DichVu hoặc PhuThu.")]
    public string NhomDichVu { get; set; } = "";

    [Range(0, 1000000000)]
    public decimal DonGia { get; set; }

    [Range(0, 100)]
    public decimal ThueSuat { get; set; } = 10;

    public bool DangHoatDong { get; set; } = true;
}
