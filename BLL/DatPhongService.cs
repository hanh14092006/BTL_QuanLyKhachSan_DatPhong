using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Model;

namespace BLL;

// chiCuaNguoiDung: id tài khoản khi người gọi là KhachHang, null khi là nhân viên
public class DatPhongService
{
    private const int SoDemToiDa = 92;
    private const byte KenhTrangWeb = 4;
    private static readonly TimeSpan GioVietNam = TimeSpan.FromHours(7);

    private readonly IDatPhongRepository _repo;
    private readonly IBangGiaRepository _bangGia;
    private readonly IKhachHangRepository _khachHang;
    private readonly INguoiDungRepository _nguoiDung;
    private readonly INhatKy _nhatKy;
    private readonly INguoiGoi _nguoiGoi;
    private readonly IThongBaoDatPhong _thongBao;
    private readonly TimeProvider _dongHo;

    public DatPhongService(IDatPhongRepository repo, IBangGiaRepository bangGia, IKhachHangRepository khachHang,
        INguoiDungRepository nguoiDung, INhatKy nhatKy, INguoiGoi nguoiGoi, IThongBaoDatPhong thongBao,
        TimeProvider dongHo)
    {
        _repo = repo;
        _bangGia = bangGia;
        _khachHang = khachHang;
        _nguoiDung = nguoiDung;
        _nhatKy = nhatKy;
        _nguoiGoi = nguoiGoi;
        _thongBao = thongBao;
        _dongHo = dongHo;
    }

    // ---------- Tìm phòng trống ----------

    public async Task<IReadOnlyList<LoaiPhongTrong>> TimPhongTrongAsync(TimPhongRequest y)
    {
        var (tu, den) = await ChuanHoaAsync(y.KieuDat, y.TuNgay!.Value, y.DenNgay!.Value);
        var ketQua = new List<LoaiPhongTrong>();

        foreach (var loai in (await _repo.LayCacLoaiAsync()).Where(l => y.LoaiPhongId is null || l.Id == y.LoaiPhongId))
        {
            var phong = await _repo.LayPhongBanDuocAsync(loai.Id);
            var dangGiu = await _repo.LayDongDangGiuAsync(loai.Id, tu, den);
            var conTrong = Math.Max(0, phong.Count - TinhPhongTrong.SoBanCungLuc(dangGiu, tu, den));
            var soPhongCan = SoPhongCan(loai, y.SoNguoiLon, y.SoTreEm);
            if (soPhongCan is null || soPhongCan > conTrong) continue;

            var bangGia = (await _bangGia.LayApDungAsync(loai.Id)).ToList();
            var cacDem = TinhTien(bangGia, loai.GiaCoBan, y.KieuDat, tu, den);
            if (cacDem is null) continue;   // loại phòng này không cho thuê theo giờ

            var trong = phong
                .Where(p => !dangGiu.Any(d => d.PhongId == p.Id && TinhPhongTrong.GiaoNhau(d, tu, den)))
                .Select(p => new PhongGon(p.Id, p.SoPhong, p.Tang)).ToList();

            ketQua.Add(new(loai.Id, loai.Ten, loai.SoNguoiLonToiDa, loai.SoTreEmToiDa, conTrong, soPhongCan.Value,
                trong, cacDem.Select(c => new GiaMotDem(DateOnly.FromDateTime(c.Ngay), c.Gia, c.NguonGia)).ToList(),
                cacDem.Sum(c => c.Gia)));
        }
        return ketQua;
    }

    // Cần ít nhất mấy phòng loại này cho đoàn khách; trẻ em được ngủ vào chỗ người lớn còn dư
    private static int? SoPhongCan(LoaiPhong loai, int nguoiLon, int treEm)
    {
        for (var n = 1; n <= 20; n++)
            if (nguoiLon <= n * loai.SoNguoiLonToiDa && nguoiLon + treEm <= n * (loai.SoNguoiLonToiDa + loai.SoTreEmToiDa))
                return n;
        return null;
    }

    // ---------- Xem ----------

