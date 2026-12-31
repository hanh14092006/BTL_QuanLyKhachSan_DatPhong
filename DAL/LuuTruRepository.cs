using BLL;
using Dapper;
using Microsoft.Data.SqlClient;
using Model;

namespace DAL;

public class LuuTruRepository : ILuuTruRepository
{
    private readonly KetNoiCsdl _csdl;
    public LuuTruRepository(KetNoiCsdl csdl) => _csdl = csdl;

    public async Task<PhieuCuaDon?> LayPhieuTheoIdAsync(int phieuId)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.QuerySingleOrDefaultAsync<PhieuCuaDon>(
            "SELECT Id, DatPhongId, TrangThai FROM dbo.PhieuTinhTien WHERE Id = @phieuId", new { phieuId });
    }

    public Task<bool> DoiTrangThaiDonAsync(int datPhongId, string tu, string sang) => ChayAsync(@"
        UPDATE dbo.DatPhong SET TrangThai = @sang, CapNhatLucUtc = SYSUTCDATETIME()
        WHERE Id = @datPhongId AND TrangThai = @tu AND DaXoa = 0", new { datPhongId, tu, sang });

    public Task<bool> DoiTrangThaiPhongAsync(int phongId, string tu, string sang) => ChayAsync(@"
        UPDATE dbo.Phong SET TrangThai = @sang, CapNhatLucUtc = SYSUTCDATETIME()
        WHERE Id = @phongId AND TrangThai = @tu AND DaXoa = 0", new { phongId, tu, sang });

    public Task CapNhatGiayToAsync(int khachHangId, string loaiGiayTo, string soGiayTo) => ChayAsync(@"
        UPDATE dbo.KhachHang SET LoaiGiayTo = @loaiGiayTo, SoGiayTo = @soGiayTo, CapNhatLucUtc = SYSUTCDATETIME()
        WHERE Id = @khachHangId", new { khachHangId, loaiGiayTo, soGiayTo });

    public async Task GanPhongAsync(int chiTietId, int phongId, DateTime tuNgayUtc)
    {
        try
        {
            await ChayAsync("UPDATE dbo.ChiTietDatPhong SET PhongId = @phongId, TuNgay = @tuNgayUtc WHERE Id = @chiTietId",
                new { chiTietId, phongId, tuNgayUtc });
        }
        catch (SqlException loi) when (loi.Number == 50001)   // trigger chống trùng phòng
        {
            throw new LoiNghiepVu(409, "TRUNG_PHONG", "Phòng đã được đơn khác giữ.");
        }
    }

    public Task DongDongPhongAsync(int chiTietId, DateTime? denNgayUtc) => ChayAsync(
        denNgayUtc is null
            ? "UPDATE dbo.ChiTietDatPhong SET DangHoatDong = 0 WHERE Id = @chiTietId"
            : "UPDATE dbo.ChiTietDatPhong SET DenNgay = @denNgayUtc WHERE Id = @chiTietId",
        new { chiTietId, denNgayUtc });

    public Task ChuyenTienPhongAsync(int khoanId, int chiTietMoiId, decimal donGia, string moTa) => ChayAsync(@"
        UPDATE dbo.ChiTietPhieu SET ChiTietDatPhongId = @chiTietMoiId, DonGia = @donGia, MoTa = @moTa
        WHERE Id = @khoanId", new { khoanId, chiTietMoiId, donGia, moTa });

    public Task CapNhatTongTienPhongAsync(int datPhongId, decimal tong) => ChayAsync(
        "UPDATE dbo.DatPhong SET TongTamTinh = @tong, CapNhatLucUtc = SYSUTCDATETIME() WHERE Id = @datPhongId",
        new { datPhongId, tong });

    public async Task<int?> ThemKhoanDichVuAsync(KhoanPhieu khoan)
    {
        using var conn = _csdl.TaoKetNoi();
        // Chỉ chèn khi phiếu còn mở; UPDLOCK chặn người khác đóng phiếu giữa chừng
        return await conn.ExecuteScalarAsync<int?>(@"
            INSERT dbo.ChiTietPhieu (PhieuId, DichVuId, LoaiKhoan, MoTa, NgaySuDung, SoLuong, DonGia, ThueSuat, NguoiTao)
            SELECT Id, @DichVuId, @LoaiKhoan, @MoTa, @NgaySuDung, @SoLuong, @DonGia, @ThueSuat, @NguoiTao
            FROM dbo.PhieuTinhTien WITH (UPDLOCK)
            WHERE Id = @PhieuId AND TrangThai = 'DangMo';
            SELECT CASE WHEN @@ROWCOUNT = 1 THEN CAST(SCOPE_IDENTITY() AS int) END;", khoan);
    }

    public Task<bool> XoaKhoanAsync(int phieuId, int khoanId) => ChayAsync(@"
        DELETE t FROM dbo.ChiTietPhieu t
        JOIN dbo.PhieuTinhTien p WITH (UPDLOCK) ON p.Id = t.PhieuId
        WHERE t.Id = @khoanId AND t.PhieuId = @phieuId AND p.TrangThai = 'DangMo' AND t.LoaiKhoan <> 'TienPhong'",
        new { phieuId, khoanId });

    private async Task<bool> ChayAsync(string sql, object thamSo)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.ExecuteAsync(sql, thamSo) > 0;
    }
}
