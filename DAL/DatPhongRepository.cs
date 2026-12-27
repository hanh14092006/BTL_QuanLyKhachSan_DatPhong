using BLL;
using Dapper;
using Microsoft.Data.SqlClient;
using Model;

namespace DAL;

// Mỗi hàm mở rồi đóng kết nối ngay. Trong GiaoDich, các kết nối nối tiếp nhau
// dùng chung một giao dịch SQL nên khoá và dữ liệu cùng commit.
public class DatPhongRepository : IDatPhongRepository
{
    private const string Cot = @"d.Id, d.Ma, d.KhachHangId, k.HoTen AS TenKhach, k.SoDienThoai, k.Email,
        k.NguoiDungId AS NguoiDungIdCuaKhach, d.KenhId, kn.Ten AS TenKenh, d.TrangThai, d.KieuDat,
        d.NgayNhanPhong, d.NgayTraPhong, d.SoNguoiLon, d.SoTreEm, d.TienCoc, d.TongTamTinh, d.LyDoHuy,
        d.PhiHuy, d.GhiChu, d.PhienBanDong";
    private const string Bang = @"FROM dbo.DatPhong d
        JOIN dbo.KhachHang k ON k.Id = d.KhachHangId
        JOIN dbo.KenhDatPhong kn ON kn.Id = d.KenhId";
    private readonly KetNoiCsdl _csdl;
    public DatPhongRepository(KetNoiCsdl csdl) => _csdl = csdl;

    public async Task<IReadOnlyDictionary<string, string>> LayCauHinhAsync()
    {
        using var conn = _csdl.TaoKetNoi();
        var dong = await conn.QueryAsync<(string Khoa, string GiaTri)>(
            "SELECT KhoaCauHinh, GiaTri FROM dbo.CauHinhHeThong");
        return dong.ToDictionary(d => d.Khoa, d => d.GiaTri);
    }

    public async Task<IReadOnlyList<LoaiPhong>> LayCacLoaiAsync()
    {
        using var conn = _csdl.TaoKetNoi();
        return (await conn.QueryAsync<LoaiPhong>(@"
            SELECT Id, Ten, SoNguoiLonToiDa, SoTreEmToiDa, GiaCoBan FROM dbo.LoaiPhong
            WHERE DaXoa = 0 ORDER BY GiaCoBan, Id")).ToList();
    }

    public async Task<IReadOnlyList<Phong>> LayPhongBanDuocAsync(int loaiPhongId)
    {
        using var conn = _csdl.TaoKetNoi();
        return (await conn.QueryAsync<Phong>(@"
            SELECT Id, LoaiPhongId, SoPhong, Tang FROM dbo.Phong
            WHERE LoaiPhongId = @loaiPhongId AND DaXoa = 0 AND TrangThai <> 'BaoTri'
            ORDER BY SoPhong", new { loaiPhongId })).ToList();
    }

    public async Task<IReadOnlyList<DongDangGiu>> LayDongDangGiuAsync(int loaiPhongId, DateTime tuUtc, DateTime denUtc)
    {
        using var conn = _csdl.TaoKetNoi();
        return (await conn.QueryAsync<DongDangGiu>(@"
            SELECT PhongId, TuNgay, DenNgay FROM dbo.ChiTietDatPhong
            WHERE LoaiPhongId = @loaiPhongId AND DangHoatDong = 1 AND TuNgay < @denUtc AND DenNgay > @tuUtc",
            new { loaiPhongId, tuUtc, denUtc })).ToList();
    }

    public async Task<bool> KhoaLoaiPhongAsync(int loaiPhongId)
    {
        using var conn = _csdl.TaoKetNoi();
        var kq = await conn.ExecuteScalarAsync<int>(@"
            DECLARE @kq int;
            EXEC @kq = sp_getapplock @Resource = @ten, @LockMode = 'Exclusive',
                                     @LockOwner = 'Transaction', @LockTimeout = 10000;
            SELECT @kq;", new { ten = $"loaiphong:{loaiPhongId}" });
        return kq >= 0;
    }

    public async Task<bool> KenhHopLeAsync(byte kenhId)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.KenhDatPhong WHERE Id = @kenhId AND DangHoatDong = 1", new { kenhId }) > 0;
    }

    public async Task<int?> TimTheoKhoaAsync(string khoaChongTrung)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.QuerySingleOrDefaultAsync<int?>(
            "SELECT Id FROM dbo.DatPhong WHERE KhoaChongTrung = @khoaChongTrung", new { khoaChongTrung });
    }

    public async Task<KhachHang?> TimKhachTheoNguoiDungAsync(int nguoiDungId)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.QuerySingleOrDefaultAsync<KhachHang>(
            "SELECT TOP 1 Id, HoTen FROM dbo.KhachHang WHERE NguoiDungId = @nguoiDungId AND DaXoa = 0 ORDER BY Id",
            new { nguoiDungId });
    }

    public async Task<KhachHang?> TimKhachTheoTenSdtAsync(string hoTen, string soDienThoai)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.QuerySingleOrDefaultAsync<KhachHang>(@"
            SELECT TOP 1 Id, HoTen FROM dbo.KhachHang
            WHERE SoDienThoai = @soDienThoai AND HoTen = @hoTen AND DaXoa = 0 ORDER BY Id",
            new { hoTen, soDienThoai });
    }

    public async Task<int> TaoKhachAsync(KhachHang khachHang)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT dbo.KhachHang (NguoiDungId, HoTen, Email, SoDienThoai)
            VALUES (@NguoiDungId, @HoTen, @Email, @SoDienThoai);
            SELECT CAST(SCOPE_IDENTITY() AS int);", khachHang);
    }

