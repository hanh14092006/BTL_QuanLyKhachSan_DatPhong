using Model;

namespace BLL;

public interface IDichVuRepository
{
    Task<KetQuaPhanTrang<DichVu>> DanhSachAsync(LocDichVu loc);
    Task<DichVu?> LayTheoIdAsync(int id);
    Task<int> ThemAsync(DichVu dichVu);
    Task SuaAsync(DichVu dichVu);
    Task XoaAsync(int id);
}
