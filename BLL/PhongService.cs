using Model;

namespace BLL;

public class PhongService
{
    // Đổi bằng tay chỉ giữa các trạng thái này. "DangO" do nhận phòng, trả phòng quyết định.
    private static readonly string[] DoiTayDuoc = { "Trong", "DangDon", "BaoTri" };

    private readonly IPhongRepository _repo;
    private readonly ILoaiPhongRepository _loaiPhong;

    public PhongService(IPhongRepository repo, ILoaiPhongRepository loaiPhong)
    {
        _repo = repo;
        _loaiPhong = loaiPhong;
    }

    public Task<KetQuaPhanTrang<Phong>> DanhSachAsync(LocPhong loc)
    {
        KiemTra.SapXep(loc.SapXep, "soPhong", "tang", "trangThai");
        return _repo.DanhSachAsync(loc);
    }

    public async Task<Phong> LayTheoIdAsync(int id) =>
        await _repo.LayTheoIdAsync(id)
        ?? throw LoiNghiepVu.KhongTimThay($"Không có phòng mã {id}.");

    public async Task<Phong> ThemAsync(LuuPhongRequest yeuCau)
    {
        await KiemTraLoaiPhongAsync(yeuCau.LoaiPhongId);
        var id = await _repo.ThemAsync(TuYeuCau(yeuCau));
        return await LayTheoIdAsync(id);
    }

    public async Task<Phong> SuaAsync(int id, LuuPhongRequest yeuCau)
    {
        if (yeuCau.PhienBanDong is null)
            throw new LoiNghiepVu(400, "THIEU_PHIEN_BAN", "Cần gửi phienBanDong khi sửa phòng.");
        await LayTheoIdAsync(id);
        await KiemTraLoaiPhongAsync(yeuCau.LoaiPhongId);

        var moi = TuYeuCau(yeuCau);
        moi.Id = id;
        moi.PhienBanDong = yeuCau.PhienBanDong;
        if (!await _repo.SuaAsync(moi)) throw LechPhienBan();
        return await LayTheoIdAsync(id);
    }

    public async Task<Phong> DoiTrangThaiAsync(int id, DoiTrangThaiPhongRequest yeuCau)
    {
        var phong = await LayTheoIdAsync(id);
        if (!DoiTayDuoc.Contains(phong.TrangThai) || !DoiTayDuoc.Contains(yeuCau.TrangThai)
            || phong.TrangThai == yeuCau.TrangThai)
            throw new LoiNghiepVu(422, "CHUYEN_TRANG_THAI_SAI",
                $"Không chuyển được phòng từ {phong.TrangThai} sang {yeuCau.TrangThai}.");

        if (!await _repo.DoiTrangThaiAsync(id, yeuCau.TrangThai, yeuCau.PhienBanDong!)) throw LechPhienBan();
        return await LayTheoIdAsync(id);
    }

    public async Task XoaAsync(int id)
    {
        await LayTheoIdAsync(id);
        if (!await _repo.XoaAsync(id))
            throw new LoiNghiepVu(422, "DANG_DUOC_DUNG", "Phòng đang có khách hoặc còn đơn đặt chưa kết thúc.");
    }

    private async Task KiemTraLoaiPhongAsync(int loaiPhongId)
    {
        if (await _loaiPhong.LayTheoIdAsync(loaiPhongId) is null)
            throw new LoiNghiepVu(422, "LOAI_PHONG_KHONG_TON_TAI", $"Không có loại phòng mã {loaiPhongId}.");
    }

    private static LoiNghiepVu LechPhienBan() =>
        new(409, "LECH_PHIEN_BAN", "Phòng vừa được người khác sửa. Hãy tải lại rồi thử lại.");

    private static Phong TuYeuCau(LuuPhongRequest y) => new()
    {
        SoPhong = y.SoPhong.Trim(),
        Tang = y.Tang,
        LoaiPhongId = y.LoaiPhongId,
        GhiChu = y.GhiChu?.Trim()
    };
}
