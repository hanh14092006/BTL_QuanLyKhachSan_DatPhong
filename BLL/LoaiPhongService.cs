using Model;

namespace BLL;

public class LoaiPhongService
{
    private readonly ILoaiPhongRepository _repo;
    private readonly INhatKy _nhatKy;

    public LoaiPhongService(ILoaiPhongRepository repo, INhatKy nhatKy)
    {
        _repo = repo;
        _nhatKy = nhatKy;
    }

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
        using var gd = GiaoDich.Moi();
        var id = await _repo.ThemAsync(TuYeuCau(yeuCau));
        var moi = await LayTheoIdAsync(id);
        await _nhatKy.GhiAsync("Them", "LoaiPhong", id, null, moi);
        gd.Complete();
        return moi;
    }

    public async Task<LoaiPhong> SuaAsync(int id, LuuLoaiPhongRequest yeuCau)
    {
        var moi = TuYeuCau(yeuCau);
        moi.Id = id;
        using var gd = GiaoDich.Moi();
        var cu = await LayTheoIdAsync(id);
        await _repo.SuaAsync(moi);
        var sau = await LayTheoIdAsync(id);
        await _nhatKy.GhiAsync("Sua", "LoaiPhong", id, cu, sau);
        gd.Complete();
        return sau;
    }

    public async Task XoaAsync(int id)
    {
        using var gd = GiaoDich.Moi();
        var cu = await LayTheoIdAsync(id);
        if (!await _repo.XoaAsync(id))
            throw new LoiNghiepVu(422, "DANG_DUOC_DUNG", "Loại phòng còn phòng hoặc đơn đặt chưa kết thúc.");
        await _nhatKy.GhiAsync("Xoa", "LoaiPhong", id, cu, null);
        gd.Complete();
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
