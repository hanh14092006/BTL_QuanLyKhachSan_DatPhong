using System.Text.Encodings.Web;
using System.Text.Json;
using System.Transactions;
using Model;

namespace BLL;

public static class GiaoDich
{
    // Mọi câu SQL chạy trong phạm vi này cùng thành công hoặc cùng huỷ.
    // Phải gọi Complete() ở cuối; thoát giữa chừng (có lỗi) thì tự huỷ hết.
    public static TransactionScope Moi() => new(
        TransactionScopeOption.Required,
        new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted },
        TransactionScopeAsyncFlowOption.Enabled);
}

public class NhatKyService : INhatKy
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping   // giữ tiếng Việt đọc được
    };
    private static readonly TimeSpan GioVietNam = TimeSpan.FromHours(7);

    private readonly INhatKyRepository _repo;
    private readonly INguoiGoi _nguoiGoi;

    public NhatKyService(INhatKyRepository repo, INguoiGoi nguoiGoi)
    {
        _repo = repo;
        _nguoiGoi = nguoiGoi;
    }

    public Task GhiAsync(string hanhDong, string doiTuong, int id, object? cu, object? moi) =>
        _repo.GhiAsync(new NhatKy
        {
            NguoiDungId = _nguoiGoi.Id,
            HanhDong = hanhDong,
            TenDoiTuong = doiTuong,
            DoiTuongId = id.ToString(),
            GiaTriCu = cu is null ? null : JsonSerializer.Serialize(cu, Json),
            GiaTriMoi = moi is null ? null : JsonSerializer.Serialize(moi, Json),
            DiaChiIp = _nguoiGoi.DiaChiIp,
            MaTheoVet = _nguoiGoi.MaTheoVet
        });

    public async Task<KetQuaPhanTrang<NhatKy>> DanhSachAsync(LocNhatKy loc)
    {
        KiemTra.SapXep(loc.SapXep, "thoiDiem");
        var tuUtc = loc.TuNgay?.ToDateTime(TimeOnly.MinValue) - GioVietNam;
        var denUtc = loc.DenNgay?.AddDays(1).ToDateTime(TimeOnly.MinValue) - GioVietNam;

        var kq = await _repo.DanhSachAsync(loc, tuUtc, denUtc);
        var duLieu = kq.DuLieu.ToList();
        // Đánh dấu là giờ UTC để JSON có chữ Z ở cuối
        duLieu.ForEach(n => n.XayRaLucUtc = DateTime.SpecifyKind(n.XayRaLucUtc, DateTimeKind.Utc));
        return new(duLieu, kq.Trang, kq.KichThuoc, kq.TongSo);
    }
}
