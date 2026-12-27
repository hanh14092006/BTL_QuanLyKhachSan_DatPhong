using Model;

namespace BLL;

// chiCuaNguoiDung: id tài khoản khi người gọi là KhachHang, null khi là nhân viên
public class KhachHangService
{
    private readonly IKhachHangRepository _repo;
    private readonly INhatKy _nhatKy;

    public KhachHangService(IKhachHangRepository repo, INhatKy nhatKy)
    {
        _repo = repo;
        _nhatKy = nhatKy;
    }

    public Task<KetQuaPhanTrang<KhachHang>> DanhSachAsync(LocKhachHang loc, int? chiCuaNguoiDung)
    {
        KiemTra.SapXep(loc.SapXep, "hoTen", "soDienThoai");
        return _repo.DanhSachAsync(loc, chiCuaNguoiDung);
    }

    public async Task<KhachHang> LayTheoIdAsync(int id, int? chiCuaNguoiDung)
    {
        var khach = await _repo.LayTheoIdAsync(id);
        // Hồ sơ của người khác trả 404 (không phải 403) để không lộ là nó tồn tại
        if (khach is null || (chiCuaNguoiDung is not null && khach.NguoiDungId != chiCuaNguoiDung))
            throw LoiNghiepVu.KhongTimThay($"Không có khách hàng mã {id}.");
        return khach;
    }

    public async Task<KhachHang> ThemAsync(LuuKhachHangRequest yeuCau)
    {
        using var gd = GiaoDich.Moi();
        var id = await _repo.ThemAsync(TuYeuCau(yeuCau));
        var moi = await LayTheoIdAsync(id, null);
        await _nhatKy.GhiAsync("Them", "KhachHang", id, null, moi);
        gd.Complete();
        return moi;
    }

    public async Task<KhachHang> SuaAsync(int id, LuuKhachHangRequest yeuCau, int? chiCuaNguoiDung)
    {
        var moi = TuYeuCau(yeuCau);
        moi.Id = id;
        using var gd = GiaoDich.Moi();
        var cu = await LayTheoIdAsync(id, chiCuaNguoiDung);
        await _repo.SuaAsync(moi);
        var sau = await LayTheoIdAsync(id, chiCuaNguoiDung);
        await _nhatKy.GhiAsync("Sua", "KhachHang", id, cu, sau);
        gd.Complete();
        return sau;
    }

    public async Task XoaAsync(int id)
    {
        using var gd = GiaoDich.Moi();
        var cu = await LayTheoIdAsync(id, null);
        if (!await _repo.XoaAsync(id))
            throw new LoiNghiepVu(422, "DANG_DUOC_DUNG", "Khách còn đơn đặt chưa kết thúc.");
        await _nhatKy.GhiAsync("Xoa", "KhachHang", id, cu, null);
        gd.Complete();
    }

    private static KhachHang TuYeuCau(LuuKhachHangRequest y) => new()
    {
        HoTen = y.HoTen.Trim(),
        Email = y.Email?.Trim().ToLowerInvariant(),
        SoDienThoai = y.SoDienThoai?.Trim(),
        LoaiGiayTo = y.LoaiGiayTo?.Trim(),
        SoGiayTo = y.SoGiayTo?.Trim(),
        QuocTich = y.QuocTich?.Trim(),
        DiaChi = y.DiaChi?.Trim()
    };
}
