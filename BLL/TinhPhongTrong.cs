namespace BLL;

public static class TinhPhongTrong
{
    // Số phòng bị giữ cùng một lúc, nhiều nhất, trong khoảng [tu, den).
    // Đơn trả 12:00 và đơn nhận 14:00 cùng ngày không tính là trùng.
    public static int SoBanCungLuc(IEnumerable<DongDangGiu> cacDong, DateTime tu, DateTime den)
    {
        var moc = new List<(DateTime Luc, int Buoc)>();
        foreach (var d in cacDong.Where(d => GiaoNhau(d, tu, den)))
        {
            moc.Add((d.TuNgay > tu ? d.TuNgay : tu, 1));
            moc.Add((d.DenNgay < den ? d.DenNgay : den, -1));
        }

        int dangGiu = 0, nhieuNhat = 0;
        foreach (var m in moc.OrderBy(m => m.Luc).ThenBy(m => m.Buoc))   // cùng giờ: trả trước, nhận sau
        {
            dangGiu += m.Buoc;
            nhieuNhat = Math.Max(nhieuNhat, dangGiu);
        }
        return nhieuNhat;
    }

    public static bool GiaoNhau(DongDangGiu d, DateTime tu, DateTime den) => d.TuNgay < den && tu < d.DenNgay;
}