    public async Task<KetQuaPhanTrang<DatPhongDong>> DanhSachAsync(LocDatPhong loc, int? chiCuaNguoiDung)
    {
        KiemTra.SapXep(loc.SapXep, "ngayNhanPhong", "ma", "tongTamTinh");
        var tuUtc = loc.TuNgay?.ToDateTime(TimeOnly.MinValue) - GioVietNam;
        var denUtc = loc.DenNgay?.AddDays(1).ToDateTime(TimeOnly.MinValue) - GioVietNam;
        var kq = await _repo.DanhSachAsync(loc, tuUtc, denUtc, chiCuaNguoiDung);
        return new(kq.DuLieu.Select(d => new DatPhongDong(d.Id, d.Ma, d.TenKhach, d.SoDienThoai, d.TenKenh, d.TrangThai,
            d.KieuDat, VietNam(d.NgayNhanPhong), VietNam(d.NgayTraPhong), d.TongTamTinh, d.TienCoc)).ToList(),
            kq.Trang, kq.KichThuoc, kq.TongSo);
    }

    public async Task<DatPhongChiTiet> LayTheoIdAsync(int id, int? chiCuaNguoiDung)
    {
        var don = await LayDonAsync(id, chiCuaNguoiDung);
        var dong = await _repo.LayDongPhongAsync(id);
        var phieu = await _repo.LayPhieuAsync(id);
        var khoan = phieu is null ? Array.Empty<KhoanPhieu>() : (IReadOnlyList<KhoanPhieu>)await _repo.LayKhoanAsync(phieu.Id);
        var thu = phieu is null ? Array.Empty<ThanhToan>() : (IReadOnlyList<ThanhToan>)await _repo.LayThanhToanAsync(phieu.Id);

        // Đơn đã huỷ thì cho xem các phòng từng đặt; đơn còn sống chỉ hiện phòng đang giữ
        var phong = don.TrangThai is "DaHuy" or "KhongDen" ? dong : dong.Where(d => d.DangHoatDong).ToList();
        if (phong.Count == 0) phong = dong;

        var cacKhoan = khoan.Select(k => new KhoanDto(k.Id, k.LoaiKhoan, k.MoTa, DateOnly.FromDateTime(k.NgaySuDung),
            k.SoLuong, k.DonGia, Math.Round(k.SoLuong * k.DonGia, 2))).ToList();
        var phieuDto = new PhieuDto(phieu?.Id ?? 0, phieu?.TrangThai ?? "DangMo", cacKhoan,
            thu.Select(t => new ThanhToanDto(t.PhuongThuc, t.LoaiThanhToan, t.SoTien, VietNam(t.ThanhToanLucUtc))).ToList(),
            cacKhoan.Sum(k => k.ThanhTien), DaThu(thu));

        return new(don.Id, don.Ma, don.TrangThai, don.KenhId, don.TenKenh, don.KieuDat,
            VietNam(don.NgayNhanPhong), VietNam(don.NgayTraPhong), don.SoNguoiLon, don.SoTreEm,
            don.TongTamTinh, don.TienCoc, phieuDto.Id, don.PhienBanDong, don.GhiChu, don.LyDoHuy, don.PhiHuy,
            new(don.KhachHangId, don.TenKhach, don.SoDienThoai, don.Email),
            phong.Select(d => new PhongTrongDon(d.Id, d.LoaiPhongId, d.TenLoaiPhong, d.PhongId, d.SoPhong, d.DangHoatDong,
                VietNam(d.TuNgay), VietNam(d.DenNgay))).ToList(),
            khoan.Where(k => k.LoaiKhoan == "TienPhong" && k.LoaiPhongId is not null)
                .Select(k => new GiaDemDaChot(k.LoaiPhongId!.Value, DateOnly.FromDateTime(k.NgaySuDung), k.DonGia, NguonGia(k.MoTa)))
                .ToList(),
            phieuDto);
    }

    // ---------- Đặt ----------

