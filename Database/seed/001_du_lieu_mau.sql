/* Dữ liệu mẫu. Chạy sau QuanLyKhachSan.sql và migrations/002.
   Đã có đơn đặt phòng thì bỏ qua, nên chạy lại nhiều lần không sao. */
USE QuanLyKhachSan;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

/* ===== Chỉnh số lượng ở đây. Trước khi nộp (đề yêu cầu >= 2.000 bản ghi): 300 và 600 ===== */
DECLARE @SoKhach int = 50;
DECLARE @SoDon   int = 100;

IF EXISTS (SELECT 1 FROM dbo.DatPhong)
BEGIN
    PRINT N'Đã có đơn đặt phòng, không nạp dữ liệu mẫu.';
    RETURN;
END;

BEGIN TRANSACTION;

/* 1. Loại phòng */
INSERT dbo.LoaiPhong (Ten, MoTa, SoNguoiLonToiDa, SoTreEmToiDa, GiaCoBan, TienNghi)
SELECT v.Ten, v.MoTa, v.NL, v.TE, v.Gia, v.TienNghi
FROM (VALUES
    (N'Phòng đơn',    N'1 giường đơn',      1, 0,  350000, N'Wifi, điều hòa'),
    (N'Phòng đôi',    N'1 giường đôi',      2, 1,  550000, N'Wifi, điều hòa, tủ lạnh'),
    (N'Phòng hai giường', N'2 giường đơn',  2, 1,  600000, N'Wifi, điều hòa, tủ lạnh'),
    (N'Phòng gia đình',   N'2 giường đôi',  4, 2,  900000, N'Wifi, điều hòa, tủ lạnh, ban công'),
    (N'Phòng Deluxe', N'Giường lớn, view đẹp', 2, 2, 1200000, N'Wifi, bồn tắm, ban công')
) v(Ten, MoTa, NL, TE, Gia, TienNghi)
WHERE NOT EXISTS (SELECT 1 FROM dbo.LoaiPhong l WHERE l.Ten = v.Ten AND l.DaXoa = 0);

/* 2. Phòng: 3 tầng, mỗi tầng 10 phòng (101..110, 201..210, 301..310) */
;WITH so AS (SELECT TOP (30) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects),
loai AS (SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS stt, COUNT(*) OVER () AS tong
         FROM dbo.LoaiPhong WHERE DaXoa = 0)
INSERT dbo.Phong (LoaiPhongId, SoPhong, Tang)
SELECT loai.Id,
       CAST(((so.n - 1) / 10 + 1) * 100 + (so.n - 1) % 10 + 1 AS varchar(10)),
       (so.n - 1) / 10 + 1
FROM so
JOIN loai ON loai.stt = (so.n - 1) % loai.tong + 1
WHERE NOT EXISTS (SELECT 1 FROM dbo.Phong p
                  WHERE p.DaXoa = 0 AND p.SoPhong = CAST(((so.n - 1) / 10 + 1) * 100 + (so.n - 1) % 10 + 1 AS varchar(10)));

/* 3. Dịch vụ và minibar */
INSERT dbo.DichVu (Ma, Ten, NhomDichVu, DonGia)
SELECT v.Ma, v.Ten, v.Nhom, v.Gia
FROM (VALUES
    ('NUOC',   N'Nước suối',        'Minibar', 15000),
    ('COCA',   N'Nước ngọt',        'Minibar', 25000),
    ('BIA',    N'Bia lon',          'Minibar', 30000),
    ('MI',     N'Mì ly',            'Minibar', 20000),
    ('GIATUI', N'Giặt ủi',          'DichVu',  60000),
    ('ANSANG', N'Ăn sáng',          'DichVu', 100000),
    ('DONXE',  N'Đưa đón sân bay',  'DichVu', 300000),
    ('TREMUON',N'Trả phòng muộn',   'PhuThu', 100000)
) v(Ma, Ten, Nhom, Gia)
WHERE NOT EXISTS (SELECT 1 FROM dbo.DichVu d WHERE d.Ma = v.Ma AND d.DaXoa = 0);

