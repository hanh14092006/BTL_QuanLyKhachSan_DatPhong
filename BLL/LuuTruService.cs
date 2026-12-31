using Model;

namespace BLL;

// Nhận phòng, ở, chuyển phòng, trả phòng
public class LuuTruService
{
    private const byte KenhVangLai = 3;
    private static readonly TimeSpan GioVietNam = TimeSpan.FromHours(7);

    private readonly ILuuTruRepository _luuTru;
    private readonly IDatPhongRepository _repo;
    private readonly DatPhongService _datPhong;
    private readonly IPhongRepository _phong;
    private readonly IDichVuRepository _dichVu;
    private readonly IBangGiaRepository _bangGia;
    private readonly INhatKy _nhatKy;
    private readonly INguoiGoi _nguoiGoi;
    private readonly IThongBaoDatPhong _thongBao;
    private readonly TimeProvider _dongHo;

    public LuuTruService(ILuuTruRepository luuTru, IDatPhongRepository repo, DatPhongService datPhong,
        IPhongRepository phong, IDichVuRepository dichVu, IBangGiaRepository bangGia, INhatKy nhatKy,
        INguoiGoi nguoiGoi, IThongBaoDatPhong thongBao, TimeProvider dongHo)
    {
        _luuTru = luuTru;
        _repo = repo;
        _datPhong = datPhong;
        _phong = phong;
        _dichVu = dichVu;
        _bangGia = bangGia;
        _nhatKy = nhatKy;
        _nguoiGoi = nguoiGoi;
        _thongBao = thongBao;
        _dongHo = dongHo;
    }

    // ---------- Nhận phòng ----------

    public async Task<DatPhongChiTiet> NhanPhongAsync(int id, NhanPhongRequest y)
    {
        using (var gd = GiaoDich.Moi())
        {
            await NhanTrongGiaoDichAsync(id, y);
            gd.Complete();
        }
        return await _datPhong.LayTheoIdAsync(id, null);
    }

    public async Task<DatPhongChiTiet> NhanVangLaiAsync(NhanPhongVangLaiRequest y, string? khoaGuiTrung)
    {
        if (y.CacPhong.Any(p => p.PhongId is null))
            throw new LoiNghiepVu(400, "THIEU_PHONG", "Khách vãng lai nhận phòng ngay nên phải chọn số phòng.");
        if (VietNam(y.NgayNhanPhong!.Value.UtcDateTime).Date != VietNam(Luc()).Date)
            throw new LoiNghiepVu(422, "KHONG_PHAI_HOM_NAY", "Nhận phòng ngay thì ngày nhận phải là hôm nay.");
        y.KenhId ??= KenhVangLai;

        DatPhongChiTiet don;
        using (var gd = GiaoDich.Moi())
        {
            don = await _datPhong.TaoAsync(y, khoaGuiTrung, null, nhanNgay: true);
            if (don.TrangThai == "DaNhanPhong") return don;   // bấm gửi lại: đơn đã làm xong

            await NhanTrongGiaoDichAsync(don.Id, new NhanPhongRequest
            {
                LoaiGiayTo = y.LoaiGiayTo,
                SoGiayTo = y.SoGiayTo,
                CacPhong = don.CacPhong.Select(p => new GanPhongRequest { ChiTietId = p.Id, PhongId = p.PhongId!.Value }).ToList()
            });
            don = await _datPhong.LayTheoIdAsync(don.Id, null);
            gd.Complete();
        }
        await _thongBao.GuiAsync(don, SuKienDatPhong.XacNhan);
        return don;
    }

