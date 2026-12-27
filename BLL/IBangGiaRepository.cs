using Model;

namespace BLL;

public interface IBangGiaRepository
{
    Task<KetQuaPhanTrang<BangGia>> DanhSachAsync(LocBangGia loc);
    Task<BangGia?> LayTheoIdAsync(int id);
    // Các bảng giá đang dùng của một loại phòng
    Task<IEnumerable<BangGia>> LayApDungAsync(int loaiPhongId);
    Task<int> ThemAsync(BangGia bangGia);
    // Trả về số phiên bản mới
    Task<int> SuaAsync(BangGia bangGia);
    Task XoaAsync(int id);
    Task LuuLichSuAsync(int bangGiaId, int phienBan, string duLieuJson, int? nguoiSua);
    Task<IEnumerable<LichSuBangGia>> LayLichSuAsync(int bangGiaId);
}
