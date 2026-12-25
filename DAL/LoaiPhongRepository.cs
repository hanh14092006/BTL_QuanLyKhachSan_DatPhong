using BLL;
using Dapper;
using Model;

namespace DAL;

public class LoaiPhongRepository : ILoaiPhongRepository
{
    private const string Cot = "Id, Ten, MoTa, SoNguoiLonToiDa, SoTreEmToiDa, GiaCoBan, TienNghi";
    private readonly KetNoiCsdl _csdl;
    public LoaiPhongRepository(KetNoiCsdl csdl) => _csdl = csdl;

    public async Task<IEnumerable<LoaiPhong>> LayTatCaAsync()
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.QueryAsync<LoaiPhong>(
            $"SELECT {Cot} FROM dbo.LoaiPhong WHERE DaXoa = 0 ORDER BY Ten");
    }

    public async Task<LoaiPhong?> LayTheoIdAsync(int id)
    {
        using var conn = _csdl.TaoKetNoi();
        // @id là tham số, không nối chuỗi: chống SQL Injection
        return await conn.QuerySingleOrDefaultAsync<LoaiPhong>(
            $"SELECT {Cot} FROM dbo.LoaiPhong WHERE Id = @id AND DaXoa = 0", new { id });
    }
}
