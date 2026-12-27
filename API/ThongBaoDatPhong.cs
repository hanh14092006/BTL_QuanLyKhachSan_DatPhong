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

    public async Task GuiXacNhanAsync(DatPhongChiTiet don)
    {
        if (string.IsNullOrWhiteSpace(don.KhachHang.Email)) return;
        try
        {
            await _email.GuiAsync(don.KhachHang.Email, $"Xác nhận đặt phòng {don.Ma}",
                $"Kính chào {don.KhachHang.HoTen},\n\n" +
                $"Đơn đặt phòng {don.Ma} đã được xác nhận.\n" +
                $"Nhận phòng: {don.NgayNhanPhong:HH:mm dd/MM/yyyy}\n" +
                $"Trả phòng: {don.NgayTraPhong:HH:mm dd/MM/yyyy}\n" +
                $"Số phòng: {don.CacPhong.Count}\n" +
                $"Tạm tính (chưa VAT): {don.TongTamTinh:N0} đ\n" +
                $"Đã cọc: {don.TienCoc:N0} đ\n");
        }
        catch (Exception loi)
        {
            _log.LogWarning(loi, "Không gửi được email xác nhận đơn {Ma}", don.Ma);
        }
    }
}
