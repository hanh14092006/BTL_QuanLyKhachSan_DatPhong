using BLL;
using Dapper;
using Model;

namespace DAL;

public class PhongRepository : IPhongRepository
{
    private const string Cot = @"p.Id, p.LoaiPhongId, l.Ten AS TenLoaiPhong, p.SoPhong, p.Tang,
        p.TrangThai, p.GhiChu, p.PhienBanDong";
    private const string Bang = "FROM dbo.Phong p JOIN dbo.LoaiPhong l ON l.Id = p.LoaiPhongId";
    private readonly KetNoiCsdl _csdl;
    public PhongRepository(KetNoiCsdl csdl) => _csdl = csdl;

    public async Task<KetQuaPhanTrang<Phong>> DanhSachAsync(LocPhong loc)
    {
        const string nguon = Bang + @"
            WHERE p.DaXoa = 0
              AND (@mau IS NULL OR p.SoPhong LIKE @mau OR p.GhiChu LIKE @mau)
              AND (@Tang IS NULL OR p.Tang = @Tang)
              AND (@LoaiPhongId IS NULL OR p.LoaiPhongId = @LoaiPhongId)
              AND (@TrangThai IS NULL OR p.TrangThai = @TrangThai)";
        var thuTu = loc.SapXep switch { "tang" => "p.Tang", "trangThai" => "p.TrangThai", _ => "p.SoPhong" };

        using var conn = _csdl.TaoKetNoi();
        return await PhanTrang.DocAsync<Phong>(conn, Cot, nguon, thuTu, loc,
            new DynamicParameters(new { loc.Tang, loc.LoaiPhongId, loc.TrangThai }));
    }

    public async Task<Phong?> LayTheoIdAsync(int id)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.QuerySingleOrDefaultAsync<Phong>(
            $"SELECT {Cot} {Bang} WHERE p.Id = @id AND p.DaXoa = 0", new { id });
    }

    public async Task<int> ThemAsync(Phong phong)
    {
        using var conn = _csdl.TaoKetNoi();
        return await PhanTrang.ChanTrungAsync(() => conn.ExecuteScalarAsync<int>(@"
            INSERT dbo.Phong (LoaiPhongId, SoPhong, Tang, GhiChu)
            VALUES (@LoaiPhongId, @SoPhong, @Tang, @GhiChu);
            SELECT CAST(SCOPE_IDENTITY() AS int);", phong), "TRUNG_SO_PHONG", "Số phòng đã tồn tại.");
    }

    // Chỉ sửa khi phiên bản còn đúng như lúc người dùng đọc (khoá lạc quan)
    public async Task<bool> SuaAsync(Phong phong)
    {
        using var conn = _csdl.TaoKetNoi();
        return await PhanTrang.ChanTrungAsync(() => conn.ExecuteAsync(@"
            UPDATE dbo.Phong
            SET LoaiPhongId = @LoaiPhongId, SoPhong = @SoPhong, Tang = @Tang, GhiChu = @GhiChu,
                CapNhatLucUtc = SYSUTCDATETIME()
            WHERE Id = @Id AND DaXoa = 0 AND PhienBanDong = @PhienBanDong", phong),
            "TRUNG_SO_PHONG", "Số phòng đã tồn tại.") > 0;
    }

    public async Task<bool> DoiTrangThaiAsync(int id, string trangThai, byte[] phienBanDong)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.ExecuteAsync(@"
            UPDATE dbo.Phong SET TrangThai = @trangThai, CapNhatLucUtc = SYSUTCDATETIME()
            WHERE Id = @id AND DaXoa = 0 AND PhienBanDong = @phienBanDong",
            new { id, trangThai, phienBanDong }) > 0;
    }

    public async Task<bool> XoaAsync(int id)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.ExecuteAsync(@"
            UPDATE dbo.Phong SET DaXoa = 1, CapNhatLucUtc = SYSUTCDATETIME()
            WHERE Id = @id AND DaXoa = 0 AND TrangThai <> 'DangO'
              AND NOT EXISTS (SELECT 1 FROM dbo.ChiTietDatPhong
                              WHERE PhongId = @id AND DangHoatDong = 1 AND DenNgay > SYSUTCDATETIME())",
            new { id }) > 0;
    }
}