    public async Task<KetQuaPhanTrang<DatPhong>> DanhSachAsync(
        LocDatPhong loc, DateTime? tuUtc, DateTime? denUtc, int? chiCuaNguoiDung)
    {
        const string nguon = Bang + @"
            WHERE d.DaXoa = 0
              AND (@chiCuaNguoiDung IS NULL OR k.NguoiDungId = @chiCuaNguoiDung)
              AND (@TrangThai IS NULL OR d.TrangThai = @TrangThai)
              AND (@KenhId IS NULL OR d.KenhId = @KenhId)
              AND (@tuUtc IS NULL OR d.NgayNhanPhong >= @tuUtc)
              AND (@denUtc IS NULL OR d.NgayNhanPhong < @denUtc)
              AND (@mau IS NULL OR d.Ma LIKE @mau OR k.HoTen LIKE @mau OR k.SoDienThoai LIKE @mau)";
        var thuTu = loc.SapXep switch { "ma" => "d.Ma", "tongTamTinh" => "d.TongTamTinh", _ => "d.NgayNhanPhong" };

        using var conn = _csdl.TaoKetNoi();
        return await PhanTrang.DocAsync<DatPhong>(conn, Cot, nguon, thuTu, loc,
            new DynamicParameters(new { chiCuaNguoiDung, loc.TrangThai, loc.KenhId, tuUtc, denUtc }));
    }

