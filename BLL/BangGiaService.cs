using System.Text.Encodings.Web;
using System.Text.Json;
using Model;

namespace BLL;

public class BangGiaService
{
    private const int SoDemToiDa = 92;
    private static readonly TimeSpan GioVietNam = TimeSpan.FromHours(7);
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IBangGiaRepository _repo;
    private readonly ILoaiPhongRepository _loaiPhong;
    private readonly INhatKy _nhatKy;
    private readonly INguoiGoi _nguoiGoi;

    public BangGiaService(IBangGiaRepository repo, ILoaiPhongRepository loaiPhong, INhatKy nhatKy, INguoiGoi nguoiGoi)
    {
        _repo = repo;
        _loaiPhong = loaiPhong;
        _nhatKy = nhatKy;
        _nguoiGoi = nguoiGoi;
    }

    public async Task<KetQuaPhanTrang<BangGiaDto>> DanhSachAsync(LocBangGia loc)
    {
        KiemTra.SapXep(loc.SapXep, "ten", "gia", "doUuTien", "ngayBatDau");
        var kq = await _repo.DanhSachAsync(loc);
        return new(kq.DuLieu.Select(SangDto).ToList(), kq.Trang, kq.KichThuoc, kq.TongSo);
    }

    public async Task<BangGiaDto> LayTheoIdAsync(int id) => SangDto(
        await _repo.LayTheoIdAsync(id) ?? throw LoiNghiepVu.KhongTimThay($"Không có bảng giá mã {id}."));

    public async Task<BangGiaDto> ThemAsync(LuuBangGiaRequest yeuCau)
    {
        var bangGia = await TuYeuCauAsync(yeuCau);
        using var gd = GiaoDich.Moi();
        var id = await _repo.ThemAsync(bangGia);
        var moi = await LayTheoIdAsync(id);
        await LuuLichSuAsync(moi);
        await _nhatKy.GhiAsync("Them", "BangGia", id, null, moi);
        gd.Complete();
        return moi;
    }

    public async Task<BangGiaDto> SuaAsync(int id, LuuBangGiaRequest yeuCau)
    {
        var bangGia = await TuYeuCauAsync(yeuCau);
        bangGia.Id = id;
        using var gd = GiaoDich.Moi();
        var cu = await LayTheoIdAsync(id);
        await _repo.SuaAsync(bangGia);
        var moi = await LayTheoIdAsync(id);
        await LuuLichSuAsync(moi);   // mỗi lần sửa thêm một phiên bản
        await _nhatKy.GhiAsync("Sua", "BangGia", id, cu, moi);
        gd.Complete();
        return moi;
    }

    public async Task XoaAsync(int id)
    {
        using var gd = GiaoDich.Moi();
        var cu = await LayTheoIdAsync(id);
        await _repo.XoaAsync(id);
        await _nhatKy.GhiAsync("Xoa", "BangGia", id, cu, null);
        gd.Complete();
    }

    public async Task<IReadOnlyList<LichSuBangGiaDto>> LichSuAsync(int id)
    {
        var lichSu = (await _repo.LayLichSuAsync(id)).ToList();
        // Bảng giá đã xoá vẫn xem được lịch sử
        if (lichSu.Count == 0) await LayTheoIdAsync(id);
        return lichSu.Select(l => new LichSuBangGiaDto(
            l.PhienBan, l.NguoiSua, l.TenNguoiSua, DateTime.SpecifyKind(l.SuaLucUtc, DateTimeKind.Utc),
            JsonSerializer.Deserialize<JsonElement>(l.DuLieuJson))).ToList();
    }

