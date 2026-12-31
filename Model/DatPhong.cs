namespace Model;

public class DatPhong
{
    public int Id { get; set; }
    public string Ma { get; set; } = "";
    public int KhachHangId { get; set; }
    public string TenKhach { get; set; } = "";
    public string? SoDienThoai { get; set; }
    public string? Email { get; set; }
    public int? NguoiDungIdCuaKhach { get; set; }   // để biết đơn thuộc tài khoản nào
    public byte KenhId { get; set; }
    public string TenKenh { get; set; } = "";
    public string TrangThai { get; set; } = "DaXacNhan";
    public string KieuDat { get; set; } = "TheoDem";
    public DateTime NgayNhanPhong { get; set; }     // UTC
    public DateTime NgayTraPhong { get; set; }      // UTC
    public byte SoNguoiLon { get; set; }
    public byte SoTreEm { get; set; }
    public decimal TienCoc { get; set; }
    public decimal TongTamTinh { get; set; }
    public string? LyDoHuy { get; set; }
    public decimal? PhiHuy { get; set; }
    public string? GhiChu { get; set; }
    public string? KhoaChongTrung { get; set; }
    public int? NguoiTao { get; set; }
    public byte[] PhienBanDong { get; set; } = Array.Empty<byte>();
}

// Một phòng trong đơn (bảng ChiTietDatPhong)
public class DongPhong
{
    public int Id { get; set; }
    public int DatPhongId { get; set; }
    public int LoaiPhongId { get; set; }
    public string TenLoaiPhong { get; set; } = "";
    public int? PhongId { get; set; }
    public string? SoPhong { get; set; }
    public DateTime TuNgay { get; set; }
    public DateTime DenNgay { get; set; }
    public bool DangHoatDong { get; set; } = true;
}

public class PhieuTinhTien
{
    public int Id { get; set; }
    public string TrangThai { get; set; } = "DangMo";
}

public class KhoanPhieu
{
    public int Id { get; set; }
    public int PhieuId { get; set; }
    public int? ChiTietDatPhongId { get; set; }
    public int? LoaiPhongId { get; set; }
    public string LoaiKhoan { get; set; } = "TienPhong";
    public string MoTa { get; set; } = "";
    public DateTime NgaySuDung { get; set; }
    public decimal SoLuong { get; set; } = 1;
    public decimal DonGia { get; set; }
    public int? DichVuId { get; set; }
    public decimal ThueSuat { get; set; }
    public int? NguoiTao { get; set; }
}

public class ThanhToan
{
    public int PhieuId { get; set; }
    public string PhuongThuc { get; set; } = "TienMat";
    public string LoaiThanhToan { get; set; } = "DatCoc";
    public decimal SoTien { get; set; }
    public DateTime ThanhToanLucUtc { get; set; }
    public int? NguoiThu { get; set; }
}