    public async Task<DatPhongChiTiet> TaoAsync(TaoDatPhongRequest y, string? khoaGuiTrung, int? chiCuaNguoiDung,
        bool nhanNgay = false)
    {
        if (khoaGuiTrung?.Length > 64)
            throw new LoiNghiepVu(400, "KHOA_QUA_DAI", "Idempotency-Key tối đa 64 ký tự.");
        KiemTra.TienNguyen(y.TienCoc, "tienCoc");
        if (chiCuaNguoiDung is not null && y.TienCoc > 0)
            throw new LoiNghiepVu(422, "KHONG_DUOC_GHI_COC", "Tiền cọc chỉ do lễ tân ghi nhận sau khi đã thu.");
        if (y.TienCoc > 0 && y.PhuongThucCoc is null)
            throw new LoiNghiepVu(400, "THIEU_PHUONG_THUC", "Có tiền cọc thì cần phuongThucCoc.");

        var kenhId = chiCuaNguoiDung is not null
            ? KenhTrangWeb
            : y.KenhId ?? throw new LoiNghiepVu(400, "THIEU_KENH", "Cần kenhId.");
        if (!await _repo.KenhHopLeAsync(kenhId))
            throw new LoiNghiepVu(422, "KENH_KHONG_HOP_LE", $"Không có kênh đặt phòng mã {kenhId}.");

        var (tu, den) = await ChuanHoaAsync(y.KieuDat, y.NgayNhanPhong!.Value, y.NgayTraPhong!.Value);
        KiemTraKhongPhaiQuaKhu(tu);
        // Khách vãng lai vào phòng ngay: giữ phòng từ lúc vào thật, không lùi về 14:00
        if (nhanNgay && Luc() > tu && Luc() < den) tu = new DateTime(Luc().Ticks / TimeSpan.TicksPerSecond * TimeSpan.TicksPerSecond);

        // Gộp id người gọi vào khoá để người này không đọc được đơn của người khác bằng khoá trùng
        var khoa = string.IsNullOrWhiteSpace(khoaGuiTrung) ? null
            : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{_nguoiGoi.Id}:{khoaGuiTrung.Trim()}")));

        int id;
        using (var gd = GiaoDich.Moi())
        {
            var cacLoai = await KhoaVaLayLoaiAsync(y.CacPhong);

            // Kiểm tra khoá SAU khi đã khoá loại phòng: hai lần bấm cùng lúc thì lần sau thấy đơn của lần trước
            if (khoa is not null && await _repo.TimTheoKhoaAsync(khoa) is int daCo)
                return await LayTheoIdAsync(daCo, chiCuaNguoiDung);

            KiemTraSucChua(y.CacPhong, cacLoai, y.SoNguoiLon, y.SoTreEm);
            await KiemTraConPhongAsync(y.CacPhong, cacLoai, tu, den);
            var tienTungPhong = await TinhTienTungPhongAsync(y.CacPhong, cacLoai, y.KieuDat, tu, den, new());
            var tong = tienTungPhong.Sum(p => p.Sum(d => d.Gia));
            if (y.TienCoc > tong)
                throw new LoiNghiepVu(422, "COC_QUA_LON", $"Tiền cọc không được vượt tiền phòng ({tong:0}).");

            var khachId = await LayKhachAsync(y, chiCuaNguoiDung);
            id = await _repo.ThemAsync(new DatPhong
            {
                KhachHangId = khachId, KenhId = kenhId, KieuDat = y.KieuDat, TrangThai = "DaXacNhan",
                NgayNhanPhong = tu, NgayTraPhong = den, SoNguoiLon = (byte)y.SoNguoiLon, SoTreEm = (byte)y.SoTreEm,
                TienCoc = y.TienCoc, TongTamTinh = tong, GhiChu = y.GhiChu?.Trim(), KhoaChongTrung = khoa,
                NguoiTao = _nguoiGoi.Id
            }, VietNam(Luc()).Year);
            var phieuId = await _repo.ThemPhieuAsync(id);
            await GhiPhongAsync(id, phieuId, y.CacPhong, tienTungPhong, tu, den);
            if (y.TienCoc > 0)
                await _repo.ThemThanhToanAsync(new ThanhToan
                {
                    PhieuId = phieuId, PhuongThuc = y.PhuongThucCoc!, LoaiThanhToan = "DatCoc",
                    SoTien = y.TienCoc, NguoiThu = _nguoiGoi.Id
                });

            await _nhatKy.GhiAsync("Them", "DatPhong", id, null, await LayTheoIdAsync(id, null));
            gd.Complete();
        }

        var moi = await LayTheoIdAsync(id, null);
        if (!nhanNgay) await _thongBao.GuiAsync(moi, SuKienDatPhong.XacNhan);   // ngoài giao dịch
        return moi;
    }