    private async Task NhanTrongGiaoDichAsync(int id, NhanPhongRequest y)
    {
        var don = await LayDonAsync(id);
        if (don.TrangThai != "DaXacNhan")
            throw new LoiNghiepVu(422, "KHONG_NHAN_DUOC", "Chỉ nhận phòng cho đơn đã xác nhận.");
        var bayGio = Luc();
        if (VietNam(bayGio).Date < VietNam(don.NgayNhanPhong).Date)
            throw new LoiNghiepVu(422, "CHUA_DEN_NGAY", "Chưa đến ngày nhận phòng. Hãy sửa đơn nếu khách đến sớm.");
        if (bayGio >= don.NgayTraPhong)
            throw new LoiNghiepVu(422, "DA_QUA_HAN", "Đơn đã quá ngày trả phòng.");

        var dong = (await _repo.LayDongPhongAsync(id)).Where(d => d.DangHoatDong).OrderBy(d => d.LoaiPhongId).ToList();
        if (y.CacPhong.Count != dong.Count
            || y.CacPhong.Select(c => c.ChiTietId).Distinct().Count() != dong.Count
            || y.CacPhong.Any(c => dong.All(d => d.Id != c.ChiTietId))
            || y.CacPhong.Select(c => c.PhongId).Distinct().Count() != dong.Count)
            throw new LoiNghiepVu(400, "GAN_PHONG_SAI", "Mỗi dòng của đơn cần đúng một phòng, không trùng nhau.");

        await KhoaAsync(dong.Select(d => d.LoaiPhongId));
        var cu = await _datPhong.LayTheoIdAsync(id, null);
        if (!await _luuTru.DoiTrangThaiDonAsync(id, "DaXacNhan", "DaNhanPhong"))
            throw DaDoi();

        foreach (var d in dong)
        {
            var phongId = y.CacPhong.First(c => c.ChiTietId == d.Id).PhongId;
            var phong = await _phong.LayTheoIdAsync(phongId);
            if (phong is null || phong.LoaiPhongId != d.LoaiPhongId)
                throw new LoiNghiepVu(422, "PHONG_KHONG_HOP_LE", $"Phòng mã {phongId} không thuộc loại {d.TenLoaiPhong}.");

            // Giữ phòng từ lúc khách vào thật: khách trước có thể vừa rời phòng sau 14:00
            var tu = bayGio > d.TuNgay ? bayGio : d.TuNgay;
            if (d.PhongId != phongId
                && (await _repo.LayDongDangGiuAsync(d.LoaiPhongId, tu, d.DenNgay)).Any(g => g.PhongId == phongId))
                throw new LoiNghiepVu(409, "TRUNG_PHONG", $"Phòng {phong.SoPhong} đã được đơn khác giữ.");

            if (!await _luuTru.DoiTrangThaiPhongAsync(phongId, "Trong", "DangO"))
                throw new LoiNghiepVu(409, "PHONG_CHUA_SAN_SANG", $"Phòng {phong.SoPhong} không ở trạng thái Trống.");
            await _luuTru.GanPhongAsync(d.Id, phongId, tu);
        }

        await _luuTru.CapNhatGiayToAsync(don.KhachHangId, y.LoaiGiayTo.Trim(), y.SoGiayTo.Trim());
        await _nhatKy.GhiAsync("NhanPhong", "DatPhong", id, cu, await _datPhong.LayTheoIdAsync(id, null));
    }

    // ---------- Chuyển phòng ----------

    public async Task<DatPhongChiTiet> ChuyenPhongAsync(int id, ChuyenPhongRequest y)
    {
        using (var gd = GiaoDich.Moi())
        {
            var don = await LayDonDangOAsync(id);
            var bayGio = Luc();
            var dong = (await _repo.LayDongPhongAsync(id))
                .FirstOrDefault(d => d.Id == y.ChiTietId && d.DangHoatDong && d.DenNgay >= don.NgayTraPhong)
                ?? throw new LoiNghiepVu(422, "DONG_KHONG_HOP_LE", "Dòng phòng này không còn đang ở.");
            if (bayGio >= dong.DenNgay)
                throw new LoiNghiepVu(422, "DA_QUA_HAN", "Đã quá giờ trả phòng, hãy làm thủ tục trả phòng.");

            var phongMoi = await _phong.LayTheoIdAsync(y.PhongMoiId)
                           ?? throw new LoiNghiepVu(422, "PHONG_KHONG_HOP_LE", "Không có phòng này.");
            if (phongMoi.Id == dong.PhongId)
                throw new LoiNghiepVu(422, "PHONG_KHONG_HOP_LE", "Khách đang ở chính phòng này.");

            await KhoaAsync(new[] { dong.LoaiPhongId, phongMoi.LoaiPhongId });
            var cu = await _datPhong.LayTheoIdAsync(id, null);
            var batDau = bayGio > dong.TuNgay ? bayGio : dong.TuNgay;

            // Đóng dòng cũ trước để nó không tự tính vào số phòng đang bị giữ
            await _luuTru.DongDongPhongAsync(dong.Id, bayGio > dong.TuNgay ? bayGio : null);

            var dangGiu = await _repo.LayDongDangGiuAsync(phongMoi.LoaiPhongId, batDau, dong.DenNgay);
            if (dangGiu.Any(g => g.PhongId == phongMoi.Id))
                throw new LoiNghiepVu(409, "TRUNG_PHONG", "Phòng mới đã được đơn khác giữ.");
            if (phongMoi.LoaiPhongId != dong.LoaiPhongId
                && TinhPhongTrong.SoBanCungLuc(dangGiu, batDau, dong.DenNgay) >=
                   (await _repo.LayPhongBanDuocAsync(phongMoi.LoaiPhongId)).Count)
                throw new LoiNghiepVu(409, "HET_PHONG", "Loại phòng mới đã đặt kín trong thời gian còn lại.");

            if (!await _luuTru.DoiTrangThaiPhongAsync(phongMoi.Id, "Trong", "DangO"))
                throw new LoiNghiepVu(409, "PHONG_CHUA_SAN_SANG", $"Phòng {phongMoi.SoPhong} không ở trạng thái Trống.");
            if (dong.PhongId is int phongCu)
                await _luuTru.DoiTrangThaiPhongAsync(phongCu, "DangO", "DangDon");

            var dongMoiId = await _repo.ThemDongPhongAsync(new DongPhong
            {
                DatPhongId = id, LoaiPhongId = phongMoi.LoaiPhongId, PhongId = phongMoi.Id,
                TuNgay = batDau, DenNgay = dong.DenNgay
            });
            await ChuyenTienPhongAsync(don, dong, dongMoiId, phongMoi.LoaiPhongId, VietNam(bayGio).Date);

            await _nhatKy.GhiAsync("ChuyenPhong", "DatPhong", id, cu,
                new { y.LyDo, don = await _datPhong.LayTheoIdAsync(id, null) });
            gd.Complete();
        }
        return await _datPhong.LayTheoIdAsync(id, null);
    }

