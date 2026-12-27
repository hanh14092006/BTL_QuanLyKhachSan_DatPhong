using Model;

namespace BLL;

public interface ILoaiPhongRepository
{
    Task<KetQuaPhanTrang<LoaiPhong>> DanhSachAsync(LocLoaiPhong loc);
    Task<LoaiPhong?> LayTheoIdAsync(int id);
    Task<int> ThemAsync(LoaiPhong loaiPhong);
    Task SuaAsync(LoaiPhong loaiPhong);
    // Xoá mềm. Trả false nếu còn phòng hoặc còn đơn đặt chưa kết thúc.
    Task<bool> XoaAsync(int id);
}