    // ---------- Sửa ----------

    public async Task<DatPhongChiTiet> SuaAsync(int id, SuaDatPhongRequest y, int? chiCuaNguoiDung)
    {
        using (var gd = GiaoDich.Moi())
        {
            var cacLoai = await KhoaVaLayLoaiAsync(y.CacPhong);
            var don = await LayDonAsync(id, chiCuaNguoiDung);
            if (don.TrangThai is not ("ChoXuLy" or "DaXacNhan"))
                throw new LoiNghiepVu(422, "KHONG_SUA_DUOC", "Chỉ sửa được đơn chưa nhận phòng.");
            var cu = await LayTheoIdAsync(id, null);

            var (tu, den) = await ChuanHoaAsync(don.KieuDat, y.NgayNhanPhong!.Value, y.NgayTraPhong!.Value);
            if (tu != don.NgayNhanPhong) KiemTraKhongPhaiQuaKhu(tu);
            KiemTraSucChua(y.CacPhong, cacLoai, y.SoNguoiLon, y.SoTreEm);

            // Đêm đã đặt trước giữ nguyên giá đã chốt (BR-04), chỉ đêm mới thêm mới tính giá hiện hành
            var phieu = await _repo.LayPhieuAsync(id)
                        ?? throw new LoiNghiepVu(422, "THIEU_PHIEU", "Đơn này chưa có phiếu tính tiền.");
            var giuGio = don.KieuDat == "TheoDem" || (tu == don.NgayNhanPhong && den == don.NgayTraPhong);
            var giaCu = (giuGio ? await _repo.LayKhoanAsync(phieu.Id) : Array.Empty<KhoanPhieu>())
                .Where(k => k.LoaiKhoan == "TienPhong" && k.LoaiPhongId is not null)
                .GroupBy(k => (k.LoaiPhongId!.Value, k.NgaySuDung.Date))
                .ToDictionary(g => g.Key, g => new Queue<KhoanPhieu>(g));

            // Bỏ phòng cũ của chính đơn này ra trước rồi mới đếm phòng trống
            don.NgayNhanPhong = tu;
            don.NgayTraPhong = den;
            don.SoNguoiLon = (byte)y.SoNguoiLon;
            don.SoTreEm = (byte)y.SoTreEm;
            don.GhiChu = y.GhiChu?.Trim();
            don.PhienBanDong = y.PhienBanDong!;
            var tienTungPhong = await TinhTienTungPhongAsync(y.CacPhong, cacLoai, don.KieuDat, tu, den, giaCu);
            don.TongTamTinh = tienTungPhong.Sum(p => p.Sum(d => d.Gia));
            if (!await _repo.SuaAsync(don))
                throw new LoiNghiepVu(409, "DA_BI_SUA", "Đơn vừa được người khác sửa, hãy tải lại.");

            await _repo.NgungDongPhongAsync(id);
            await _repo.XoaKhoanTienPhongAsync(phieu.Id);
            await KiemTraConPhongAsync(y.CacPhong, cacLoai, tu, den);
            await GhiPhongAsync(id, phieu.Id, y.CacPhong, tienTungPhong, tu, den);

            await _nhatKy.GhiAsync("Sua", "DatPhong", id, cu, await LayTheoIdAsync(id, null));
            gd.Complete();
        }

        var sau = await LayTheoIdAsync(id, null);
        await _thongBao.GuiAsync(sau, SuKienDatPhong.CapNhat);
        return sau;
    }

