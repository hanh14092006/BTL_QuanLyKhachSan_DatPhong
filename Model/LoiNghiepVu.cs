namespace Model;

// Lỗi "biết trước" của nghiệp vụ. BLL ném ra, API đổi thành ProblemDetails.
public class LoiNghiepVu : Exception
{
    public int MaHttp { get; }
    public string MaLoi { get; }

    public LoiNghiepVu(int maHttp, string maLoi, string thongBao) : base(thongBao)
    {
        MaHttp = maHttp;
        MaLoi = maLoi;
    }

    public static LoiNghiepVu KhongTimThay(string thongBao) => new(404, "KHONG_TIM_THAY", thongBao);
}
