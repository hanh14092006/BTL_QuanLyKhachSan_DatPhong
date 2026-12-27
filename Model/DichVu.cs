namespace Model;

public class DichVu
{
    public int Id { get; set; }
    public string Ma { get; set; } = "";
    public string Ten { get; set; } = "";
    public string NhomDichVu { get; set; } = "";   // Minibar, DichVu, PhuThu
    public decimal DonGia { get; set; }
    public decimal ThueSuat { get; set; }
    public bool DangHoatDong { get; set; } = true;
}