    // ---------- Huỷ ----------

    public async Task<KetQuaHuy> HuyAsync(int id, HuyDatPhongRequest y, int? chiCuaNguoiDung)
    {
        KetQuaHuy ketQua;
        using (var gd = GiaoDich.Moi())
        {
            var cu = await LayTheoIdAsync(id, chiCuaNguoiDung);
            if (cu.TrangThai is not ("ChoXuLy" or "DaXacNhan"))
                throw new LoiNghiepVu(422, "KHONG_HUY_DUOC", "Chỉ huỷ được đơn chưa nhận phòng.");

            var cauHinh = await _repo.LayCauHinhAsync();
            var mienPhiTruoc = SoCauHinh(cauHinh, "Huy.MienPhiTruocSoGio", 48);
            var phanTram = SoCauHinh(cauHinh, "Huy.PhanTramPhi", 100);

            var phi = 0m;
            var conLai = cu.NgayNhanPhong.UtcDateTime - Luc();
            if (conLai < TimeSpan.FromHours((double)mienPhiTruoc))
            {
                var tienPhong = cu.Phieu.CacKhoan.Where(k => k.LoaiKhoan == "TienPhong").ToList();
                var demDau = tienPhong.Count == 0 ? 0 : tienPhong.Where(k => k.NgaySuDung == tienPhong.Min(x => x.NgaySuDung)).Sum(k => k.ThanhTien);
                phi = Math.Round(demDau * phanTram / 100, 0, MidpointRounding.AwayFromZero);
            }

            if (!await _repo.HuyAsync(id, y.LyDo.Trim(), phi))
                throw new LoiNghiepVu(422, "KHONG_HUY_DUOC", "Đơn vừa đổi trạng thái, hãy tải lại.");
            await _repo.NgungDongPhongAsync(id);
            await _repo.XoaKhoanTienPhongAsync(cu.PhieuId);
            if (phi > 0)
                await _repo.ThemKhoanAsync(new KhoanPhieu
                {
                    PhieuId = cu.PhieuId, LoaiKhoan = "PhuThu", MoTa = "Phí huỷ muộn",
                    NgaySuDung = VietNam(Luc()).Date, SoLuong = 1, DonGia = phi, NguoiTao = _nguoiGoi.Id
                });

            var thu = await _repo.LayThanhToanAsync(cu.PhieuId);
            var daThu = DaThu(thu);
            var hoan = Math.Max(0, daThu - phi);
            if (hoan > 0)
                await _repo.ThemThanhToanAsync(new ThanhToan
                {
                    PhieuId = cu.PhieuId, PhuongThuc = thu.Last(t => t.LoaiThanhToan != "HoanTien").PhuongThuc,
                    LoaiThanhToan = "HoanTien", SoTien = hoan, NguoiThu = _nguoiGoi.Id
                });
            if (phi <= daThu) await _repo.DongPhieuAsync(cu.PhieuId);   // khách còn nợ phí thì để phiếu mở

            await _nhatKy.GhiAsync("Huy", "DatPhong", id, cu, await LayTheoIdAsync(id, null));
            gd.Complete();
            ketQua = new(id, cu.Ma, "DaHuy", phi, hoan);
        }

        await _thongBao.GuiAsync(await LayTheoIdAsync(id, null), SuKienDatPhong.Huy);   // ngoài giao dịch
        return ketQua;
    }

    // ---------- Dùng chung ----------

    private record DemTinh(DateTime Ngay, decimal Gia, string NguonGia);

    private async Task<DatPhong> LayDonAsync(int id, int? chiCuaNguoiDung)
    {
        var don = await _repo.LayTheoIdAsync(id);
        // Đơn của người khác trả 404 để không lộ là nó tồn tại
        if (don is null || (chiCuaNguoiDung is not null && don.NguoiDungIdCuaKhach != chiCuaNguoiDung))
            throw LoiNghiepVu.KhongTimThay($"Không có đơn đặt phòng mã {id}.");
        return don;
    }

