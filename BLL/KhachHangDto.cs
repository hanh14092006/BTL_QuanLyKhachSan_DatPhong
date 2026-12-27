using System.ComponentModel.DataAnnotations;

namespace BLL;

public class LocKhachHang : LocDanhSach
{
    public string? SoDienThoai { get; set; }
    public string? SoGiayTo { get; set; }
}

public class LuuKhachHangRequest
{
    [Required, StringLength(150)]
    public string HoTen { get; set; } = "";

    [EmailAddress, StringLength(256)]
    public string? Email { get; set; }

    [StringLength(20), RegularExpression(@"^[0-9+ ]*$", ErrorMessage = "Số điện thoại chỉ gồm chữ số.")]
    public string? SoDienThoai { get; set; }

    [StringLength(20)]
    public string? LoaiGiayTo { get; set; }

    [StringLength(30)]
    public string? SoGiayTo { get; set; }

    [StringLength(60)]
    public string? QuocTich { get; set; }

    [StringLength(300)]
    public string? DiaChi { get; set; }
}
