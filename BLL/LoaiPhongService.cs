using Model;

namespace BLL;

public class LoaiPhongService
{
    private readonly ILoaiPhongRepository _repo;
    public LoaiPhongService(ILoaiPhongRepository repo) => _repo = repo;

    public Task<KetQuaPhanTrang<LoaiPhong>> DanhSachAsync(LocLoaiPhong loc)
    {
        KiemTra.SapXep(loc.SapXep, "ten", "giaCoBan", "soNguoiLonToiDa");
        return _repo.DanhSachAsync(loc);
    }

    public async Task<LoaiPhong> LayTheoIdAsync(int id) =>
        await _repo.LayTheoIdAsync(id)
        ?? throw LoiNghiepVu.KhongTimThay($"Không có loại phòng mã {id}.");

    public async Task<LoaiPhong> ThemAsync(LuuLoaiPhongRequest yeuCau)
    {
        var id = await _repo.ThemAsync(TuYeuCau(yeuCau));
        return await LayTheoIdAsync(id);
    }

    public async Task<LoaiPhong> SuaAsync(int id, LuuLoaiPhongRequest yeuCau)
    {
        await LayTheoIdAsync(id);
        var moi = TuYeuCau(yeuCau);
        moi.Id = id;
        await _repo.SuaAsync(moi);
        return await LayTheoIdAsync(id);
    }

    public async Task XoaAsync(int id)
    {
        await LayTheoIdAsync(id);
        if (!await _repo.XoaAsync(id))
            throw new LoiNghiepVu(422, "DANG_DUOC_DUNG", "Loại phòng còn phòng hoặc đơn đặt chưa kết thúc.");
    }

    private static LoaiPhong TuYeuCau(LuuLoaiPhongRequest y)
    {
        KiemTra.TienNguyen(y.GiaCoBan, "giaCoBan");
        return new LoaiPhong
        {
            Ten = y.Ten.Trim(),
            MoTa = y.MoTa?.Trim(),
            SoNguoiLonToiDa = y.SoNguoiLonToiDa,
            SoTreEmToiDa = y.SoTreEmToiDa,
            GiaCoBan = y.GiaCoBan,
            TienNghi = y.TienNghi?.Trim()
        };
    }
}
