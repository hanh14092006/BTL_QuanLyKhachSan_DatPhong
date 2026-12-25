using Model;

namespace BLL;

public interface ILoaiPhongRepository
{
    Task<IEnumerable<LoaiPhong>> LayTatCaAsync();
    Task<LoaiPhong?> LayTheoIdAsync(int id);
}
