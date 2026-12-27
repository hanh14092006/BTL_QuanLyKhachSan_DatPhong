using System.ComponentModel.DataAnnotations;
using Model;

namespace BLL;

// Tham số chung của mọi API danh sách
public class LocDanhSach
{
    [Range(1, 100000)]
    public int Trang { get; set; } = 1;

    [Range(1, 100)]
    public int KichThuoc { get; set; } = 20;

    [StringLength(100)]
    public string? TuKhoa { get; set; }

    public string? SapXep { get; set; }
    public bool Giam { get; set; }
}

public static class KiemTra
{
    // Tên cột không truyền được bằng tham số SQL, nên chỉ nhận các giá trị trong danh sách
    public static void SapXep(string? sapXep, params string[] choPhep)
    {
        if (!string.IsNullOrEmpty(sapXep) && !choPhep.Contains(sapXep))
            throw new LoiNghiepVu(400, "SAP_XEP_KHONG_HOP_LE", $"sapXep chỉ nhận: {string.Join(", ", choPhep)}.");
    }

    public static void TienNguyen(decimal soTien, string truong)
    {
        if (soTien % 1 != 0)
            throw new LoiNghiepVu(400, "TIEN_KHONG_HOP_LE", $"{truong} phải là số nguyên đồng.");
    }
}
