using BLL;
using Dapper;
using Model;

namespace DAL;

public class DichVuRepository : IDichVuRepository
{
    private const string Cot = "Id, Ma, Ten, NhomDichVu, DonGia, ThueSuat, DangHoatDong";
    private readonly KetNoiCsdl _csdl;
    public DichVuRepository(KetNoiCsdl csdl) => _csdl = csdl;

    public async Task<KetQuaPhanTrang<DichVu>> DanhSachAsync(LocDichVu loc)
    {
        const string nguon = @"FROM dbo.DichVu
            WHERE DaXoa = 0
              AND (@mau IS NULL OR Ma LIKE @mau OR Ten LIKE @mau)
              AND (@NhomDichVu IS NULL OR NhomDichVu = @NhomDichVu)";
        var thuTu = loc.SapXep switch { "ma" => "Ma", "donGia" => "DonGia", _ => "Ten" };

        using var conn = _csdl.TaoKetNoi();
        return await PhanTrang.DocAsync<DichVu>(conn, Cot, nguon, thuTu, loc,
            new DynamicParameters(new { loc.NhomDichVu }));
    }

    public async Task<DichVu?> LayTheoIdAsync(int id)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.QuerySingleOrDefaultAsync<DichVu>(
            $"SELECT {Cot} FROM dbo.DichVu WHERE Id = @id AND DaXoa = 0", new { id });
    }

    public async Task<int> ThemAsync(DichVu dichVu)
    {
        using var conn = _csdl.TaoKetNoi();
        return await PhanTrang.ChanTrungAsync(() => conn.ExecuteScalarAsync<int>(@"
            INSERT dbo.DichVu (Ma, Ten, NhomDichVu, DonGia, ThueSuat, DangHoatDong)
            VALUES (@Ma, @Ten, @NhomDichVu, @DonGia, @ThueSuat, @DangHoatDong);
            SELECT CAST(SCOPE_IDENTITY() AS int);", dichVu), "TRUNG_MA", "Mã dịch vụ đã tồn tại.");
    }

    public async Task SuaAsync(DichVu dichVu)
    {
        using var conn = _csdl.TaoKetNoi();
        await PhanTrang.ChanTrungAsync(() => conn.ExecuteAsync(@"
            UPDATE dbo.DichVu
            SET Ma = @Ma, Ten = @Ten, NhomDichVu = @NhomDichVu, DonGia = @DonGia,
                ThueSuat = @ThueSuat, DangHoatDong = @DangHoatDong
            WHERE Id = @Id AND DaXoa = 0", dichVu), "TRUNG_MA", "Mã dịch vụ đã tồn tại.");
    }

    public async Task XoaAsync(int id)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.ExecuteAsync("UPDATE dbo.DichVu SET DaXoa = 1 WHERE Id = @id", new { id });
    }
}