    // Đặt theo đêm: lấy ngày theo giờ Việt Nam rồi gắn giờ nhận/trả chuẩn. Trả giờ UTC.
    private async Task<(DateTime Tu, DateTime Den)> ChuanHoaAsync(string kieuDat, DateTimeOffset tu, DateTimeOffset den)
    {
        if (kieuDat == "TheoGio")
        {
            if (den <= tu) throw new LoiNghiepVu(400, "KHOANG_NGAY_SAI", "Giờ trả phải sau giờ nhận.");
            if (den - tu > TimeSpan.FromHours(24))
                throw new LoiNghiepVu(422, "QUA_24_GIO", "Thuê theo giờ không quá 24 giờ, hãy đặt theo đêm.");
            return (tu.UtcDateTime, den.UtcDateTime);
        }

        var ngayNhan = tu.ToOffset(GioVietNam).Date;
        var ngayTra = den.ToOffset(GioVietNam).Date;
        var soDem = (ngayTra - ngayNhan).Days;
        if (soDem < 1 || soDem > SoDemToiDa)
            throw new LoiNghiepVu(400, "KHOANG_NGAY_SAI", $"Số đêm phải từ 1 đến {SoDemToiDa}.");

        var cauHinh = await _repo.LayCauHinhAsync();
        return (ngayNhan + GioCauHinh(cauHinh, "LuuTru.GioNhanPhong", 14) - GioVietNam,
                ngayTra + GioCauHinh(cauHinh, "LuuTru.GioTraPhong", 12) - GioVietNam);
    }

    private void KiemTraKhongPhaiQuaKhu(DateTime tuUtc)
    {
        if (VietNam(tuUtc).Date < VietNam(Luc()).Date)
            throw new LoiNghiepVu(422, "NGAY_DA_QUA", "Ngày nhận phòng đã qua.");
    }

    // Khoá theo id tăng dần để hai đơn nhiều loại phòng không chờ chéo nhau
    private async Task<IReadOnlyDictionary<int, LoaiPhong>> KhoaVaLayLoaiAsync(List<PhongDatRequest> cacPhong)
    {
        var tatCa = (await _repo.LayCacLoaiAsync()).ToDictionary(l => l.Id);
        foreach (var loaiId in cacPhong.Select(p => p.LoaiPhongId).Distinct().OrderBy(x => x))
        {
            if (!tatCa.ContainsKey(loaiId))
                throw new LoiNghiepVu(422, "LOAI_PHONG_KHONG_TON_TAI", $"Không có loại phòng mã {loaiId}.");
            if (!await _repo.KhoaLoaiPhongAsync(loaiId))
                throw new LoiNghiepVu(409, "HE_THONG_BAN", "Đang có nhiều người đặt, hãy thử lại.");
        }
        return tatCa;
    }

    private static void KiemTraSucChua(List<PhongDatRequest> cacPhong, IReadOnlyDictionary<int, LoaiPhong> loai,
        int nguoiLon, int treEm)
    {
        var toiDaLon = cacPhong.Sum(p => loai[p.LoaiPhongId].SoNguoiLonToiDa);
        var toiDaTre = cacPhong.Sum(p => loai[p.LoaiPhongId].SoTreEmToiDa);
        if (nguoiLon > toiDaLon || nguoiLon + treEm > toiDaLon + toiDaTre)
            throw new LoiNghiepVu(422, "QUA_SUC_CHUA",
                $"Các phòng đã chọn chỉ chứa {toiDaLon} người lớn và {toiDaTre} trẻ em.");
    }