/* 4. Khách hàng */
DECLARE @Khach TABLE (stt int PRIMARY KEY, Id int, HoTen nvarchar(150));
;WITH so AS (SELECT TOP (@SoKhach) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
             FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT dbo.KhachHang (HoTen, SoDienThoai, Email, LoaiGiayTo, SoGiayTo, QuocTich)
SELECT CHOOSE((n % 6) + 1, N'Nguyễn', N'Trần', N'Lê', N'Phạm', N'Vũ', N'Đỗ') + N' '
     + CHOOSE((n / 6 % 4) + 1, N'Văn', N'Thị', N'Minh', N'Ngọc') + N' '
     + CHOOSE((n / 24 % 8) + 1, N'An', N'Bình', N'Chi', N'Dũng', N'Hà', N'Lan', N'Nam', N'Trang'),
       '09' + RIGHT('00000000' + CAST(n AS varchar(10)), 8),
       'khach' + CAST(n AS varchar(10)) + '@example.com',
       'CCCD',
       'MAU' + RIGHT('000000000' + CAST(n AS varchar(10)), 9),
       N'Việt Nam'
FROM so;

INSERT @Khach
SELECT ROW_NUMBER() OVER (ORDER BY Id), Id, HoTen FROM dbo.KhachHang WHERE DaXoa = 0;

/* 5. Đơn đặt phòng.
   Mỗi phòng được chia thành các "ô" 3 ngày, mỗi đơn ở 1–2 đêm trong một ô nên không bao giờ trùng.
   Giờ lưu UTC: nhận 14:00 = 07:00 UTC, trả 12:00 = 05:00 UTC. */
DECLARE @Phong TABLE (stt int PRIMARY KEY, Id int, LoaiPhongId int, Gia decimal(18,2));
INSERT @Phong
SELECT ROW_NUMBER() OVER (ORDER BY p.Id), p.Id, p.LoaiPhongId, l.GiaCoBan
FROM dbo.Phong p JOIN dbo.LoaiPhong l ON l.Id = p.LoaiPhongId
WHERE p.DaXoa = 0;

DECLARE @SoPhong int = (SELECT COUNT(*) FROM @Phong);
DECLARE @SoKh    int = (SELECT COUNT(*) FROM @Khach);
DECLARE @Nay datetime2(0) = SYSUTCDATETIME();
DECLARE @BatDau date = DATEADD(day, -(((@SoDon - 1) / @SoPhong + 1) * 3 / 2), CAST(@Nay AS date));

DECLARE @Don TABLE (n int PRIMARY KEY, Ma varchar(20), KhachHangId int, HoTen nvarchar(150),
                    PhongId int, LoaiPhongId int, Gia decimal(18,2), SoDem int,
                    Den datetime2(0), Di datetime2(0), TrangThai varchar(20));

;WITH so AS (SELECT TOP (@SoDon) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
             FROM sys.all_objects a CROSS JOIN sys.all_objects b),
ngay AS (SELECT n, n % 2 + 1 AS SoDem,
                DATEADD(day, ((n - 1) / @SoPhong) * 3, @BatDau) AS D
         FROM so),
gio AS (SELECT n, SoDem,
               DATEADD(hour, 7, CAST(D AS datetime2(0))) AS Den,
               DATEADD(hour, 5, CAST(DATEADD(day, SoDem, D) AS datetime2(0))) AS Di
        FROM ngay)
INSERT @Don
SELECT g.n,
       'DP' + CAST(YEAR(g.Den) AS varchar(4)) + RIGHT('000000' + CAST(g.n AS varchar(10)), 6),
       k.Id, k.HoTen, p.Id, p.LoaiPhongId, p.Gia, g.SoDem, g.Den, g.Di,
       CASE WHEN g.n % 17 = 0   THEN 'DaHuy'
            WHEN g.Di  <= @Nay  THEN 'DaTraPhong'
            WHEN g.Den <= @Nay  THEN 'DaNhanPhong'
            ELSE 'DaXacNhan' END
FROM gio g
JOIN @Phong p ON p.stt = (g.n - 1) % @SoPhong + 1
JOIN @Khach k ON k.stt = (g.n - 1) % @SoKh + 1;

INSERT dbo.DatPhong (Ma, KhachHangId, KenhId, TrangThai, NgayNhanPhong, NgayTraPhong,
                     SoNguoiLon, TongTamTinh, LyDoHuy)
SELECT Ma, KhachHangId, n % 5 + 1, TrangThai, Den, Di, 1, Gia * SoDem,
       CASE WHEN TrangThai = 'DaHuy' THEN N'Khách đổi lịch' END
FROM @Don;

INSERT dbo.ChiTietDatPhong (DatPhongId, LoaiPhongId, PhongId, TuNgay, DenNgay, DangHoatDong)
SELECT d.Id, x.LoaiPhongId, x.PhongId, x.Den, x.Di, CASE WHEN x.TrangThai = 'DaHuy' THEN 0 ELSE 1 END
FROM @Don x JOIN dbo.DatPhong d ON d.Ma = x.Ma;

UPDATE dbo.Phong SET TrangThai = 'DangO'
WHERE Id IN (SELECT PhongId FROM @Don WHERE TrangThai = 'DaNhanPhong');

/* 6. Phiếu tính tiền và các khoản */
INSERT dbo.PhieuTinhTien (DatPhongId, TrangThai, DongLucUtc)
SELECT d.Id,
       CASE WHEN x.TrangThai IN ('DaTraPhong', 'DaHuy') THEN 'DaDong' ELSE 'DangMo' END,
       CASE WHEN x.TrangThai = 'DaTraPhong' THEN x.Di WHEN x.TrangThai = 'DaHuy' THEN @Nay END
FROM @Don x JOIN dbo.DatPhong d ON d.Ma = x.Ma;

;WITH o AS (SELECT ph.Id AS PhieuId, c.Id AS ChiTietId, x.n, x.Gia, x.SoDem, x.Den
            FROM @Don x
            JOIN dbo.DatPhong d ON d.Ma = x.Ma
            JOIN dbo.ChiTietDatPhong c ON c.DatPhongId = d.Id
            JOIN dbo.PhieuTinhTien ph ON ph.DatPhongId = d.Id
            WHERE x.TrangThai IN ('DaTraPhong', 'DaNhanPhong'))
INSERT dbo.ChiTietPhieu (PhieuId, ChiTietDatPhongId, LoaiKhoan, MoTa, NgaySuDung, SoLuong, DonGia)
SELECT o.PhieuId, o.ChiTietId, 'TienPhong', N'Tiền phòng',
       CAST(DATEADD(day, dem.k, o.Den) AS date), 1, o.Gia
FROM o JOIN (VALUES (0), (1)) dem(k) ON dem.k < o.SoDem;

INSERT dbo.ChiTietPhieu (PhieuId, DichVuId, LoaiKhoan, MoTa, NgaySuDung, SoLuong, DonGia)
SELECT ph.Id, dv.Id, dv.NhomDichVu, dv.Ten, CAST(x.Den AS date), x.n % 2 + 1, dv.DonGia
FROM @Don x
JOIN dbo.DatPhong d ON d.Ma = x.Ma
JOIN dbo.PhieuTinhTien ph ON ph.DatPhongId = d.Id
JOIN dbo.DichVu dv ON dv.Ma = CHOOSE(x.n % 4 + 1, 'NUOC', 'COCA', 'BIA', 'ANSANG')
WHERE x.TrangThai IN ('DaTraPhong', 'DaNhanPhong') AND x.n % 3 = 0;

/* 7. Hoá đơn VAT 10% và thanh toán cho đơn đã trả phòng */
;WITH tien AS (
    SELECT ph.Id AS PhieuId, x.n, x.HoTen, x.Di, SUM(ct.ThanhTien) AS TruocThue
    FROM @Don x
    JOIN dbo.DatPhong d ON d.Ma = x.Ma
    JOIN dbo.PhieuTinhTien ph ON ph.DatPhongId = d.Id
    JOIN dbo.ChiTietPhieu ct ON ct.PhieuId = ph.Id
    WHERE x.TrangThai = 'DaTraPhong'
    GROUP BY ph.Id, x.n, x.HoTen, x.Di),
danhSo AS (SELECT *, ROW_NUMBER() OVER (PARTITION BY YEAR(Di) ORDER BY Di, n) AS stt FROM tien)
INSERT dbo.HoaDon (PhieuId, SoHoaDon, NgayLap, TenNguoiMua, TienTruocThue, ThueSuatVat, TienVat, TongTien)
SELECT PhieuId, 'HD' + CAST(YEAR(Di) AS varchar(4)) + RIGHT('000000' + CAST(stt AS varchar(10)), 6),
       CAST(Di AS date), HoTen, TruocThue, 10, ROUND(TruocThue * 0.1, 0), TruocThue + ROUND(TruocThue * 0.1, 0)
FROM danhSo;

INSERT dbo.ThanhToan (PhieuId, HoaDonId, PhuongThuc, LoaiThanhToan, SoTien, ThanhToanLucUtc)
SELECT h.PhieuId, h.Id, CHOOSE(h.Id % 3 + 1, 'TienMat', 'The', 'ChuyenKhoan'), 'ThanhToan', h.TongTien,
       CAST(h.NgayLap AS datetime2(0))
FROM dbo.HoaDon h;

/* Bộ đếm phải khớp để số hoá đơn tiếp theo không trùng */
DELETE dbo.BoDemHoaDon;
INSERT dbo.BoDemHoaDon ([Nam], SoCuoi)
SELECT YEAR(NgayLap), COUNT(*) FROM dbo.HoaDon GROUP BY YEAR(NgayLap);

COMMIT;

/* Đếm lại */
SELECT t.name AS Bang, SUM(p.rows) AS SoBanGhi
FROM sys.tables t JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0, 1)
GROUP BY t.name ORDER BY t.name;
PRINT N'Đã nạp dữ liệu mẫu.';
GO
