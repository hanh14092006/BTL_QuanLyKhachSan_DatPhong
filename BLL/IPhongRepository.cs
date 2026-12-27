using Model;

namespace BLL;

public interface IPhongRepository
{
    Task<KetQuaPhanTrang<Phong>> DanhSachAsync(LocPhong loc);
    Task<Phong?> LayTheoIdAsync(int id);
    Task<int> ThemAsync(Phong phong);
    // Hai hàm sửa trả false nếu phienBanDong không còn khớp
    Task<bool> SuaAsync(Phong phong);
    Task<bool> DoiTrangThaiAsync(int id, string trangThai, byte[] phienBanDong);
    Task<bool> XoaAsync(int id);
}