    private async Task KiemTraConPhongAsync(List<PhongDatRequest> cacPhong, IReadOnlyDictionary<int, LoaiPhong> loai,
        DateTime tu, DateTime den)
    {
        var chon = cacPhong.Where(p => p.PhongId is not null).Select(p => p.PhongId!.Value).ToList();
        if (chon.Count != chon.Distinct().Count())
            throw new LoiNghiepVu(400, "TRUNG_PHONG_TRONG_DON", "Một phòng bị chọn hai lần.");

        foreach (var nhom in cacPhong.GroupBy(p => p.LoaiPhongId))
        {
            var phong = await _repo.LayPhongBanDuocAsync(nhom.Key);
            var dangGiu = await _repo.LayDongDangGiuAsync(nhom.Key, tu, den);
            if (TinhPhongTrong.SoBanCungLuc(dangGiu, tu, den) + nhom.Count() > phong.Count)
                throw new LoiNghiepVu(409, "HET_PHONG",
                    $"Loại phòng {loai[nhom.Key].Ten} không còn đủ phòng trong khoảng ngày này.");

            foreach (var yc in nhom.Where(p => p.PhongId is not null))
            {
                if (phong.All(p => p.Id != yc.PhongId))
                    throw new LoiNghiepVu(422, "PHONG_KHONG_HOP_LE",
                        $"Phòng mã {yc.PhongId} không thuộc loại đã chọn hoặc đang bảo trì.");
                if (dangGiu.Any(d => d.PhongId == yc.PhongId && TinhPhongTrong.GiaoNhau(d, tu, den)))
                    throw new LoiNghiepVu(409, "TRUNG_PHONG", "Phòng đã chọn có người đặt trong khoảng này.");
            }
        }
    }

    // null: loại phòng không có giá theo giờ
    private static List<DemTinh>? TinhTien(List<BangGia> bangGia, decimal giaCoBan, string kieuDat, DateTime tu, DateTime den)
    {
        var ngayNhan = DateOnly.FromDateTime(VietNam(tu).DateTime);
        if (kieuDat == "TheoGio")
        {
            var giaGio = TinhGia.Chon(bangGia, "TheoGio", ngayNhan);
            if (giaGio is null) return null;
            var soGio = TinhGia.SoGio(den - tu);
            var tran = TinhGia.MotDem(bangGia, giaCoBan, ngayNhan).Gia;
            return new() { new(ngayNhan.ToDateTime(TimeOnly.MinValue), TinhGia.TheoGio(giaGio, soGio, tran), $"{giaGio.Ten}, {soGio} giờ") };
        }

        var soDem = DateOnly.FromDateTime(VietNam(den).DateTime).DayNumber - ngayNhan.DayNumber;
        return Enumerable.Range(0, soDem)
            .Select(i => TinhGia.MotDem(bangGia, giaCoBan, ngayNhan.AddDays(i)))
            .Select(g => new DemTinh(g.Ngay.ToDateTime(TimeOnly.MinValue), g.Gia, g.NguonGia))
            .ToList();
    }

    private async Task<List<List<DemTinh>>> TinhTienTungPhongAsync(List<PhongDatRequest> cacPhong,
        IReadOnlyDictionary<int, LoaiPhong> loai, string kieuDat, DateTime tu, DateTime den,
        Dictionary<(int, DateTime), Queue<KhoanPhieu>> giaCu)
    {
        var ketQua = new List<List<DemTinh>>();
        var daDoc = new Dictionary<int, List<BangGia>>();
        foreach (var p in cacPhong)
        {
            if (!daDoc.TryGetValue(p.LoaiPhongId, out var bangGia))
                daDoc[p.LoaiPhongId] = bangGia = (await _bangGia.LayApDungAsync(p.LoaiPhongId)).ToList();

            var dem = TinhTien(bangGia, loai[p.LoaiPhongId].GiaCoBan, kieuDat, tu, den)
                      ?? throw new LoiNghiepVu(422, "CHUA_CO_GIA_GIO", "Loại phòng này chưa có giá theo giờ.");
            ketQua.Add(dem.Select(d => giaCu.TryGetValue((p.LoaiPhongId, d.Ngay), out var q) && q.Count > 0
                ? GiuGia(d, q.Dequeue()) : d).ToList());
        }
        return ketQua;
    }

    private static DemTinh GiuGia(DemTinh moi, KhoanPhieu cu) => moi with { Gia = cu.DonGia, NguonGia = NguonGia(cu.MoTa) };