    // BR-06: đêm đã ở giữ ở phòng cũ; từ đêm nay trở đi tính cho phòng mới
    private async Task ChuyenTienPhongAsync(DatPhong don, DongPhong dongCu, int dongMoiId, int loaiMoiId, DateTime homNay)
    {
        var phieu = await _repo.LayPhieuAsync(don.Id) ?? throw ThieuPhieu();
        var khoan = await _repo.LayKhoanAsync(phieu.Id);
        var doiLoai = loaiMoiId != dongCu.LoaiPhongId && don.KieuDat == "TheoDem";

        var loai = doiLoai ? (await _repo.LayCacLoaiAsync()).First(l => l.Id == loaiMoiId) : null;
        var bangGia = doiLoai ? (await _bangGia.LayApDungAsync(loaiMoiId)).ToList() : new List<BangGia>();

        var tong = khoan.Where(k => k.LoaiKhoan == "TienPhong").Sum(k => k.SoLuong * k.DonGia);
        foreach (var k in khoan.Where(k => k.LoaiKhoan == "TienPhong" && k.ChiTietDatPhongId == dongCu.Id
                                           && k.NgaySuDung.Date >= homNay))
        {
            var (gia, moTa) = (k.DonGia, k.MoTa);
            if (doiLoai)
            {
                var moi = TinhGia.MotDem(bangGia, loai!.GiaCoBan, DateOnly.FromDateTime(k.NgaySuDung));
                (gia, moTa) = (moi.Gia, "Tiền phòng - " + moi.NguonGia);
                tong += (gia - k.DonGia) * k.SoLuong;
            }
            await _luuTru.ChuyenTienPhongAsync(k.Id, dongMoiId, gia, moTa);
        }
        if (doiLoai) await _luuTru.CapNhatTongTienPhongAsync(don.Id, tong);
    }

    // ---------- Minibar, dịch vụ ----------

    public async Task<KetQuaThemKhoan> ThemKhoanAsync(int phieuId, ThemKhoanRequest y)
    {
        using var gd = GiaoDich.Moi();
        var don = await LayDonTheoPhieuAsync(phieuId);
        var dichVu = await _dichVu.LayTheoIdAsync(y.DichVuId);
        if (dichVu is null || !dichVu.DangHoatDong)
            throw new LoiNghiepVu(422, "DICH_VU_KHONG_HOP_LE", "Dịch vụ không tồn tại hoặc đã ngừng bán.");

        var homNay = VietNam(Luc()).Date;
        var ngay = y.NgaySuDung?.ToDateTime(TimeOnly.MinValue) ?? homNay;
        if (ngay > homNay || ngay < VietNam(don.NgayNhanPhong).Date)
            throw new LoiNghiepVu(400, "NGAY_SU_DUNG_SAI", "Ngày sử dụng phải trong thời gian khách ở, đến hôm nay.");

        var khoanId = await _luuTru.ThemKhoanDichVuAsync(new KhoanPhieu
        {
            PhieuId = phieuId, DichVuId = dichVu.Id, LoaiKhoan = dichVu.NhomDichVu, MoTa = dichVu.Ten,
            NgaySuDung = ngay, SoLuong = y.SoLuong, DonGia = dichVu.DonGia, ThueSuat = dichVu.ThueSuat,
            NguoiTao = _nguoiGoi.Id
        }) ?? throw PhieuDaDong();

        var tong = (await _repo.LayKhoanAsync(phieuId)).Sum(ThanhTien);
        var thanhTien = Math.Round(y.SoLuong * dichVu.DonGia, 2);
        await _nhatKy.GhiAsync("GhiKhoan", "DatPhong", don.Id, null,
            new { khoanId, dichVu.Ten, y.SoLuong, dichVu.DonGia });
        gd.Complete();
        return new(khoanId, thanhTien, tong);
    }

