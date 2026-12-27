using Model;

namespace BLL;

// Công thức tính giá, không đụng tới CSDL nên test được và dùng lại được khi đặt phòng
public static class TinhGia
{
    // Chọn bảng giá cho một ngày (BR-03): giá mùa → giá theo thứ → giá áp dụng mọi ngày.
    // Cùng nhóm thì độ ưu tiên cao hơn thắng, rồi đến dòng cụ thể hơn, rồi dòng mới hơn.
    public static BangGia? Chon(IEnumerable<BangGia> bangGia, string kieuGia, DateOnly ngay)
    {
        var thu = (byte)(((int)ngay.DayOfWeek + 6) % 7 + 1);   // .NET: Chủ nhật = 0; CSDL: Thứ Hai = 1
        var luc = ngay.ToDateTime(TimeOnly.MinValue);

        return bangGia
            .Where(g => g.DangHoatDong && g.KieuGia == kieuGia
                        && (g.ThuTrongTuan == null || g.ThuTrongTuan == thu)
                        && (g.NgayBatDau == null || g.NgayBatDau <= luc)
                        && (g.NgayKetThuc == null || g.NgayKetThuc >= luc))
            .OrderByDescending(g => g.NgayBatDau != null ? 2 : g.ThuTrongTuan != null ? 1 : 0)
            .ThenByDescending(g => g.DoUuTien)
            .ThenByDescending(g => g.ThuTrongTuan != null)
            .ThenByDescending(g => g.Id)
            .FirstOrDefault();
    }

    public static GiaMotDem MotDem(IEnumerable<BangGia> bangGia, decimal giaCoBan, DateOnly ngay)
    {
        var chon = Chon(bangGia, "TheoDem", ngay);
        return chon is null ? new(ngay, giaCoBan, "GiaCoBan") : new(ngay, chon.Gia, chon.Ten);
    }

    // Giờ lẻ làm tròn lên
    public static int SoGio(TimeSpan thoiGian) => (int)Math.Ceiling(thoiGian.TotalHours);

    // Tiền giờ = min(giờ đầu + giờ thêm × (số giờ − 1), giá một đêm)
    public static decimal TheoGio(BangGia giaGio, int soGio, decimal giaDem) =>
        Math.Min(giaGio.Gia + (giaGio.GiaGioThem ?? 0) * (soGio - 1), giaDem);
}
