using Model;

namespace BLL;

public class NguoiDungService
{
    private static readonly string[] CotSapXep = { "ten", "email", "vaiTro" };

    private readonly INguoiDungRepository _repo;
    private readonly IQuanLyNguoiDungRepository _quanLy;
    private readonly IBamMatKhau _bam;
    private readonly ITaoToken _token;
    private readonly INhatKy _nhatKy;

    public NguoiDungService(INguoiDungRepository repo, IQuanLyNguoiDungRepository quanLy,
        IBamMatKhau bam, ITaoToken token, INhatKy nhatKy)
    {
        _nhatKy = nhatKy;
        _repo = repo;
        _quanLy = quanLy;
        _bam = bam;
        _token = token;
    }

    public async Task<KetQuaPhanTrang<NguoiDungChiTietDto>> DanhSachAsync(LocNguoiDung loc)
    {
        // Chỉ cho sắp xếp theo cột trong danh sách, vì tên cột không truyền được bằng tham số SQL
        if (!CotSapXep.Contains(loc.SapXep))
            throw new LoiNghiepVu(400, "SAP_XEP_KHONG_HOP_LE", "sapXep chỉ nhận: ten, email, vaiTro.");

        var kq = await _quanLy.DanhSachAsync(loc);
        return new(kq.DuLieu.Select(SangDto).ToList(), kq.Trang, kq.KichThuoc, kq.TongSo);
    }

    public async Task<NguoiDungChiTietDto> LayAsync(int id) => SangDto(await TimAsync(id));

    public async Task<NguoiDungChiTietDto> ThemAsync(LuuNguoiDungRequest yeuCau)
    {
        var moi = TuYeuCau(yeuCau);
        await KiemTraTrungEmailAsync(moi.Email, 0);

        // Quản trị không đặt mật khẩu hộ: lưu một chuỗi ngẫu nhiên không ai biết,
        // chủ tài khoản tự đặt mật khẩu qua "quên mật khẩu"
        moi.MatKhauBam = _bam.Bam(_token.TaoMaLamMoi().Ma);
        using var gd = GiaoDich.Moi();
        var id = await _quanLy.ThemAsync(moi);
        var sau = await LayAsync(id);   // DTO không chứa mật khẩu băm
        await _nhatKy.GhiAsync("Them", "NguoiDung", id, null, sau);
        gd.Complete();
        return sau;
    }

    public async Task<NguoiDungChiTietDto> SuaAsync(int id, LuuNguoiDungRequest yeuCau, int idNguoiSua)
    {
        var cu = await TimAsync(id);
        if (id == idNguoiSua && (yeuCau.VaiTroId != cu.VaiTroId || !yeuCau.DangHoatDong))
            throw new LoiNghiepVu(422, "TU_KHOA_CHINH_MINH", "Không thể tự đổi vai trò hoặc tự khoá tài khoản của mình.");

        var moi = TuYeuCau(yeuCau);
        moi.Id = id;
        await KiemTraTrungEmailAsync(moi.Email, id);

        var thuHoiPhien = moi.VaiTroId != cu.VaiTroId || !moi.DangHoatDong;
        using var gd = GiaoDich.Moi();
        await _quanLy.SuaAsync(moi, thuHoiPhien);
        var sau = await LayAsync(id);
        await _nhatKy.GhiAsync("Sua", "NguoiDung", id, SangDto(cu), sau);
        gd.Complete();
        return sau;
    }

    private async Task<NguoiDung> TimAsync(int id) =>
        await _repo.TimTheoIdAsync(id)
        ?? throw LoiNghiepVu.KhongTimThay($"Không có người dùng mã {id}.");

    private async Task KiemTraTrungEmailAsync(string email, int boQuaId)
    {
        var trung = await _repo.TimTheoEmailAsync(email);
        if (trung is not null && trung.Id != boQuaId)
            throw new LoiNghiepVu(409, "TRUNG_EMAIL", "Email này đã được đăng ký.");
    }

    private static NguoiDung TuYeuCau(LuuNguoiDungRequest y) => new()
    {
        Email = y.Email.Trim().ToLowerInvariant(),
        HoTen = y.HoTen.Trim(),
        SoDienThoai = y.SoDienThoai?.Trim(),
        VaiTroId = y.VaiTroId,
        DangHoatDong = y.DangHoatDong
    };

    private static NguoiDungChiTietDto SangDto(NguoiDung n) =>
        new(n.Id, n.Email, n.HoTen, n.SoDienThoai, n.VaiTroId, n.VaiTro, n.DangHoatDong);
}
