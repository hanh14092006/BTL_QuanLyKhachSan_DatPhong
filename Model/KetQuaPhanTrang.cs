namespace Model;

// Khung kết quả chung cho mọi API danh sách
public record KetQuaPhanTrang<T>(IEnumerable<T> DuLieu, int Trang, int KichThuoc, int TongSo);
