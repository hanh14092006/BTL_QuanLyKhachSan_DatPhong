using BLL;
using Dapper;
using Model;

namespace DAL;

public class KhachHangRepository : IKhachHangRepository
{
    private const string Cot = "Id, NguoiDungId, HoTen, Email, SoDienThoai, LoaiGiayTo, SoGiayTo, QuocTich, DiaChi";
    private readonly KetNoiCsdl _csdl;
    public KhachHangRepository(KetNoiCsdl csdl) => _csdl = csdl;

    public async Task<KetQuaPhanTrang<KhachHang>> DanhSachAsync(LocKhachHang loc, int? chiCuaNguoiDung)
    {
        const string nguon = @"FROM dbo.KhachHang
            WHERE DaXoa = 0
              AND (@chiCuaNguoiDung IS NULL OR NguoiDungId = @chiCuaNguoiDung)
              AND (@mau IS NULL OR HoTen LIKE @mau OR Email LIKE @mau)
              AND (@SoDienThoai IS NULL OR SoDienThoai = @SoDienThoai)
              AND (@SoGiayTo IS NULL OR SoGiayTo = @SoGiayTo)";
        var thuTu = loc.SapXep switch { "soDienThoai" => "SoDienThoai", _ => "HoTen" };

        using var conn = _csdl.TaoKetNoi();
        return await PhanTrang.DocAsync<KhachHang>(conn, Cot, nguon, thuTu, loc,
            new DynamicParameters(new { chiCuaNguoiDung, loc.SoDienThoai, loc.SoGiayTo }));
    }

    public async Task<KhachHang?> LayTheoIdAsync(int id)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.QuerySingleOrDefaultAsync<KhachHang>(
            $"SELECT {Cot} FROM dbo.KhachHang WHERE Id = @id AND DaXoa = 0", new { id });
    }

    public async Task<int> ThemAsync(KhachHang khachHang)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT dbo.KhachHang (HoTen, Email, SoDienThoai, LoaiGiayTo, SoGiayTo, QuocTich, DiaChi)
            VALUES (@HoTen, @Email, @SoDienThoai, @LoaiGiayTo, @SoGiayTo, @QuocTich, @DiaChi);
            SELECT CAST(SCOPE_IDENTITY() AS int);", khachHang);
    }

    public async Task SuaAsync(KhachHang khachHang)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.ExecuteAsync(@"
            UPDATE dbo.KhachHang
            SET HoTen = @HoTen, Email = @Email, SoDienThoai = @SoDienThoai, LoaiGiayTo = @LoaiGiayTo,
                SoGiayTo = @SoGiayTo, QuocTich = @QuocTich, DiaChi = @DiaChi, CapNhatLucUtc = SYSUTCDATETIME()
            WHERE Id = @Id AND DaXoa = 0", khachHang);
    }

    public async Task<bool> XoaAsync(int id)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.ExecuteAsync(@"
            UPDATE dbo.KhachHang SET DaXoa = 1, CapNhatLucUtc = SYSUTCDATETIME()
            WHERE Id = @id AND DaXoa = 0
              AND NOT EXISTS (SELECT 1 FROM dbo.DatPhong
                              WHERE KhachHangId = @id AND DaXoa = 0
                                AND TrangThai IN ('ChoXuLy','DaXacNhan','DaNhanPhong'))",
            new { id }) > 0;
    }
}
