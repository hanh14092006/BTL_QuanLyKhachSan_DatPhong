using BLL;
using Dapper;
using Microsoft.Data.SqlClient;
using Model;

namespace DAL;

// Phần dùng chung cho các repository danh mục
internal static class PhanTrang
{
    // cot, nguon, thuTu là chuỗi viết sẵn trong code; dữ liệu người dùng chỉ đi qua tham số @
    public static async Task<KetQuaPhanTrang<T>> DocAsync<T>(
        SqlConnection conn, string cot, string nguon, string thuTu, LocDanhSach loc, DynamicParameters thamSo)
    {
        thamSo.Add("mau", MauTim(loc.TuKhoa));
        thamSo.Add("boQua", (loc.Trang - 1) * loc.KichThuoc);
        thamSo.Add("lay", loc.KichThuoc);
        var chieu = loc.Giam ? "DESC" : "ASC";

        var tongSo = await conn.ExecuteScalarAsync<int>($"SELECT COUNT(*) {nguon}", thamSo);
        var duLieu = await conn.QueryAsync<T>(
            $"SELECT {cot} {nguon} ORDER BY {thuTu} {chieu}, 1 OFFSET @boQua ROWS FETCH NEXT @lay ROWS ONLY", thamSo);
        return new(duLieu, loc.Trang, loc.KichThuoc, tongSo);
    }

    // %, _ và [ là ký tự đặc biệt của LIKE: bọc lại để tìm đúng chữ người dùng gõ
    private static string? MauTim(string? tuKhoa) =>
        string.IsNullOrWhiteSpace(tuKhoa)
            ? null
            : "%" + tuKhoa.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";

    // Lỗi trùng unique index đổi thành 409
    public static async Task<T> ChanTrungAsync<T>(Func<Task<T>> hanhDong, string maLoi, string thongBao)
    {
        try
        {
            return await hanhDong();
        }
        catch (SqlException loi) when (loi.Number is 2601 or 2627)
        {
            throw new LoiNghiepVu(409, maLoi, thongBao);
        }
    }
}
