using System.ComponentModel.DataAnnotations;

namespace BLL;

// DTO: hình dạng dữ liệu đi vào và đi ra API. Không bao giờ có MatKhauBam ở đầu ra.
public class DangKyRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required, StringLength(72, MinimumLength = 8, ErrorMessage = "Mật khẩu từ 8 đến 72 ký tự.")]
    public string MatKhau { get; set; } = "";

    [Required, StringLength(150)]
    public string HoTen { get; set; } = "";

    [StringLength(20), RegularExpression(@"^[0-9+ ]*$", ErrorMessage = "Số điện thoại chỉ gồm chữ số.")]
    public string? SoDienThoai { get; set; }
}

public class DangNhapRequest
{
    [Required, StringLength(256)]
    public string Email { get; set; } = "";

    [Required, StringLength(72)]
    public string MatKhau { get; set; } = "";
}

public record NguoiDungDto(int Id, string Email, string HoTen, string VaiTro);

public record DangNhapResponse(string AccessToken, string RefreshToken, DateTime HetHanLuc, NguoiDungDto NguoiDung);

public class MaLamMoiRequest
{
    [Required, StringLength(200)]
    public string RefreshToken { get; set; } = "";
}

public class QuenMatKhauRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";
}

public class DatLaiMatKhauRequest
{
    [Required, StringLength(200)]
    public string Ma { get; set; } = "";

    [Required, StringLength(72, MinimumLength = 8, ErrorMessage = "Mật khẩu từ 8 đến 72 ký tự.")]
    public string MatKhauMoi { get; set; } = "";
}
