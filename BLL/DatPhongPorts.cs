using Model;

namespace BLL;

// Đoạn thời gian một phòng đang bị giữ
public record DongDangGiu(int? PhongId, DateTime TuNgay, DateTime DenNgay);

public interface IDatPhongRepository
{
    Task<IReadOnlyDictionary<string, string>> LayCauHinhAsync();
    Task<IReadOnlyList<LoaiPhong>> LayCacLoaiAsync();
    Task<IReadOnlyList<Phong>> LayPhongBanDuocAsync(int loaiPhongId);   // chưa xoá, không bảo trì
    Task<IReadOnlyList<DongDangGiu>> LayDongDangGiuAsync(int loaiPhongId, DateTime tuUtc, DateTime denUtc);

    // Khoá loại phòng đến khi giao dịch kết thúc. false: chờ quá lâu.
    Task<bool> KhoaLoaiPhongAsync(int loaiPhongId);

    Task<bool> KenhHopLeAsync(byte kenhId);
    Task<int?> TimTheoKhoaAsync(string khoaChongTrung);
    Task<KhachHang?> TimKhachTheoNguoiDungAsync(int nguoiDungId);
    Task<KhachHang?> TimKhachTheoTenSdtAsync(string hoTen, string soDienThoai);
    Task<int> TaoKhachAsync(KhachHang khachHang);

    Task<KetQuaPhanTrang<DatPhong>> DanhSachAsync(LocDatPhong loc, DateTime? tuUtc, DateTime? denUtc, int? chiCuaNguoiDung);
    Task<DatPhong?> LayTheoIdAsync(int id);
    Task<IReadOnlyList<DongPhong>> LayDongPhongAsync(int datPhongId);
    Task<PhieuTinhTien?> LayPhieuAsync(int datPhongId);
    Task<IReadOnlyList<KhoanPhieu>> LayKhoanAsync(int phieuId);
    Task<IReadOnlyList<ThanhToan>> LayThanhToanAsync(int phieuId);

    Task<int> ThemAsync(DatPhong don, int namTaoMa);   // trả id, tự sinh mã DP + năm + 6 số
    Task<int> ThemPhieuAsync(int datPhongId);
    Task<int> ThemDongPhongAsync(DongPhong dong);
    Task ThemKhoanAsync(KhoanPhieu khoan);
    Task ThemThanhToanAsync(ThanhToan thanhToan);

    Task<bool> SuaAsync(DatPhong don);                 // false: phienBanDong đã cũ
    Task NgungDongPhongAsync(int datPhongId);
    Task XoaKhoanTienPhongAsync(int phieuId);
    Task<bool> HuyAsync(int id, string lyDo, decimal phiHuy);   // false: đơn không còn ở trạng thái huỷ được
    Task DongPhieuAsync(int phieuId);
}

public enum SuKienDatPhong { XacNhan, CapNhat, Huy }

public interface IThongBaoDatPhong
{
    // Gửi sau khi đã lưu xong; lỗi gửi thư chỉ ghi log, không làm hỏng đơn
    Task GuiAsync(DatPhongChiTiet don, SuKienDatPhong suKien);
}
