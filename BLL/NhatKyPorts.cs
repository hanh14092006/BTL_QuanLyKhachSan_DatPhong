using Model;

namespace BLL;

// Ai đang gọi request này (API cung cấp, BLL không biết gì về HTTP)
public interface INguoiGoi
{
    int? Id { get; }
    string? DiaChiIp { get; }
    string? MaTheoVet { get; }
}

public interface INhatKyRepository
{
    Task GhiAsync(NhatKy nhatKy);
    Task<KetQuaPhanTrang<NhatKy>> DanhSachAsync(LocNhatKy loc, DateTime? tuUtc, DateTime? denUtc);
}

public interface INhatKy
{
    Task GhiAsync(string hanhDong, string doiTuong, int id, object? cu, object? moi);
}

public class LocNhatKy : LocDanhSach
{
    public LocNhatKy() => Giam = true;   // mặc định: mới nhất trước

    public string? TenDoiTuong { get; set; }   // LoaiPhong, Phong, DichVu, KhachHang, NguoiDung, DatPhong
    public string? DoiTuongId { get; set; }
    public int? NguoiDungId { get; set; }
    public DateOnly? TuNgay { get; set; }       // ngày theo giờ Việt Nam
    public DateOnly? DenNgay { get; set; }
}
