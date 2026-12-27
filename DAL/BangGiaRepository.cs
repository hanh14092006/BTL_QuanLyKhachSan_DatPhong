using BLL;
using Dapper;
using Model;

namespace DAL;

public class BangGiaRepository : IBangGiaRepository
{
    private const string Cot = @"g.Id, g.LoaiPhongId, l.Ten AS TenLoaiPhong, g.Ten, g.KieuGia, g.ThuTrongTuan,
        g.NgayBatDau, g.NgayKetThuc, g.DoUuTien, g.Gia, g.GiaGioThem, g.PhienBan, g.DangHoatDong";
    private const string Bang = "FROM dbo.BangGia g JOIN dbo.LoaiPhong l ON l.Id = g.LoaiPhongId";
    private readonly KetNoiCsdl _csdl;
    public BangGiaRepository(KetNoiCsdl csdl) => _csdl = csdl;

    public async Task<KetQuaPhanTrang<BangGia>> DanhSachAsync(LocBangGia loc)
    {
        const string nguon = Bang + @"
            WHERE g.DaXoa = 0
              AND (@mau IS NULL OR g.Ten LIKE @mau)
              AND (@LoaiPhongId IS NULL OR g.LoaiPhongId = @LoaiPhongId)
              AND (@KieuGia IS NULL OR g.KieuGia = @KieuGia)";
        var thuTu = loc.SapXep switch
        {
            "gia" => "g.Gia", "doUuTien" => "g.DoUuTien", "ngayBatDau" => "g.NgayBatDau", _ => "g.Ten"
        };

        using var conn = _csdl.TaoKetNoi();
        return await PhanTrang.DocAsync<BangGia>(conn, Cot, nguon, thuTu, loc,
            new DynamicParameters(new { loc.LoaiPhongId, loc.KieuGia }));
    }

    public async Task<BangGia?> LayTheoIdAsync(int id)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.QuerySingleOrDefaultAsync<BangGia>(
            $"SELECT {Cot} {Bang} WHERE g.Id = @id AND g.DaXoa = 0", new { id });
    }

    public async Task<IEnumerable<BangGia>> LayApDungAsync(int loaiPhongId)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.QueryAsync<BangGia>(
            $"SELECT {Cot} {Bang} WHERE g.LoaiPhongId = @loaiPhongId AND g.DaXoa = 0 AND g.DangHoatDong = 1",
            new { loaiPhongId });
    }

    public async Task<int> ThemAsync(BangGia bangGia)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT dbo.BangGia (LoaiPhongId, Ten, KieuGia, ThuTrongTuan, NgayBatDau, NgayKetThuc,
                                DoUuTien, Gia, GiaGioThem, DangHoatDong)
            VALUES (@LoaiPhongId, @Ten, @KieuGia, @ThuTrongTuan, @NgayBatDau, @NgayKetThuc,
                    @DoUuTien, @Gia, @GiaGioThem, @DangHoatDong);
            SELECT CAST(SCOPE_IDENTITY() AS int);", bangGia);
    }

    // Tăng phiên bản ngay trong câu UPDATE nên hai người sửa cùng lúc không trùng số
    public async Task<int> SuaAsync(BangGia bangGia)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.ExecuteScalarAsync<int>(@"
            UPDATE dbo.BangGia
            SET LoaiPhongId = @LoaiPhongId, Ten = @Ten, KieuGia = @KieuGia, ThuTrongTuan = @ThuTrongTuan,
                NgayBatDau = @NgayBatDau, NgayKetThuc = @NgayKetThuc, DoUuTien = @DoUuTien, Gia = @Gia,
                GiaGioThem = @GiaGioThem, DangHoatDong = @DangHoatDong,
                PhienBan = PhienBan + 1, CapNhatLucUtc = SYSUTCDATETIME()
            OUTPUT inserted.PhienBan
            WHERE Id = @Id AND DaXoa = 0", bangGia);
    }

    public async Task XoaAsync(int id)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.ExecuteAsync(
            "UPDATE dbo.BangGia SET DaXoa = 1, CapNhatLucUtc = SYSUTCDATETIME() WHERE Id = @id", new { id });
    }

    public async Task LuuLichSuAsync(int bangGiaId, int phienBan, string duLieuJson, int? nguoiSua)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.ExecuteAsync(@"
            INSERT dbo.LichSuBangGia (BangGiaId, PhienBan, DuLieuJson, NguoiSua)
            VALUES (@bangGiaId, @phienBan, @duLieuJson, @nguoiSua)",
            new { bangGiaId, phienBan, duLieuJson, nguoiSua });
    }

    public async Task<IEnumerable<LichSuBangGia>> LayLichSuAsync(int bangGiaId)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.QueryAsync<LichSuBangGia>(@"
            SELECT h.PhienBan, h.NguoiSua, u.HoTen AS TenNguoiSua, h.SuaLucUtc, h.DuLieuJson
            FROM dbo.LichSuBangGia h LEFT JOIN dbo.NguoiDung u ON u.Id = h.NguoiSua
            WHERE h.BangGiaId = @bangGiaId
            ORDER BY h.PhienBan DESC", new { bangGiaId });
    }
}
