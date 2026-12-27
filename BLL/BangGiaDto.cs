using System.ComponentModel.DataAnnotations;
using Model;

namespace BLL;

public class LocBangGia : LocDanhSach
{
    public int? LoaiPhongId { get; set; }
    public string? KieuGia { get; set; }
}

public class LuuBangGiaRequest
{
    [Range(1, int.MaxValue)]
    public int LoaiPhongId { get; set; }

    [Required, StringLength(100)]
    public string Ten { get; set; } = "";

    [Required, RegularExpression("^(TheoDem|TheoGio)$", ErrorMessage = "kieuGia: TheoDem hoặc TheoGio.")]
    public string KieuGia { get; set; } = "";

    [Range(0, 1000000000)]
    public decimal Gia { get; set; }

    [Range(0, 1000000000)]
    public decimal? GiaGioThem { get; set; }

    [Range(1, 7, ErrorMessage = "thuTrongTuan: 1 (Thứ Hai) đến 7 (Chủ nhật).")]
    public byte? ThuTrongTuan { get; set; }

    public DateOnly? NgayBatDau { get; set; }
    public DateOnly? NgayKetThuc { get; set; }

    [Range(0, 1000)]
    public int DoUuTien { get; set; }

    public bool DangHoatDong { get; set; } = true;
}

public record BangGiaDto(
    int Id, int LoaiPhongId, string TenLoaiPhong, string Ten, string KieuGia, byte? ThuTrongTuan,
    DateOnly? NgayBatDau, DateOnly? NgayKetThuc, int DoUuTien, decimal Gia, decimal? GiaGioThem,
    int PhienBan, bool DangHoatDong);

public record LichSuBangGiaDto(int PhienBan, int? NguoiSua, string? TenNguoiSua, DateTime SuaLuc, object? DuLieu);

public class TraGiaRequest
{
    [Range(1, int.MaxValue)]
    public int LoaiPhongId { get; set; }

    [Required]
    public DateTimeOffset? TuNgay { get; set; }    // ngày nhận (và giờ, nếu theo giờ)

    [Required]
    public DateTimeOffset? DenNgay { get; set; }   // ngày trả, không tính đêm này

    [RegularExpression("^(TheoDem|TheoGio)$", ErrorMessage = "kieuGia: TheoDem hoặc TheoGio.")]
    public string KieuGia { get; set; } = "TheoDem";
}

public record GiaMotDem(DateOnly Ngay, decimal Gia, string NguonGia);

public record KetQuaTraGia(int LoaiPhongId, string KieuGia, IReadOnlyList<GiaMotDem> CacDem, int? SoGio, decimal TongTien);
