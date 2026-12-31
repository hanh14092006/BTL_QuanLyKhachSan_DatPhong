using System.ComponentModel.DataAnnotations;

namespace BLL;

public class GanPhongRequest
{
    [Range(1, int.MaxValue)] public int ChiTietId { get; set; }
    [Range(1, int.MaxValue)] public int PhongId { get; set; }
}

public class NhanPhongRequest
{
    [Required, MinLength(1), MaxLength(20)] public List<GanPhongRequest> CacPhong { get; set; } = new();
    [Required, StringLength(20)] public string LoaiGiayTo { get; set; } = "";
    [Required, StringLength(30)] public string SoGiayTo { get; set; } = "";
}

// Khách không đặt trước: tạo đơn và nhận phòng luôn
public class NhanPhongVangLaiRequest : TaoDatPhongRequest
{
    [Required, StringLength(20)] public string LoaiGiayTo { get; set; } = "";
    [Required, StringLength(30)] public string SoGiayTo { get; set; } = "";
}

public class ChuyenPhongRequest
{
    [Range(1, int.MaxValue)] public int ChiTietId { get; set; }
    [Range(1, int.MaxValue)] public int PhongMoiId { get; set; }
    [StringLength(300)] public string? LyDo { get; set; }
}

public class ThemKhoanRequest
{
    [Range(1, int.MaxValue)] public int DichVuId { get; set; }
    [Range(0.01, 1000)] public decimal SoLuong { get; set; }
    public DateOnly? NgaySuDung { get; set; }
}

public class XoaKhoanRequest
{
    [Required, StringLength(300)] public string LyDo { get; set; } = "";
}

public class PhuThuRequest
{
    [Range(1, 1000000000)] public decimal SoTien { get; set; }
    [Required, StringLength(300)] public string MoTa { get; set; } = "";
}

public class TraPhongRequest
{
    public DateTimeOffset? ThoiDiemTra { get; set; }   // bỏ trống: ngay bây giờ
    public PhuThuRequest? PhuThu { get; set; }
}

public record KetQuaThemKhoan(int KhoanId, decimal ThanhTien, decimal TongCacKhoanChuaVat);

public record KetQuaTraPhong(
    int Id, string Ma, string TrangThai, decimal PhuThuTraMuon, decimal TienTruocThue,
    decimal ThueSuatVat, decimal TienVat, decimal TongTien, decimal DaThu, decimal SoTienConLai);
