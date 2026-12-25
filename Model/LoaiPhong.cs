namespace Model;

public class LoaiPhong
{
    public int Id { get; set; }
    public string Ten { get; set; } = "";
    public string? MoTa { get; set; }
    public byte SoNguoiLonToiDa { get; set; }
    public byte SoTreEmToiDa { get; set; }
    public decimal GiaCoBan { get; set; }
    public string? TienNghi { get; set; }
}
