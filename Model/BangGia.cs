namespace Model;

public class BangGia
{
    public int Id { get; set; }
    public int LoaiPhongId { get; set; }
    public string TenLoaiPhong { get; set; } = "";
    public string Ten { get; set; } = "";
    public string KieuGia { get; set; } = "TheoDem";   // TheoDem, TheoGio
    public byte? ThuTrongTuan { get; set; }            // 1 = Thứ Hai ... 7 = Chủ nhật; null = mọi ngày
    public DateTime? NgayBatDau { get; set; }          // có khoảng ngày = giá theo mùa
    public DateTime? NgayKetThuc { get; set; }         // tính cả ngày này
    public int DoUuTien { get; set; }
    public decimal Gia { get; set; }                   // giá một đêm, hoặc giá giờ đầu
    public decimal? GiaGioThem { get; set; }
    public int PhienBan { get; set; } = 1;
    public bool DangHoatDong { get; set; } = true;
}

public class LichSuBangGia
{
    public int PhienBan { get; set; }
    public int? NguoiSua { get; set; }
    public string? TenNguoiSua { get; set; }
    public DateTime SuaLucUtc { get; set; }
    public string DuLieuJson { get; set; } = "";
}