    public async Task<KetQuaTraGia> TraGiaAsync(TraGiaRequest yeuCau)
    {
        var tu = yeuCau.TuNgay!.Value;
        var den = yeuCau.DenNgay!.Value;
        if (den <= tu)
            throw new LoiNghiepVu(400, "KHOANG_NGAY_SAI", "denNgay phải sau tuNgay.");

        var loaiPhong = await _loaiPhong.LayTheoIdAsync(yeuCau.LoaiPhongId)
                        ?? throw LoiNghiepVu.KhongTimThay($"Không có loại phòng mã {yeuCau.LoaiPhongId}.");
        var bangGia = (await _repo.LayApDungAsync(yeuCau.LoaiPhongId)).ToList();
        var ngayNhan = NgayVietNam(tu);

        if (yeuCau.KieuGia == "TheoGio")
        {
            if (den - tu > TimeSpan.FromHours(24))
                throw new LoiNghiepVu(422, "QUA_24_GIO", "Thuê theo giờ không quá 24 giờ, hãy đặt theo đêm.");
            var giaGio = TinhGia.Chon(bangGia, "TheoGio", ngayNhan)
                         ?? throw new LoiNghiepVu(422, "CHUA_CO_GIA_GIO", "Loại phòng này chưa có giá theo giờ.");
            var soGio = TinhGia.SoGio(den - tu);
            var tran = TinhGia.MotDem(bangGia, loaiPhong.GiaCoBan, ngayNhan).Gia;
            return new(yeuCau.LoaiPhongId, "TheoGio", Array.Empty<GiaMotDem>(), soGio, TinhGia.TheoGio(giaGio, soGio, tran));
        }

        var soDem = NgayVietNam(den).DayNumber - ngayNhan.DayNumber;
        if (soDem < 1 || soDem > SoDemToiDa)
            throw new LoiNghiepVu(400, "KHOANG_NGAY_SAI", $"Số đêm phải từ 1 đến {SoDemToiDa}.");

        var cacDem = Enumerable.Range(0, soDem)
            .Select(i => TinhGia.MotDem(bangGia, loaiPhong.GiaCoBan, ngayNhan.AddDays(i)))
            .ToList();
        return new(yeuCau.LoaiPhongId, "TheoDem", cacDem, null, cacDem.Sum(d => d.Gia));
    }

    private static DateOnly NgayVietNam(DateTimeOffset luc) => DateOnly.FromDateTime(luc.ToOffset(GioVietNam).DateTime);

    private Task LuuLichSuAsync(BangGiaDto g) =>
        _repo.LuuLichSuAsync(g.Id, g.PhienBan, JsonSerializer.Serialize(g, Json), _nguoiGoi.Id);

    private async Task<BangGia> TuYeuCauAsync(LuuBangGiaRequest y)
    {
        KiemTra.TienNguyen(y.Gia, "gia");
        if (y.GiaGioThem is not null) KiemTra.TienNguyen(y.GiaGioThem.Value, "giaGioThem");
        if (y.KieuGia == "TheoGio" && y.GiaGioThem is null)
            throw new LoiNghiepVu(400, "THIEU_GIA_GIO_THEM", "Giá theo giờ cần có giaGioThem.");
        if ((y.NgayBatDau is null) != (y.NgayKetThuc is null) || y.NgayKetThuc < y.NgayBatDau)
            throw new LoiNghiepVu(400, "KHOANG_NGAY_SAI",
                "Giá theo mùa cần đủ ngayBatDau và ngayKetThuc, ngày kết thúc không trước ngày bắt đầu.");
        if (await _loaiPhong.LayTheoIdAsync(y.LoaiPhongId) is null)
            throw new LoiNghiepVu(422, "LOAI_PHONG_KHONG_TON_TAI", $"Không có loại phòng mã {y.LoaiPhongId}.");

        return new BangGia
        {
            LoaiPhongId = y.LoaiPhongId,
            Ten = y.Ten.Trim(),
            KieuGia = y.KieuGia,
            Gia = y.Gia,
            GiaGioThem = y.KieuGia == "TheoGio" ? y.GiaGioThem : null,
            ThuTrongTuan = y.ThuTrongTuan,
            NgayBatDau = y.NgayBatDau?.ToDateTime(TimeOnly.MinValue),
            NgayKetThuc = y.NgayKetThuc?.ToDateTime(TimeOnly.MinValue),
            DoUuTien = y.DoUuTien,
            DangHoatDong = y.DangHoatDong
        };
    }

    private static BangGiaDto SangDto(BangGia g) => new(
        g.Id, g.LoaiPhongId, g.TenLoaiPhong, g.Ten, g.KieuGia, g.ThuTrongTuan, Ngay(g.NgayBatDau), Ngay(g.NgayKetThuc),
        g.DoUuTien, g.Gia, g.GiaGioThem, g.PhienBan, g.DangHoatDong);

    private static DateOnly? Ngay(DateTime? d) => d is null ? null : DateOnly.FromDateTime(d.Value);
}
