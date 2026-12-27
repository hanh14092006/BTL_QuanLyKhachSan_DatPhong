using Model;

namespace BLL;

public interface IKhachHangRepository
{
    // chiCuaNguoiDung khác null: chỉ trả hồ sơ của tài khoản đó
    Task<KetQuaPhanTrang<KhachHang>> DanhSachAsync(LocKhachHang loc, int? chiCuaNguoiDung);
    Task<KhachHang?> LayTheoIdAsync(int id);
    Task<int> ThemAsync(KhachHang khachHang);
    Task SuaAsync(KhachHang khachHang);
    Task<bool> XoaAsync(int id);
}
