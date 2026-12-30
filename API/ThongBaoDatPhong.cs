using BLL;

namespace API;

public class ThongBaoDatPhong : IThongBaoDatPhong
{
    private readonly IGuiEmail _email;
    private readonly ILogger<ThongBaoDatPhong> _log;

    public ThongBaoDatPhong(IGuiEmail email, ILogger<ThongBaoDatPhong> log)
    {
        _email = email;
        _log = log;
    }

    public async Task GuiAsync(DatPhongChiTiet don, SuKienDatPhong suKien)
    {
        if (string.IsNullOrWhiteSpace(don.KhachHang.Email)) return;

        var (tieuDe, moDau) = suKien switch
        {
            SuKienDatPhong.CapNhat => ("Cập nhật đặt phòng", "đã được cập nhật"),
            SuKienDatPhong.Huy => ("Huỷ đặt phòng", "đã được huỷ"),
            _ => ("Xác nhận đặt phòng", "đã được xác nhận")
        };
        var chiTiet = suKien == SuKienDatPhong.Huy
            ? $"Lý do: {don.LyDoHuy}\nPhí huỷ: {don.PhiHuy ?? 0:N0} đ\n"
            : $"Số phòng: {don.CacPhong.Count}\n" +
              $"Tạm tính (chưa VAT): {don.TongTamTinh:N0} đ\n" +
              $"Đã cọc: {don.TienCoc:N0} đ\n";
        try
        {
            await _email.GuiAsync(don.KhachHang.Email, $"{tieuDe} {don.Ma}",
                $"Kính chào {don.KhachHang.HoTen},\n\n" +
                $"Đơn đặt phòng {don.Ma} {moDau}.\n" +
                $"Nhận phòng: {don.NgayNhanPhong:HH:mm dd/MM/yyyy}\n" +
                $"Trả phòng: {don.NgayTraPhong:HH:mm dd/MM/yyyy}\n" +
                chiTiet);
        }
        catch (Exception loi)
        {
            _log.LogWarning(loi, "Không gửi được email {SuKien} cho đơn {Ma}", suKien, don.Ma);
        }
    }
}