    public async Task<DatPhong?> LayTheoIdAsync(int id)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.QuerySingleOrDefaultAsync<DatPhong>(
            $"SELECT {Cot} {Bang} WHERE d.Id = @id AND d.DaXoa = 0", new { id });
    }

    public async Task<IReadOnlyList<DongPhong>> LayDongPhongAsync(int datPhongId)
    {
        using var conn = _csdl.TaoKetNoi();
        return (await conn.QueryAsync<DongPhong>(@"
            SELECT c.Id, c.DatPhongId, c.LoaiPhongId, l.Ten AS TenLoaiPhong, c.PhongId, p.SoPhong,
                   c.TuNgay, c.DenNgay, c.DangHoatDong
            FROM dbo.ChiTietDatPhong c
            JOIN dbo.LoaiPhong l ON l.Id = c.LoaiPhongId
            LEFT JOIN dbo.Phong p ON p.Id = c.PhongId
            WHERE c.DatPhongId = @datPhongId ORDER BY c.Id", new { datPhongId })).ToList();
    }

    public async Task<PhieuTinhTien?> LayPhieuAsync(int datPhongId)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.QuerySingleOrDefaultAsync<PhieuTinhTien>(
            "SELECT Id, TrangThai FROM dbo.PhieuTinhTien WHERE DatPhongId = @datPhongId", new { datPhongId });
    }

    public async Task<IReadOnlyList<KhoanPhieu>> LayKhoanAsync(int phieuId)
    {
        using var conn = _csdl.TaoKetNoi();
        return (await conn.QueryAsync<KhoanPhieu>(@"
            SELECT t.Id, t.PhieuId, t.ChiTietDatPhongId, c.LoaiPhongId, t.LoaiKhoan, t.MoTa,
                   CAST(t.NgaySuDung AS datetime2(0)) AS NgaySuDung, t.SoLuong, t.DonGia
            FROM dbo.ChiTietPhieu t
            LEFT JOIN dbo.ChiTietDatPhong c ON c.Id = t.ChiTietDatPhongId
            WHERE t.PhieuId = @phieuId ORDER BY t.NgaySuDung, t.Id", new { phieuId })).ToList();
    }

    public async Task<IReadOnlyList<ThanhToan>> LayThanhToanAsync(int phieuId)
    {
        using var conn = _csdl.TaoKetNoi();
        return (await conn.QueryAsync<ThanhToan>(@"
            SELECT PhieuId, PhuongThuc, LoaiThanhToan, SoTien, ThanhToanLucUtc
            FROM dbo.ThanhToan WHERE PhieuId = @phieuId ORDER BY Id", new { phieuId })).ToList();
    }

    public async Task<int> ThemAsync(DatPhong don, int namTaoMa)
    {
        using var conn = _csdl.TaoKetNoi();
        var thamSo = new DynamicParameters(don);
        thamSo.Add("maTam", "TMP" + Guid.NewGuid().ToString("N")[..16]);
        thamSo.Add("nam", namTaoMa);
        try
        {
            // Mã đơn ghép từ Id nên không bao giờ trùng giữa hai người đặt cùng lúc
            return await conn.ExecuteScalarAsync<int>(@"
                INSERT dbo.DatPhong (Ma, KhachHangId, KenhId, TrangThai, KieuDat, NgayNhanPhong, NgayTraPhong,
                                     SoNguoiLon, SoTreEm, TienCoc, TongTamTinh, GhiChu, KhoaChongTrung, NguoiTao)
                VALUES (@maTam, @KhachHangId, @KenhId, @TrangThai, @KieuDat, @NgayNhanPhong, @NgayTraPhong,
                        @SoNguoiLon, @SoTreEm, @TienCoc, @TongTamTinh, @GhiChu, @KhoaChongTrung, @NguoiTao);
                DECLARE @idMoi int = SCOPE_IDENTITY();
                UPDATE dbo.DatPhong
                SET Ma = 'DP' + CAST(@nam AS varchar(4)) + RIGHT('000000' + CAST(@idMoi AS varchar(10)), 6)
                WHERE Id = @idMoi;
                SELECT @idMoi;", thamSo);
        }
        catch (SqlException loi) when (loi.Number is 2601 or 2627)
        {
            throw new LoiNghiepVu(409, "GUI_TRUNG", "Yêu cầu này đang được xử lý, hãy tải lại danh sách đơn.");
        }
    }

    public async Task<int> ThemPhieuAsync(int datPhongId)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT dbo.PhieuTinhTien (DatPhongId) VALUES (@datPhongId);
            SELECT CAST(SCOPE_IDENTITY() AS int);", new { datPhongId });
    }

    public async Task<int> ThemDongPhongAsync(DongPhong dong)
    {
        using var conn = _csdl.TaoKetNoi();
        try
        {
            // Bảng có trigger nên dùng SCOPE_IDENTITY thay cho OUTPUT
            return await conn.ExecuteScalarAsync<int>(@"
                INSERT dbo.ChiTietDatPhong (DatPhongId, LoaiPhongId, PhongId, TuNgay, DenNgay)
                VALUES (@DatPhongId, @LoaiPhongId, @PhongId, @TuNgay, @DenNgay);
                SELECT CAST(SCOPE_IDENTITY() AS int);", dong);
        }
        catch (SqlException loi) when (loi.Number == 50001)
        {
            throw new LoiNghiepVu(409, "TRUNG_PHONG", "Phòng đã chọn có người đặt trong khoảng này.");
        }
    }

    public async Task ThemKhoanAsync(KhoanPhieu khoan)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.ExecuteAsync(@"
            INSERT dbo.ChiTietPhieu (PhieuId, ChiTietDatPhongId, LoaiKhoan, MoTa, NgaySuDung, SoLuong, DonGia, NguoiTao)
            VALUES (@PhieuId, @ChiTietDatPhongId, @LoaiKhoan, @MoTa, @NgaySuDung, @SoLuong, @DonGia, @NguoiTao)", khoan);
    }

    public async Task ThemThanhToanAsync(ThanhToan thanhToan)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.ExecuteAsync(@"
            INSERT dbo.ThanhToan (PhieuId, PhuongThuc, LoaiThanhToan, SoTien, NguoiThu)
            VALUES (@PhieuId, @PhuongThuc, @LoaiThanhToan, @SoTien, @NguoiThu)", thanhToan);
    }

    public async Task<bool> SuaAsync(DatPhong don)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.ExecuteAsync(@"
            UPDATE dbo.DatPhong
            SET NgayNhanPhong = @NgayNhanPhong, NgayTraPhong = @NgayTraPhong, SoNguoiLon = @SoNguoiLon,
                SoTreEm = @SoTreEm, GhiChu = @GhiChu, TongTamTinh = @TongTamTinh, CapNhatLucUtc = SYSUTCDATETIME()
            WHERE Id = @Id AND DaXoa = 0 AND PhienBanDong = @PhienBanDong
              AND TrangThai IN ('ChoXuLy','DaXacNhan')", don) > 0;
    }

    public async Task NgungDongPhongAsync(int datPhongId)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.ExecuteAsync(
            "UPDATE dbo.ChiTietDatPhong SET DangHoatDong = 0 WHERE DatPhongId = @datPhongId AND DangHoatDong = 1",
            new { datPhongId });
    }

    public async Task XoaKhoanTienPhongAsync(int phieuId)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.ExecuteAsync(
            "DELETE dbo.ChiTietPhieu WHERE PhieuId = @phieuId AND LoaiKhoan = 'TienPhong'", new { phieuId });
    }

    public async Task<bool> HuyAsync(int id, string lyDo, decimal phiHuy)
    {
        using var conn = _csdl.TaoKetNoi();
        return await conn.ExecuteAsync(@"
            UPDATE dbo.DatPhong
            SET TrangThai = 'DaHuy', LyDoHuy = @lyDo, PhiHuy = @phiHuy, CapNhatLucUtc = SYSUTCDATETIME()
            WHERE Id = @id AND DaXoa = 0 AND TrangThai IN ('ChoXuLy','DaXacNhan')", new { id, lyDo, phiHuy }) > 0;
    }

    public async Task DongPhieuAsync(int phieuId)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.ExecuteAsync(
            "UPDATE dbo.PhieuTinhTien SET TrangThai = 'DaDong', DongLucUtc = SYSUTCDATETIME() WHERE Id = @phieuId",
            new { phieuId });
    }
}
