using BLL;
using Dapper;
using Model;

namespace DAL;

public class LoaiPhongRepository : ILoaiPhongRepository
{
    private const string Cot = "Id, Ten, MoTa, SoNguoiLonToiDa, SoTreEmToiDa, GiaCoBan, TienNghi";
    private readonly KetNoiCsdl _csdl;
    public LoaiPhongRepository(KetNoiCsdl csdl) => _csdl = csdl;

    public async Task<KetQuaPhanTrang<LoaiPhong>> DanhSachAsync(LocLoaiPhong loc)
    {
        const string nguon = @"FROM dbo.LoaiPhong
            WHERE DaXoa = 0
              AND (@mau IS NULL OR Ten LIKE @mau OR TienNghi LIKE @mau)
              AND (@SoNguoi IS NULL OR SoNguoiLonToiDa >= @SoNguoi)";
        var thuTu = loc.SapXep switch { "giaCoBan" => "GiaCoBan", "soNguoiLonToiDa" => "SoNguoiLonToiDa", _ => "Ten" };

        using var conn = _csdl.TaoKetNoi();
        return await PhanTrang.DocAsync<LoaiPhong>(conn, Cot, nguon, thuTu, loc, new DynamicParameters(new { loc.SoNguoi }));
    }

    public async Task<LoaiPhong?> LayTheoIdAsync(int id)
    {
        using var conn = _csdl.TaoKetNoi();
        // @id là tham số, không nối chuỗi: chống SQL Injection
        return await conn.QuerySingleOrDefaultAsync<LoaiPhong>(
            $"SELECT {Cot} FROM dbo.LoaiPhong WHERE Id = @id AND DaXoa = 0", new { id });
    }

    public async Task<int> ThemAsync(LoaiPhong loaiPhong)
    {
        using var conn = _csdl.TaoKetNoi();
        return await PhanTrang.ChanTrungAsync(() => conn.ExecuteScalarAsync<int>(@"
            INSERT dbo.LoaiPhong (Ten, MoTa, SoNguoiLonToiDa, SoTreEmToiDa, GiaCoBan, TienNghi)
            VALUES (@Ten, @MoTa, @SoNguoiLonToiDa, @SoTreEmToiDa, @GiaCoBan, @TienNghi);
            SELECT CAST(SCOPE_IDENTITY() AS int);", loaiPhong), "TRUNG_TEN", "Tên loại phòng đã tồn tại.");
    }

    public async Task SuaAsync(LoaiPhong loaiPhong)
    {
        using var conn = _csdl.TaoKetNoi();
        await PhanTrang.ChanTrungAsync(() => conn.ExecuteAsync(@"
            UPDATE dbo.LoaiPhong
            SET Ten = @Ten, MoTa = @MoTa, SoNguoiLonToiDa = @SoNguoiLonToiDa, SoTreEmToiDa = @SoTreEmToiDa,
                GiaCoBan = @GiaCoBan, TienNghi = @TienNghi, CapNhatLucUtc = SYSUTCDATETIME()
            WHERE Id = @Id AND DaXoa = 0", loaiPhong), "TRUNG_TEN", "Tên loại phòng đã tồn tại.");
    }

    public async Task<bool> XoaAsync(int id)
    {
        using var conn = _csdl.TaoKetNoi();
        // Kiểm tra và xoá trong cùng một câu lệnh
        return await conn.ExecuteAsync(@"
            UPDATE dbo.LoaiPhong SET DaXoa = 1, CapNhatLucUtc = SYSUTCDATETIME()
            WHERE Id = @id AND DaXoa = 0
              AND NOT EXISTS (SELECT 1 FROM dbo.Phong WHERE LoaiPhongId = @id AND DaXoa = 0)
              AND NOT EXISTS (SELECT 1 FROM dbo.ChiTietDatPhong
                              WHERE LoaiPhongId = @id AND DangHoatDong = 1 AND DenNgay > SYSUTCDATETIME())",
            new { id }) > 0;
    }
}
