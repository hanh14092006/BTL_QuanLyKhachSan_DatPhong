using Model;

namespace BLL;

public interface IQuanLyNguoiDungRepository
{
    Task<KetQuaPhanTrang<NguoiDung>> DanhSachAsync(LocNguoiDung loc);
    Task<int> ThemAsync(NguoiDung nguoiDung);
    // thuHoiPhien = true: buộc tài khoản này đăng nhập lại
    Task SuaAsync(NguoiDung nguoiDung, bool thuHoiPhien);
}
