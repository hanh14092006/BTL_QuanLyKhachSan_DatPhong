using Model;

namespace BLL;

public class DichVuService
{
    private readonly IDichVuRepository _repo;
    private readonly INhatKy _nhatKy;

    public DichVuService(IDichVuRepository repo, INhatKy nhatKy)
    {
        _repo = repo;
        _nhatKy = nhatKy;
    }

    public Task<KetQuaPhanTrang<DichVu>> DanhSachAsync(LocDichVu loc)
    {
        KiemTra.SapXep(loc.SapXep, "ten", "ma", "donGia");
        return _repo.DanhSachAsync(loc);
    }

    public async Task<DichVu> LayTheoIdAsync(int id) =>
        await _repo.LayTheoIdAsync(id)
        ?? throw LoiNghiepVu.KhongTimThay($"Không có dịch vụ mã {id}.");

    public async Task<DichVu> ThemAsync(LuuDichVuRequest yeuCau)
    {
        using var gd = GiaoDich.Moi();
        var id = await _repo.ThemAsync(TuYeuCau(yeuCau));
        var moi = await LayTheoIdAsync(id);
        await _nhatKy.GhiAsync("Them", "DichVu", id, null, moi);
        gd.Complete();
        return moi;
    }

    public async Task<DichVu> SuaAsync(int id, LuuDichVuRequest yeuCau)
    {
        var moi = TuYeuCau(yeuCau);
        moi.Id = id;
        using var gd = GiaoDich.Moi();
        var cu = await LayTheoIdAsync(id);
        await _repo.SuaAsync(moi);
        var sau = await LayTheoIdAsync(id);
        await _nhatKy.GhiAsync("Sua", "DichVu", id, cu, sau);
        gd.Complete();
        return sau;
    }

    // Xoá mềm: các khoản đã ghi trên phiếu cũ vẫn trỏ được tới dịch vụ
    public async Task XoaAsync(int id)
    {
        using var gd = GiaoDich.Moi();
        var cu = await LayTheoIdAsync(id);
        await _repo.XoaAsync(id);
        await _nhatKy.GhiAsync("Xoa", "DichVu", id, cu, null);
        gd.Complete();
    }

    private static DichVu TuYeuCau(LuuDichVuRequest y)
    {
        KiemTra.TienNguyen(y.DonGia, "donGia");
        return new DichVu
        {
            Ma = y.Ma.Trim().ToUpperInvariant(),
            Ten = y.Ten.Trim(),
            NhomDichVu = y.NhomDichVu,
            DonGia = y.DonGia,
            ThueSuat = y.ThueSuat,
            DangHoatDong = y.DangHoatDong
        };
    }
}
