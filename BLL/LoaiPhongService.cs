using Model;

namespace BLL;

public class LoaiPhongService
{
    private readonly ILoaiPhongRepository _repo;
    public LoaiPhongService(ILoaiPhongRepository repo) => _repo = repo;

    public Task<IEnumerable<LoaiPhong>> LayTatCaAsync() => _repo.LayTatCaAsync();

    public async Task<LoaiPhong> LayTheoIdAsync(int id) =>
        await _repo.LayTheoIdAsync(id)
        ?? throw LoiNghiepVu.KhongTimThay($"Không có loại phòng mã {id}.");
}
