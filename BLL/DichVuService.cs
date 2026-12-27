using Model;

namespace BLL;

public class DichVuService
{
    private readonly IDichVuRepository _repo;
    public DichVuService(IDichVuRepository repo) => _repo = repo;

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
        var id = await _repo.ThemAsync(TuYeuCau(yeuCau));
        return await LayTheoIdAsync(id);
    }

    public async Task<DichVu> SuaAsync(int id, LuuDichVuRequest yeuCau)
    {
        await LayTheoIdAsync(id);
        var moi = TuYeuCau(yeuCau);
        moi.Id = id;
        await _repo.SuaAsync(moi);
        return await LayTheoIdAsync(id);
    }

    // Xoá mềm: các khoản đã ghi trên phiếu cũ vẫn trỏ được tới dịch vụ
    public async Task XoaAsync(int id)
    {
        await LayTheoIdAsync(id);
        await _repo.XoaAsync(id);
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
