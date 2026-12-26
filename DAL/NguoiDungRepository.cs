using BLL;
using Dapper;
using Microsoft.Data.SqlClient;
using Model;

namespace DAL;

public class NguoiDungRepository : INguoiDungRepository
{
    private const string Chon = @"
        SELECT n.Id, n.VaiTroId, v.Ten AS VaiTro, n.Email, n.MatKhauBam, n.HoTen, n.SoDienThoai, n.DangHoatDong
        FROM dbo.NguoiDung n JOIN dbo.VaiTro v ON v.Id = n.VaiTroId
        WHERE n.DaXoa = 0 AND ";

    private readonly KetNoiCsdl _csdl;
    public NguoiDungRepository(KetNoiCsdl csdl) => _csdl = csdl;

    public async Task<NguoiDung?> TimTheoEmailAsync(string email)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.QuerySingleOrDefaultAsync<NguoiDung>(Chon + "n.Email = @email", new { email });
    }

    public async Task<NguoiDung?> TimTheoIdAsync(int id)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.QuerySingleOrDefaultAsync<NguoiDung>(Chon + "n.Id = @id", new { id });
    }

    // Tài khoản và hồ sơ khách phải cùng được tạo, hoặc không tạo gì cả (transaction)
    public async Task<int> TaoKhachAsync(NguoiDung nguoiDung)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.OpenAsync();
        using var giaoDich = conn.BeginTransaction();
        try
        {
            var id = await conn.ExecuteScalarAsync<int>(@"
                INSERT dbo.NguoiDung (VaiTroId, Email, MatKhauBam, HoTen, SoDienThoai)
                VALUES (@VaiTroId, @Email, @MatKhauBam, @HoTen, @SoDienThoai);
                SELECT CAST(SCOPE_IDENTITY() AS int);", nguoiDung, giaoDich);

            await conn.ExecuteAsync(@"
                INSERT dbo.KhachHang (NguoiDungId, HoTen, Email, SoDienThoai)
                VALUES (@id, @HoTen, @Email, @SoDienThoai);",
                new { id, nguoiDung.HoTen, nguoiDung.Email, nguoiDung.SoDienThoai }, giaoDich);

            giaoDich.Commit();
            return id;
        }
        catch (SqlException loi) when (loi.Number is 2601 or 2627)
        {
            // Hai người đăng ký cùng email một lúc: unique index chặn người đến sau
            throw new LoiNghiepVu(409, "TRUNG_EMAIL", "Email này đã được đăng ký.");
        }
    }

    public async Task LuuMaLamMoiAsync(int nguoiDungId, string maBam, DateTime hetHanUtc)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.ExecuteAsync(@"
            INSERT dbo.MaXacThuc (NguoiDungId, LoaiMa, MaBam, HetHanLucUtc)
            VALUES (@nguoiDungId, 'LamMoi', @maBam, @hetHanUtc);",
            new { nguoiDungId, maBam, hetHanUtc });
    }
}