    public async Task XoaKhoanAsync(int phieuId, int khoanId, XoaKhoanRequest y)
    {
        using var gd = GiaoDich.Moi();
        var don = await LayDonTheoPhieuAsync(phieuId);
        var khoan = (await _repo.LayKhoanAsync(phieuId)).FirstOrDefault(k => k.Id == khoanId)
                    ?? throw LoiNghiepVu.KhongTimThay($"Phiếu không có khoản mã {khoanId}.");
        if (khoan.LoaiKhoan == "TienPhong")
            throw new LoiNghiepVu(422, "KHONG_XOA_TIEN_PHONG", "Không xoá được tiền phòng.");
        if (!await _luuTru.XoaKhoanAsync(phieuId, khoanId)) throw PhieuDaDong();

        await _nhatKy.GhiAsync("XoaKhoan", "DatPhong", don.Id,
            new { khoan.Id, khoan.MoTa, khoan.SoLuong, khoan.DonGia }, new { y.LyDo });
        gd.Complete();
    }

    // ---------- Trả phòng ----------

    public async Task<KetQuaTraPhong> TraPhongAsync(int id, TraPhongRequest y)
    {
        if (y.PhuThu is not null) KiemTra.TienNguyen(y.PhuThu.SoTien, "phuThu.soTien");

        using var gd = GiaoDich.Moi();
        var don = await LayDonDangOAsync(id);
        var bayGio = Luc();
        var luc = y.ThoiDiemTra is null ? bayGio : TronGiay(y.ThoiDiemTra.Value.UtcDateTime);
        if (luc > bayGio.AddMinutes(5) || VietNam(luc).Date < VietNam(don.NgayNhanPhong).Date)
            throw new LoiNghiepVu(400, "THOI_DIEM_SAI", "Thời điểm trả phải trong thời gian khách ở, không ở tương lai.");

        var cu = await _datPhong.LayTheoIdAsync(id, null);
        if (!await _luuTru.DoiTrangThaiDonAsync(id, "DaNhanPhong", "DaTraPhong")) throw DaDoi();
        var phieu = await _repo.LayPhieuAsync(id) ?? throw ThieuPhieu();
        if (phieu.TrangThai != "DangMo") throw PhieuDaDong();
        await _repo.DongPhieuAsync(phieu.Id);   // khoá phiếu trước khi cộng tiền

        // Chỉ các dòng còn ở đến hết đơn; dòng đã đóng do chuyển phòng thì bỏ qua
        var dangO = (await _repo.LayDongPhongAsync(id))
            .Where(d => d.DangHoatDong && d.DenNgay >= don.NgayTraPhong).ToList();
        var khoan = await _repo.LayKhoanAsync(phieu.Id);
        var cauHinh = await _repo.LayCauHinhAsync();
        var moiGio = SoCauHinh(cauHinh, "PhuThu.TraMuonMoiGio", 100000);

        var traMuon = 0m;
        foreach (var d in dangO)
        {
            if (luc > d.DenNgay)
            {
                var gio = TinhGia.SoGio(luc - d.DenNgay);
                var tienPhong = khoan.Where(k => k.LoaiKhoan == "TienPhong").OrderBy(k => k.NgaySuDung).ToList();
                var demCuoi = (tienPhong.LastOrDefault(k => k.ChiTietDatPhongId == d.Id) ?? tienPhong.LastOrDefault())?.DonGia ?? 0;
                var phi = gio * moiGio;
                if (demCuoi > 0) phi = Math.Min(phi, (gio + 23) / 24 * demCuoi);   // mỗi ngày muộn tối đa một đêm
                if (phi > 0)
                {
                    await ThemPhuThuAsync(phieu.Id, d.Id, $"Trả muộn {gio} giờ, phòng {d.SoPhong}", phi, bayGio);
                    traMuon += phi;
                }
            }
            else if (luc < d.DenNgay)
                await _luuTru.DongDongPhongAsync(d.Id, luc > d.TuNgay ? luc : null);   // trả sớm: nhả phòng

            if (d.PhongId is int phongId)
                await _luuTru.DoiTrangThaiPhongAsync(phongId, "DangO", "DangDon");
        }

        if (y.PhuThu is not null)
            await ThemPhuThuAsync(phieu.Id, null, y.PhuThu.MoTa.Trim(), y.PhuThu.SoTien, bayGio);

        var truocThue = (await _repo.LayKhoanAsync(phieu.Id)).Sum(ThanhTien);
        var thueSuat = SoCauHinh(cauHinh, "Vat.ThueSuat", 10);
        var vat = Math.Round(truocThue * thueSuat / 100, 0, MidpointRounding.AwayFromZero);
        var daThu = (await _repo.LayThanhToanAsync(phieu.Id))
            .Sum(t => t.LoaiThanhToan == "HoanTien" ? -t.SoTien : t.SoTien);
        var ketQua = new KetQuaTraPhong(id, don.Ma, "DaTraPhong", traMuon, truocThue, thueSuat, vat,
            truocThue + vat, daThu, truocThue + vat - daThu);

        await _nhatKy.GhiAsync("TraPhong", "DatPhong", id, cu, ketQua);
        gd.Complete();
        return ketQua;
    }

