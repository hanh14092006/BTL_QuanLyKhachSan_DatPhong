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

    // Đánh dấu "đã dùng" và kiểm tra hợp lệ trong CÙNG một câu lệnh,
    // nên hai request dùng chung một mã thì chỉ một cái thành công.
    private const string DungMa = @"
        UPDATE dbo.MaXacThuc SET DaDungLucUtc = SYSUTCDATETIME()
        OUTPUT inserted.Id, inserted.NguoiDungId
        WHERE MaBam = @maBam AND LoaiMa = @loai
          AND DaDungLucUtc IS NULL AND ThuHoiLucUtc IS NULL AND HetHanLucUtc > SYSUTCDATETIME()";

    private const string ThuHoiTatCa = @"
        UPDATE dbo.MaXacThuc SET ThuHoiLucUtc = SYSUTCDATETIME()
        WHERE NguoiDungId = @nguoiDungId AND LoaiMa = @loai AND ThuHoiLucUtc IS NULL";

    private class MaDaDung
    {
        public long Id { get; set; }
        public int NguoiDungId { get; set; }
    }

    public async Task<int?> XoayMaLamMoiAsync(string maBamCu, string maBamMoi, DateTime hetHanUtc)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.OpenAsync();
        using var giaoDich = conn.BeginTransaction();

        var cu = await conn.QuerySingleOrDefaultAsync<MaDaDung>(DungMa, new { maBam = maBamCu, loai = "LamMoi" }, giaoDich);
        if (cu is null)
        {
            // Mã đã dùng rồi mà còn bị đem dùng lại: có thể đã bị lộ, thu hồi mọi phiên của người này
            var chu = await conn.ExecuteScalarAsync<int?>(
                "SELECT NguoiDungId FROM dbo.MaXacThuc WHERE MaBam = @maBamCu AND LoaiMa = 'LamMoi' AND DaDungLucUtc IS NOT NULL",
                new { maBamCu }, giaoDich);
            if (chu is not null)
                await conn.ExecuteAsync(ThuHoiTatCa, new { nguoiDungId = chu.Value, loai = "LamMoi" }, giaoDich);
            giaoDich.Commit();
            return null;
        }

        var idMoi = await conn.ExecuteScalarAsync<long>(@"
            INSERT dbo.MaXacThuc (NguoiDungId, LoaiMa, MaBam, HetHanLucUtc)
            VALUES (@NguoiDungId, 'LamMoi', @maBamMoi, @hetHanUtc);
            SELECT CAST(SCOPE_IDENTITY() AS bigint);",
            new { cu.NguoiDungId, maBamMoi, hetHanUtc }, giaoDich);
        await conn.ExecuteAsync("UPDATE dbo.MaXacThuc SET MaThayTheId = @idMoi WHERE Id = @Id",
            new { idMoi, cu.Id }, giaoDich);

        giaoDich.Commit();
        return cu.NguoiDungId;
    }

    public async Task ThuHoiMaLamMoiAsync(string maBam)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.ExecuteAsync(@"
            UPDATE dbo.MaXacThuc SET ThuHoiLucUtc = SYSUTCDATETIME()
            WHERE MaBam = @maBam AND LoaiMa = 'LamMoi' AND ThuHoiLucUtc IS NULL", new { maBam });
    }

    public async Task LuuMaDatLaiAsync(int nguoiDungId, string maBam, DateTime hetHanUtc)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.OpenAsync();
        using var giaoDich = conn.BeginTransaction();
        // Xin mã mới thì mã cũ hết tác dụng
        await conn.ExecuteAsync(ThuHoiTatCa, new { nguoiDungId, loai = "DatLaiMatKhau" }, giaoDich);
        await conn.ExecuteAsync(@"
            INSERT dbo.MaXacThuc (NguoiDungId, LoaiMa, MaBam, HetHanLucUtc)
            VALUES (@nguoiDungId, 'DatLaiMatKhau', @maBam, @hetHanUtc)",
            new { nguoiDungId, maBam, hetHanUtc }, giaoDich);
        giaoDich.Commit();
    }

    public async Task<bool> DatLaiMatKhauAsync(string maBam, string matKhauBam)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.OpenAsync();
        using var giaoDich = conn.BeginTransaction();

        var ma = await conn.QuerySingleOrDefaultAsync<MaDaDung>(DungMa, new { maBam, loai = "DatLaiMatKhau" }, giaoDich);
        if (ma is null) return false;

        await conn.ExecuteAsync(
            "UPDATE dbo.NguoiDung SET MatKhauBam = @matKhauBam, CapNhatLucUtc = SYSUTCDATETIME() WHERE Id = @NguoiDungId",
            new { matKhauBam, ma.NguoiDungId }, giaoDich);
        // Đổi mật khẩu xong thì đăng xuất mọi thiết bị
        await conn.ExecuteAsync(ThuHoiTatCa, new { nguoiDungId = ma.NguoiDungId, loai = "LamMoi" }, giaoDich);

        giaoDich.Commit();
        return true;
    }
}
