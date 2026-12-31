using System.ComponentModel.DataAnnotations;

namespace BLL;

public class TimPhongRequest
{
    [Required] public DateTimeOffset? TuNgay { get; set; }
    [Required] public DateTimeOffset? DenNgay { get; set; }
    [Range(1, 50)] public int SoNguoiLon { get; set; } = 1;
    [Range(0, 50)] public int SoTreEm { get; set; }
    public int? LoaiPhongId { get; set; }

    [RegularExpression("^(TheoDem|TheoGio)$", ErrorMessage = "kieuDat: TheoDem hoặc TheoGio.")]
    public string KieuDat { get; set; } = "TheoDem";
}

public record PhongGon(int Id, string SoPhong, int Tang);

public record LoaiPhongTrong(
    int LoaiPhongId, string Ten, int SoNguoiLonToiDa, int SoTreEmToiDa,
    int SoPhongTrong, int SoPhongCan, IReadOnlyList<PhongGon> Phong,
    IReadOnlyList<GiaMotDem> CacDem, decimal GiaTamTinh);   // giá tạm tính cho MỘT phòng

public class KhachDatRequest
{
    [Required, StringLength(150)] public string HoTen { get; set; } = "";

    [Required, StringLength(20), RegularExpression(@"^[0-9+ ]*$", ErrorMessage = "Số điện thoại chỉ gồm chữ số.")]
    public string SoDienThoai { get; set; } = "";

    [EmailAddress, StringLength(256)] public string? Email { get; set; }
}

public class PhongDatRequest
{
    [Range(1, int.MaxValue)] public int LoaiPhongId { get; set; }
    public int? PhongId { get; set; }   // null: chưa gán phòng cụ thể
}

public class TaoDatPhongRequest
{
    public int? KhachHangId { get; set; }
    public KhachDatRequest? KhachHang { get; set; }
    public byte? KenhId { get; set; }

    [RegularExpression("^(TheoDem|TheoGio)$", ErrorMessage = "kieuDat: TheoDem hoặc TheoGio.")]
    public string KieuDat { get; set; } = "TheoDem";

    [Required] public DateTimeOffset? NgayNhanPhong { get; set; }
    [Required] public DateTimeOffset? NgayTraPhong { get; set; }
    [Range(1, 50)] public int SoNguoiLon { get; set; } = 1;
    [Range(0, 50)] public int SoTreEm { get; set; }
    [Required, MinLength(1), MaxLength(20)] public List<PhongDatRequest> CacPhong { get; set; } = new();
    [Range(0, 1000000000)] public decimal TienCoc { get; set; }

    [RegularExpression("^(TienMat|The|ChuyenKhoan)$", ErrorMessage = "phuongThucCoc: TienMat, The hoặc ChuyenKhoan.")]
    public string? PhuongThucCoc { get; set; }

    [StringLength(500)] public string? GhiChu { get; set; }
}

public class SuaDatPhongRequest
{
    [Required] public DateTimeOffset? NgayNhanPhong { get; set; }
    [Required] public DateTimeOffset? NgayTraPhong { get; set; }
    [Range(1, 50)] public int SoNguoiLon { get; set; } = 1;
    [Range(0, 50)] public int SoTreEm { get; set; }
    [Required, MinLength(1), MaxLength(20)] public List<PhongDatRequest> CacPhong { get; set; } = new();
    [StringLength(500)] public string? GhiChu { get; set; }
    [Required] public byte[]? PhienBanDong { get; set; }
}

public class HuyDatPhongRequest
{
    [Required, StringLength(300)] public string LyDo { get; set; } = "";
}

public class LocDatPhong : LocDanhSach
{
    public LocDatPhong() => Giam = true;

    public string? TrangThai { get; set; }
    public byte? KenhId { get; set; }
    public DateOnly? TuNgay { get; set; }    // lọc theo ngày nhận phòng (giờ Việt Nam)
    public DateOnly? DenNgay { get; set; }
}

public record DatPhongDong(
    int Id, string Ma, string TenKhach, string? SoDienThoai, string TenKenh, string TrangThai, string KieuDat,
    DateTimeOffset NgayNhanPhong, DateTimeOffset NgayTraPhong, decimal TongTamTinh, decimal TienCoc);

public record KhachTrongDon(int Id, string HoTen, string? SoDienThoai, string? Email);
public record PhongTrongDon(int Id, int LoaiPhongId, string TenLoaiPhong, int? PhongId, string? SoPhong, bool DangHoatDong,
    DateTimeOffset TuNgay, DateTimeOffset DenNgay);
public record GiaDemDaChot(int LoaiPhongId, DateOnly Ngay, decimal Gia, string NguonGia);
public record KhoanDto(int Id, string LoaiKhoan, string MoTa, DateOnly NgaySuDung, decimal SoLuong, decimal DonGia, decimal ThanhTien);
public record ThanhToanDto(string PhuongThuc, string LoaiThanhToan, decimal SoTien, DateTimeOffset ThanhToanLuc);
public record PhieuDto(int Id, string TrangThai, IReadOnlyList<KhoanDto> CacKhoan,
    IReadOnlyList<ThanhToanDto> ThanhToan, decimal TongCacKhoanChuaVat, decimal DaThu);

public record DatPhongChiTiet(
    int Id, string Ma, string TrangThai, byte KenhId, string TenKenh, string KieuDat,
    DateTimeOffset NgayNhanPhong, DateTimeOffset NgayTraPhong, int SoNguoiLon, int SoTreEm,
    decimal TongTamTinh, decimal TienCoc, int PhieuId, byte[] PhienBanDong, string? GhiChu,
    string? LyDoHuy, decimal? PhiHuy, KhachTrongDon KhachHang,
    IReadOnlyList<PhongTrongDon> CacPhong, IReadOnlyList<GiaDemDaChot> CacDem, PhieuDto Phieu);

public record KetQuaHuy(int Id, string Ma, string TrangThai, decimal PhiHuy, decimal TienHoan);
