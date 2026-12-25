using Dapper;
using Microsoft.Data.SqlClient;

namespace DAL;

// Nơi duy nhất giữ chuỗi kết nối; repository nào cần thì xin kết nối ở đây.
public class KetNoiCsdl
{
    private readonly string _chuoiKetNoi;
    public KetNoiCsdl(string chuoiKetNoi) => _chuoiKetNoi = chuoiKetNoi;

    public SqlConnection TaoKetNoi() => new(_chuoiKetNoi);

    public async Task KiemTraAsync()
    {
        using var conn = TaoKetNoi();
        await conn.ExecuteScalarAsync<int>("SELECT 1");
    }
}
