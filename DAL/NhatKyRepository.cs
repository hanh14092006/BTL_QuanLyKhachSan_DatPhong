using BLL;
using Dapper;
using Model;

namespace DAL;

// Nhật ký chỉ có thêm và đọc: không có sửa, không có xoá
public class NhatKyRepository : INhatKyRepository
{
    private readonly KetNoiCsdl _csdl;
    public NhatKyRepository(KetNoiCsdl csdl) => _csdl = csdl;

    public async Task GhiAsync(NhatKy nhatKy)
    {
        using var conn = _csdl.TaoKetNoi();
        await conn.ExecuteAsync(@"
            INSERT dbo.NhatKyThaoTac
                (NguoiDungId, HanhDong, TenDoiTuong, DoiTuongId, GiaTriCu, GiaTriMoi, DiaChiIp, MaTheoVet)
            VALUES
                (@NguoiDungId, @HanhDong, @TenDoiTuong, @DoiTuongId, @GiaTriCu, @GiaTriMoi, @DiaChiIp, @MaTheoVet)",
            nhatKy);
    }

    public async Task<KetQuaPhanTrang<NhatKy>> DanhSachAsync(LocNhatKy loc, DateTime? tuUtc, DateTime? denUtc)
    {
        const string cot = @"n.Id, n.NguoiDungId, u.HoTen AS TenNguoiDung, n.HanhDong, n.TenDoiTuong, n.DoiTuongId,
            n.GiaTriCu, n.GiaTriMoi, n.DiaChiIp, n.MaTheoVet, n.XayRaLucUtc";
        const string nguon = @"FROM dbo.NhatKyThaoTac n LEFT JOIN dbo.NguoiDung u ON u.Id = n.NguoiDungId
            WHERE (@mau IS NULL OR n.GiaTriCu LIKE @mau OR n.GiaTriMoi LIKE @mau)
              AND (@TenDoiTuong IS NULL OR n.TenDoiTuong = @TenDoiTuong)
              AND (@DoiTuongId IS NULL OR n.DoiTuongId = @DoiTuongId)
              AND (@NguoiDungId IS NULL OR n.NguoiDungId = @NguoiDungId)
              AND (@tuUtc IS NULL OR n.XayRaLucUtc >= @tuUtc)
              AND (@denUtc IS NULL OR n.XayRaLucUtc < @denUtc)";

        using var conn = _csdl.TaoKetNoi();
        return await PhanTrang.DocAsync<NhatKy>(conn, cot, nguon, "n.XayRaLucUtc", loc,
            new DynamicParameters(new { loc.TenDoiTuong, loc.DoiTuongId, loc.NguoiDungId, tuUtc, denUtc }));
    }
}