    private async Task GhiPhongAsync(int datPhongId, int phieuId, List<PhongDatRequest> cacPhong,
        List<List<DemTinh>> tien, DateTime tu, DateTime den)
    {
        for (var i = 0; i < cacPhong.Count; i++)
        {
            var dongId = await _repo.ThemDongPhongAsync(new DongPhong
            {
                DatPhongId = datPhongId, LoaiPhongId = cacPhong[i].LoaiPhongId, PhongId = cacPhong[i].PhongId,
                TuNgay = tu, DenNgay = den
            });
            foreach (var dem in tien[i])
                await _repo.ThemKhoanAsync(new KhoanPhieu
                {
                    PhieuId = phieuId, ChiTietDatPhongId = dongId, LoaiKhoan = "TienPhong",
                    MoTa = TienToMoTa + dem.NguonGia, NgaySuDung = dem.Ngay, SoLuong = 1, DonGia = dem.Gia,
                    NguoiTao = _nguoiGoi.Id
                });
        }
    }

    private const string TienToMoTa = "Tiền phòng - ";
    private static string NguonGia(string moTa) => moTa.StartsWith(TienToMoTa) ? moTa[TienToMoTa.Length..] : moTa;

    private async Task<int> LayKhachAsync(TaoDatPhongRequest y, int? chiCuaNguoiDung)
    {
        if (chiCuaNguoiDung is int nguoiDungId)
        {
            // Khách tự đặt: lấy hồ sơ từ token, bỏ qua mọi thông tin khách gửi lên
            if (await _repo.TimKhachTheoNguoiDungAsync(nguoiDungId) is { } cuaToi) return cuaToi.Id;
            var nguoi = await _nguoiDung.TimTheoIdAsync(nguoiDungId)
                        ?? throw new LoiNghiepVu(401, "TAI_KHOAN_KHONG_CON", "Tài khoản không còn tồn tại.");
            return await _repo.TaoKhachAsync(new KhachHang
            {
                NguoiDungId = nguoiDungId, HoTen = nguoi.HoTen, Email = nguoi.Email, SoDienThoai = nguoi.SoDienThoai
            });
        }

        if (y.KhachHangId is int id)
            return (await _khachHang.LayTheoIdAsync(id))?.Id
                   ?? throw new LoiNghiepVu(422, "KHACH_KHONG_TON_TAI", $"Không có khách hàng mã {id}.");

        var k = y.KhachHang ?? throw new LoiNghiepVu(400, "THIEU_KHACH", "Cần khachHangId hoặc khachHang.");
        var hoTen = k.HoTen.Trim();
        var sdt = k.SoDienThoai.Trim();
        if (await _repo.TimKhachTheoTenSdtAsync(hoTen, sdt) is { } daCo) return daCo.Id;
        return await _repo.TaoKhachAsync(new KhachHang
        {
            HoTen = hoTen, SoDienThoai = sdt, Email = k.Email?.Trim().ToLowerInvariant()
        });
    }

    private static decimal DaThu(IEnumerable<ThanhToan> thu) =>
        thu.Sum(t => t.LoaiThanhToan == "HoanTien" ? -t.SoTien : t.SoTien);

    private static decimal SoCauHinh(IReadOnlyDictionary<string, string> c, string khoa, decimal macDinh) =>
        c.TryGetValue(khoa, out var v) && decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var so)
            ? so : macDinh;

    private static TimeSpan GioCauHinh(IReadOnlyDictionary<string, string> c, string khoa, int macDinh) =>
        c.TryGetValue(khoa, out var v) && TimeSpan.TryParse(v, CultureInfo.InvariantCulture, out var gio)
            ? gio : TimeSpan.FromHours(macDinh);

    private DateTime Luc() => _dongHo.GetUtcNow().UtcDateTime;

    // CSDL lưu giờ UTC; trả ra ngoài kèm +07:00
    private static DateTimeOffset VietNam(DateTime utc) =>
        new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToOffset(GioVietNam);
}
