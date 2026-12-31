using Model;

namespace BLL;

public record PhieuCuaDon(int Id, int DatPhongId, string TrangThai);

public interface ILuuTruRepository
{
    Task<PhieuCuaDon?> LayPhieuTheoIdAsync(int phieuId);
    // Các hàm đổi trạng thái chỉ đổi khi còn đúng trạng thái cũ; false nghĩa là người khác vừa đổi
    Task<bool> DoiTrangThaiDonAsync(int datPhongId, string tu, string sang);
    Task<bool> DoiTrangThaiPhongAsync(int phongId, string tu, string sang);
    Task CapNhatGiayToAsync(int khachHangId, string loaiGiayTo, string soGiayTo);
    Task GanPhongAsync(int chiTietId, int phongId, DateTime tuNgayUtc);
    Task DongDongPhongAsync(int chiTietId, DateTime? denNgayUtc);   // null: bỏ hẳn dòng (chưa ở phút nào)
    Task ChuyenTienPhongAsync(int khoanId, int chiTietMoiId, decimal donGia, string moTa);
    Task CapNhatTongTienPhongAsync(int datPhongId, decimal tong);
    Task<int?> ThemKhoanDichVuAsync(KhoanPhieu khoan);              // null: phiếu đã đóng
    Task<bool> XoaKhoanAsync(int phieuId, int khoanId);
}
