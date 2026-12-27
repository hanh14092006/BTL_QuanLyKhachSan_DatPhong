using System.ComponentModel.DataAnnotations;

namespace BLL;

public class LocNguoiDung
{
    [Range(1, 100000)]
    public int Trang { get; set; } = 1;

    [Range(1, 100)]
    public int KichThuoc { get; set; } = 20;

    [StringLength(100)]
    public string? TuKhoa { get; set; }

    public string SapXep { get; set; } = "ten";   // ten, email, vaiTro
    public bool Giam { get; set; }
}

public class LuuNguoiDungRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required, StringLength(150)]
    public string HoTen { get; set; } = "";

    [Range(1, 4, ErrorMessage = "vaiTroId: 1 QuanTri, 2 LeTan, 3 KeToan, 4 KhachHang.")]
    public byte VaiTroId { get; set; }

    [StringLength(20), RegularExpression(@"^[0-9+ ]*$", ErrorMessage = "Số điện thoại chỉ gồm chữ số.")]
    public string? SoDienThoai { get; set; }

    public bool DangHoatDong { get; set; } = true;
}

public record NguoiDungChiTietDto(
    int Id, string Email, string HoTen, string? SoDienThoai, byte VaiTroId, string VaiTro, bool DangHoatDong);
