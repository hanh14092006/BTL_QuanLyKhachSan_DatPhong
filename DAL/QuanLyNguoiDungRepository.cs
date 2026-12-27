using BLL;
using Dapper;
using Microsoft.Data.SqlClient;
using Model;

namespace DAL;

public class QuanLyNguoiDungRepository : IQuanLyNguoiDungRepository
{
    private readonly KetNoiCsdl _csdl;
    public QuanLyNguoiDungRepository(KetNoiCsdl csdl) => _csdl = csdl;

    public async Task<KetQuaPhanTrang<NguoiDung>> DanhSachAsync(LocNguoiDung loc)
    {
        // Tên cột chỉ lấy từ danh sách cố định này, không bao giờ lấy thẳng từ người dùng
        var cot = loc.SapXep switch { "email" => "n.Email", "vaiTro" => "v.Ten", _ => "n.HoTen" };
        var chieu = loc.Giam ? "DESC" : "ASC";

        const string nguon = @"
            FROM dbo.NguoiDung n JOIN dbo.VaiTro v ON v.Id = n.VaiTroId
            WHERE n.DaXoa = 0 AND (@mau IS NULL OR n.HoTen LIKE @mau OR n.Email LIKE @mau)";

        var thamSo = new
        {
            mau = MauTim(loc.TuKhoa),
            boQua = (loc.Trang - 1) * loc.KichThuoc,
            lay = loc.KichThuoc
        };

        using var conn = _csdl.TaoKetNoi();
        var tongSo = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) " + nguon, thamSo);
        var duLieu = await conn.QueryAsync<NguoiDung>($@"
            SELECT n.Id, n.VaiTroId, v.Ten AS VaiTro, n.Email, n.HoTen, n.SoDienThoai, n.DangHoatDong
            {nguon}
            ORDER BY {cot} {chieu}, n.Id
            OFFSET @boQua ROWS FETCH NEXT @lay ROWS ONLY", thamSo);

        return new(duLieu, loc.Trang, loc.KichThuoc, tongSo);
    }

    // %, _ và [ là ký tự đặc biệt của LIKE: bọc lại để tìm đúng chữ người dùng gõ
    private static string? MauTim(string? tuKhoa) =>
        string.IsNullOrWhiteSpace(tuKhoa)
            ? null
            : "%" + tuKhoa.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";

    // Tài khoản khách phải có hồ sơ trong bảng KhachHang
    private const string TaoHoSoKhach = @"
        IF @VaiTroId = 4 AND NOT EXISTS (SELECT 1 FROM dbo.KhachHang WHERE NguoiDungId = @Id)
            INSERT dbo.KhachHang (NguoiDungId, HoTen, Email, SoDienThoai)
            VALUES (@Id, @HoTen, @Email, @SoDienThoai);";

    public async Task<int> ThemAsync(NguoiDung nguoiDung)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.OpenAsync();
        using var giaoDich = conn.BeginTransaction();
        try
        {
            nguoiDung.Id = await conn.ExecuteScalarAsync<int>(@"
                INSERT dbo.NguoiDung (VaiTroId, Email, MatKhauBam, HoTen, SoDienThoai, DangHoatDong)
                VALUES (@VaiTroId, @Email, @MatKhauBam, @HoTen, @SoDienThoai, @DangHoatDong);
                SELECT CAST(SCOPE_IDENTITY() AS int);", nguoiDung, giaoDich);
            await conn.ExecuteAsync(TaoHoSoKhach, nguoiDung, giaoDich);
            giaoDich.Commit();
            return nguoiDung.Id;
        }
        catch (SqlException loi) when (loi.Number is 2601 or 2627)
        {
            throw new LoiNghiepVu(409, "TRUNG_EMAIL", "Email này đã được đăng ký.");
        }
    }

    public async Task SuaAsync(NguoiDung nguoiDung, bool thuHoiPhien)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.OpenAsync();
        using var giaoDich = conn.BeginTransaction();
        try
        {
            await conn.ExecuteAsync(@"
                UPDATE dbo.NguoiDung
                SET VaiTroId = @VaiTroId, Email = @Email, HoTen = @HoTen, SoDienThoai = @SoDienThoai,
                    DangHoatDong = @DangHoatDong, CapNhatLucUtc = SYSUTCDATETIME()
                WHERE Id = @Id AND DaXoa = 0;", nguoiDung, giaoDich);
            await conn.ExecuteAsync(TaoHoSoKhach, nguoiDung, giaoDich);
            if (thuHoiPhien)
                await conn.ExecuteAsync(@"
                    UPDATE dbo.MaXacThuc SET ThuHoiLucUtc = SYSUTCDATETIME()
                    WHERE NguoiDungId = @Id AND LoaiMa = 'LamMoi' AND ThuHoiLucUtc IS NULL;",
                    new { nguoiDung.Id }, giaoDich);
            giaoDich.Commit();
        }
        catch (SqlException loi) when (loi.Number is 2601 or 2627)
        {
            throw new LoiNghiepVu(409, "TRUNG_EMAIL", "Email này đã được đăng ký.");
        }
    }
}