    // ---------- Dùng chung ----------

    private Task ThemPhuThuAsync(int phieuId, int? chiTietId, string moTa, decimal soTien, DateTime bayGio) =>
        _repo.ThemKhoanAsync(new KhoanPhieu
        {
            PhieuId = phieuId, ChiTietDatPhongId = chiTietId, LoaiKhoan = "PhuThu", MoTa = moTa,
            NgaySuDung = VietNam(bayGio).Date, SoLuong = 1, DonGia = soTien, NguoiTao = _nguoiGoi.Id
        });

    private async Task<DatPhong> LayDonAsync(int id) =>
        await _repo.LayTheoIdAsync(id) ?? throw LoiNghiepVu.KhongTimThay($"Không có đơn đặt phòng mã {id}.");

    private async Task<DatPhong> LayDonDangOAsync(int id)
    {
        var don = await LayDonAsync(id);
        return don.TrangThai == "DaNhanPhong"
            ? don
            : throw new LoiNghiepVu(422, "CHUA_NHAN_PHONG", "Đơn này không trong trạng thái đang ở.");
    }

    private async Task<DatPhong> LayDonTheoPhieuAsync(int phieuId)
    {
        var phieu = await _luuTru.LayPhieuTheoIdAsync(phieuId)
                    ?? throw LoiNghiepVu.KhongTimThay($"Không có phiếu mã {phieuId}.");
        if (phieu.TrangThai != "DangMo") throw PhieuDaDong();
        return await LayDonDangOAsync(phieu.DatPhongId);
    }

    private async Task KhoaAsync(IEnumerable<int> loaiPhongId)
    {
        foreach (var loai in loaiPhongId.Distinct().OrderBy(x => x))
            if (!await _repo.KhoaLoaiPhongAsync(loai))
                throw new LoiNghiepVu(409, "HE_THONG_BAN", "Đang có nhiều người thao tác, hãy thử lại.");
    }

    private static LoiNghiepVu DaDoi() => new(409, "DA_BI_SUA", "Đơn vừa được người khác thay đổi, hãy tải lại.");
    private static LoiNghiepVu PhieuDaDong() => new(422, "PHIEU_DA_DONG", "Phiếu tính tiền đã đóng.");
    private static LoiNghiepVu ThieuPhieu() => new(422, "THIEU_PHIEU", "Đơn này chưa có phiếu tính tiền.");

    private static decimal ThanhTien(KhoanPhieu k) => Math.Round(k.SoLuong * k.DonGia, 2);

    private static decimal SoCauHinh(IReadOnlyDictionary<string, string> c, string khoa, decimal macDinh) =>
        c.TryGetValue(khoa, out var v) && decimal.TryParse(v, System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture, out var so) ? so : macDinh;

    // CSDL lưu đến giây
    private static DateTime TronGiay(DateTime t) => new(t.Ticks - t.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
    private DateTime Luc() => TronGiay(_dongHo.GetUtcNow().UtcDateTime);
    private static DateTime VietNam(DateTime utc) => utc + GioVietNam;
}
