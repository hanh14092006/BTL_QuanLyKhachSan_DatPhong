/* =====================================================================
   QuanLyKhachSan – Hệ thống quản lý khách sạn (đặt phòng)
   SQL Server 2019+ · Người thực hiện: Trần Hoàng Anh · Bản nháp v0.1
   Quy ước: tên tiếng Việt không dấu, viết kiểu PascalCase; thời gian lưu UTC (datetime2);
            xoá mềm bằng cột DaXoa; trạng thái dùng CHECK thay cho bảng tra cứu.
   Chạy 1 lần trên cơ sở dữ liệu mới.
   ===================================================================== */
IF DB_ID(N'QuanLyKhachSan') IS NULL CREATE DATABASE QuanLyKhachSan;
GO
USE QuanLyKhachSan;
GO

/* ---------- 1. TÀI KHOẢN & PHÂN QUYỀN ---------- */
CREATE TABLE dbo.VaiTro (
    Id                  tinyint        NOT NULL CONSTRAINT PK_VaiTro PRIMARY KEY,
    Ten                 nvarchar(50)   NOT NULL CONSTRAINT UQ_VaiTro_Ten UNIQUE,
    MoTa                nvarchar(200)  NULL
);

CREATE TABLE dbo.NguoiDung (
    Id                  int IDENTITY(1,1) NOT NULL CONSTRAINT PK_NguoiDung PRIMARY KEY,
    VaiTroId            tinyint        NOT NULL CONSTRAINT FK_NguoiDung_VaiTro REFERENCES dbo.VaiTro(Id),
    Email               nvarchar(256)  NOT NULL,
    MatKhauBam          nvarchar(255)  NOT NULL,
    HoTen               nvarchar(150)  NOT NULL,
    SoDienThoai         varchar(20)    NULL,
    DangHoatDong        bit            NOT NULL CONSTRAINT DF_NguoiDung_DangHoatDong DEFAULT 1,
    DaXoa               bit            NOT NULL CONSTRAINT DF_NguoiDung_DaXoa DEFAULT 0,
    TaoLucUtc           datetime2(0)   NOT NULL CONSTRAINT DF_NguoiDung_TaoLuc DEFAULT SYSUTCDATETIME(),
    CapNhatLucUtc       datetime2(0)   NULL
);
CREATE UNIQUE INDEX UX_NguoiDung_Email ON dbo.NguoiDung(Email) WHERE DaXoa = 0;

/* Mã làm mới phiên đăng nhập (chỉ lưu bản băm, không lưu mã thô) và mã đặt lại mật khẩu */
CREATE TABLE dbo.MaXacThuc (
    Id                  bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_MaXacThuc PRIMARY KEY,
    NguoiDungId         int           NOT NULL CONSTRAINT FK_MaXacThuc_NguoiDung REFERENCES dbo.NguoiDung(Id),
    LoaiMa              varchar(20)   NOT NULL CONSTRAINT CK_MaXacThuc_Loai CHECK (LoaiMa IN ('LamMoi','DatLaiMatKhau')),
    MaBam               varchar(128)  NOT NULL,
    HetHanLucUtc        datetime2(0)  NOT NULL,
    ThuHoiLucUtc        datetime2(0)  NULL,
    DaDungLucUtc        datetime2(0)  NULL,
    MaThayTheId         bigint        NULL,
    TaoLucUtc           datetime2(0)  NOT NULL CONSTRAINT DF_MaXacThuc_TaoLuc DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_MaXacThuc_NguoiDung ON dbo.MaXacThuc(NguoiDungId, LoaiMa);
CREATE UNIQUE INDEX UX_MaXacThuc_MaBam ON dbo.MaXacThuc(MaBam);

CREATE TABLE dbo.ThongBao (
    Id                  bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_ThongBao PRIMARY KEY,
    NguoiDungId         int            NOT NULL CONSTRAINT FK_ThongBao_NguoiDung REFERENCES dbo.NguoiDung(Id),
    Loai                varchar(50)    NOT NULL,
    TieuDe              nvarchar(200)  NOT NULL,
    NoiDung             nvarchar(1000) NULL,
    DaDoc               bit            NOT NULL CONSTRAINT DF_ThongBao_DaDoc DEFAULT 0,
    TaoLucUtc           datetime2(0)   NOT NULL CONSTRAINT DF_ThongBao_TaoLuc DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_ThongBao_NguoiDung ON dbo.ThongBao(NguoiDungId, DaDoc, TaoLucUtc DESC);

/* ---------- 2. KHÁCH & KÊNH ĐẶT ---------- */
CREATE TABLE dbo.KenhDatPhong (
    Id                  tinyint       NOT NULL CONSTRAINT PK_KenhDatPhong PRIMARY KEY,
    Ma                  varchar(30)   NOT NULL CONSTRAINT UQ_KenhDatPhong_Ma UNIQUE,
    Ten                 nvarchar(100) NOT NULL,
    DangHoatDong        bit           NOT NULL CONSTRAINT DF_KenhDatPhong_DangHoatDong DEFAULT 1
);

CREATE TABLE dbo.KhachHang (
    Id                  int IDENTITY(1,1) NOT NULL CONSTRAINT PK_KhachHang PRIMARY KEY,
    NguoiDungId         int            NULL CONSTRAINT FK_KhachHang_NguoiDung REFERENCES dbo.NguoiDung(Id),
    HoTen               nvarchar(150)  NOT NULL,
    Email               nvarchar(256)  NULL,
    SoDienThoai         varchar(20)    NULL,
    LoaiGiayTo          varchar(20)    NULL,
    SoGiayTo            varchar(30)    NULL,
    QuocTich            nvarchar(60)   NULL,
    DiaChi              nvarchar(300)  NULL,
    DaXoa               bit            NOT NULL CONSTRAINT DF_KhachHang_DaXoa DEFAULT 0,
    TaoLucUtc           datetime2(0)   NOT NULL CONSTRAINT DF_KhachHang_TaoLuc DEFAULT SYSUTCDATETIME(),
    CapNhatLucUtc       datetime2(0)   NULL
);
CREATE INDEX IX_KhachHang_Ten  ON dbo.KhachHang(HoTen);
CREATE INDEX IX_KhachHang_SoDienThoai ON dbo.KhachHang(SoDienThoai);
CREATE INDEX IX_KhachHang_NguoiDung  ON dbo.KhachHang(NguoiDungId) WHERE NguoiDungId IS NOT NULL;

/* ---------- 3. PHÒNG & BẢNG GIÁ ---------- */
CREATE TABLE dbo.LoaiPhong (
    Id                  int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LoaiPhong PRIMARY KEY,
    Ten                 nvarchar(100)  NOT NULL,
    MoTa                nvarchar(500)  NULL,
    SoNguoiLonToiDa     tinyint        NOT NULL CONSTRAINT DF_LoaiPhong_NguoiLon DEFAULT 2,
    SoTreEmToiDa        tinyint        NOT NULL CONSTRAINT DF_LoaiPhong_TreEm DEFAULT 0,
    GiaCoBan            decimal(18,2)  NOT NULL CONSTRAINT CK_LoaiPhong_Gia CHECK (GiaCoBan >= 0),
    TienNghi            nvarchar(500)  NULL,
    DaXoa               bit            NOT NULL CONSTRAINT DF_LoaiPhong_DaXoa DEFAULT 0,
    TaoLucUtc           datetime2(0)   NOT NULL CONSTRAINT DF_LoaiPhong_TaoLuc DEFAULT SYSUTCDATETIME(),
    CapNhatLucUtc       datetime2(0)   NULL
);
CREATE UNIQUE INDEX UX_LoaiPhong_Ten ON dbo.LoaiPhong(Ten) WHERE DaXoa = 0;

CREATE TABLE dbo.Phong (
    Id                  int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Phong PRIMARY KEY,
    LoaiPhongId         int            NOT NULL CONSTRAINT FK_Phong_LoaiPhong REFERENCES dbo.LoaiPhong(Id),
    SoPhong             varchar(10)    NOT NULL,
    Tang                tinyint        NOT NULL,
    TrangThai           varchar(20)    NOT NULL CONSTRAINT DF_Phong_TrangThai DEFAULT 'Trong'
                 CONSTRAINT CK_Phong_TrangThai CHECK (TrangThai IN ('Trong','DangO','DangDon','BaoTri')),
    GhiChu              nvarchar(300)  NULL,
    DaXoa               bit            NOT NULL CONSTRAINT DF_Phong_DaXoa DEFAULT 0,
    TaoLucUtc           datetime2(0)   NOT NULL CONSTRAINT DF_Phong_TaoLuc DEFAULT SYSUTCDATETIME(),
    CapNhatLucUtc       datetime2(0)   NULL,
    PhienBanDong        rowversion     NOT NULL
);
CREATE UNIQUE INDEX UX_Phong_So ON dbo.Phong(SoPhong) WHERE DaXoa = 0;
CREATE INDEX IX_Phong_LoaiTrangThai ON dbo.Phong(LoaiPhongId, TrangThai) WHERE DaXoa = 0;

/* Giá: theo đêm hoặc theo giờ; theo thứ trong tuần và/hoặc theo mùa (NgayBatDau–NgayKetThuc).
   Ưu tiên (BR-03): mùa có DoUuTien cao nhất -> thứ trong tuần -> giá cơ sở của loại phòng. */
CREATE TABLE dbo.BangGia (
    Id                  int IDENTITY(1,1) NOT NULL CONSTRAINT PK_BangGia PRIMARY KEY,
    LoaiPhongId         int            NOT NULL CONSTRAINT FK_BangGia_LoaiPhong REFERENCES dbo.LoaiPhong(Id),
    Ten                 nvarchar(100)  NOT NULL,
    KieuGia             varchar(10)    NOT NULL CONSTRAINT CK_BangGia_Loai CHECK (KieuGia IN ('TheoDem','TheoGio')),
    ThuTrongTuan        tinyint        NULL CONSTRAINT CK_BangGia_Thu CHECK (ThuTrongTuan BETWEEN 1 AND 7), -- 1=Thứ Hai ... 7=Chủ nhật; NULL = mọi ngày
    NgayBatDau          date           NULL,
    NgayKetThuc         date           NULL,
    DoUuTien            int            NOT NULL CONSTRAINT DF_BangGia_DoUuTien DEFAULT 0,
    Gia                 decimal(18,2)  NOT NULL CONSTRAINT CK_BangGia_Gia CHECK (Gia >= 0),  -- giá đêm, hoặc giá giờ đầu
    GiaGioThem          decimal(18,2)  NULL,                                                   -- giá mỗi giờ tiếp theo (KieuGia = TheoGio)
    PhienBan            int            NOT NULL CONSTRAINT DF_BangGia_PhienBan DEFAULT 1,
    DangHoatDong        bit            NOT NULL CONSTRAINT DF_BangGia_DangHoatDong DEFAULT 1,
    DaXoa               bit            NOT NULL CONSTRAINT DF_BangGia_DaXoa DEFAULT 0,
    TaoLucUtc           datetime2(0)   NOT NULL CONSTRAINT DF_BangGia_TaoLuc DEFAULT SYSUTCDATETIME(),
    CapNhatLucUtc       datetime2(0)   NULL,
    CONSTRAINT CK_BangGia_Ngay CHECK (NgayBatDau IS NULL OR NgayKetThuc IS NULL OR NgayKetThuc >= NgayBatDau)
);
CREATE INDEX IX_BangGia_TraCuu ON dbo.BangGia(LoaiPhongId, KieuGia, NgayBatDau, NgayKetThuc) WHERE DaXoa = 0 AND DangHoatDong = 1;

CREATE TABLE dbo.LichSuBangGia (          -- lưu các phiên bản của dữ liệu nhạy cảm (bảng giá)
    Id                  bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_LichSuBangGia PRIMARY KEY,
    BangGiaId           int            NOT NULL CONSTRAINT FK_LichSuBangGia_BangGia REFERENCES dbo.BangGia(Id),
    PhienBan            int            NOT NULL,
    DuLieuJson          nvarchar(max)  NOT NULL,
    NguoiSua            int            NULL,
    SuaLucUtc           datetime2(0)   NOT NULL CONSTRAINT DF_LichSuBangGia_ThoiDiem DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_LichSuBangGia UNIQUE (BangGiaId, PhienBan)
);

/* ---------- 4. ĐẶT PHÒNG ---------- */
CREATE TABLE dbo.DatPhong (
    Id                  int IDENTITY(1,1) NOT NULL CONSTRAINT PK_DatPhong PRIMARY KEY,
    Ma                  varchar(20)    NOT NULL CONSTRAINT UQ_DatPhong_Ma UNIQUE,
    KhachHangId         int            NOT NULL CONSTRAINT FK_DatPhong_KhachHang REFERENCES dbo.KhachHang(Id),
    KenhId              tinyint        NOT NULL CONSTRAINT FK_DatPhong_KenhDatPhong REFERENCES dbo.KenhDatPhong(Id),
    TrangThai           varchar(20)    NOT NULL CONSTRAINT DF_DatPhong_TrangThai DEFAULT 'ChoXuLy'
                   CONSTRAINT CK_DatPhong_TrangThai CHECK (TrangThai IN ('ChoXuLy','DaXacNhan','DaNhanPhong','DaTraPhong','DaHuy','KhongDen')),
    KieuDat             varchar(10)    NOT NULL CONSTRAINT DF_DatPhong_Loai DEFAULT 'TheoDem'
                   CONSTRAINT CK_DatPhong_Loai CHECK (KieuDat IN ('TheoDem','TheoGio')),
    NgayNhanPhong       datetime2(0)   NOT NULL,   -- dự kiến đến
    NgayTraPhong        datetime2(0)   NOT NULL,   -- dự kiến đi
    SoNguoiLon          tinyint        NOT NULL CONSTRAINT DF_DatPhong_NguoiLon DEFAULT 1,
    SoTreEm             tinyint        NOT NULL CONSTRAINT DF_DatPhong_TreEm DEFAULT 0,
    TienCoc             decimal(18,2)  NOT NULL CONSTRAINT DF_DatPhong_TienCoc DEFAULT 0,
    TongTamTinh         decimal(18,2)  NOT NULL CONSTRAINT DF_DatPhong_Tong DEFAULT 0,  -- chốt giá lúc đặt (BR-04)
    LyDoHuy             nvarchar(300)  NULL,
    PhiHuy              decimal(18,2)  NULL,
    GhiChu              nvarchar(500)  NULL,
    KhoaChongTrung      varchar(64)    NULL,
    NguoiTao            int            NULL CONSTRAINT FK_DatPhong_NguoiTao REFERENCES dbo.NguoiDung(Id),
    TaoLucUtc           datetime2(0)   NOT NULL CONSTRAINT DF_DatPhong_TaoLuc DEFAULT SYSUTCDATETIME(),
    CapNhatLucUtc       datetime2(0)   NULL,
    DaXoa               bit            NOT NULL CONSTRAINT DF_DatPhong_DaXoa DEFAULT 0,
    PhienBanDong        rowversion     NOT NULL,
    CONSTRAINT CK_DatPhong_Ngay CHECK (NgayTraPhong > NgayNhanPhong)
);
CREATE UNIQUE INDEX UX_DatPhong_ChongTrung ON dbo.DatPhong(KhoaChongTrung) WHERE KhoaChongTrung IS NOT NULL;
CREATE INDEX IX_DatPhong_TrangThaiNgay ON dbo.DatPhong(TrangThai, NgayNhanPhong);
CREATE INDEX IX_DatPhong_KhachHang      ON dbo.DatPhong(KhachHangId);
CREATE INDEX IX_DatPhong_Kenh    ON dbo.DatPhong(KenhId, TaoLucUtc);

/* Mỗi dòng = một phòng (hoặc một loại phòng chưa gán số phòng) trong một khoảng thời gian.
   Chuyển phòng = đóng dòng cũ (DangHoatDong = 0, DenNgay = lúc chuyển) và thêm dòng mới. */
CREATE TABLE dbo.ChiTietDatPhong (
    Id                  int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ChiTietDatPhong PRIMARY KEY,
    DatPhongId          int          NOT NULL CONSTRAINT FK_ChiTietDatPhong_DatPhong REFERENCES dbo.DatPhong(Id),
    LoaiPhongId         int          NOT NULL CONSTRAINT FK_ChiTietDatPhong_LoaiPhong REFERENCES dbo.LoaiPhong(Id),
    PhongId             int          NULL     CONSTRAINT FK_ChiTietDatPhong_Phong REFERENCES dbo.Phong(Id),  -- NULL đến khi gán phòng
    TuNgay              datetime2(0) NOT NULL,
    DenNgay             datetime2(0) NOT NULL,
    DangHoatDong        bit          NOT NULL CONSTRAINT DF_ChiTietDatPhong_DangHoatDong DEFAULT 1,
    TaoLucUtc           datetime2(0) NOT NULL CONSTRAINT DF_ChiTietDatPhong_TaoLuc DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CK_ChiTietDatPhong_Ngay CHECK (DenNgay > TuNgay)
);
CREATE INDEX IX_ChiTietDatPhong_Phong        ON dbo.ChiTietDatPhong(PhongId, TuNgay, DenNgay) WHERE DangHoatDong = 1 AND PhongId IS NOT NULL;
CREATE INDEX IX_ChiTietDatPhong_LoaiNgay   ON dbo.ChiTietDatPhong(LoaiPhongId, TuNgay, DenNgay) WHERE DangHoatDong = 1;
CREATE INDEX IX_ChiTietDatPhong_DatPhong ON dbo.ChiTietDatPhong(DatPhongId);
GO

/* Chốt chặn cuối chống đặt trùng phòng (BR-01/BR-02). Ứng dụng vẫn phải khoá trước bằng
   sp_getapplock / UPDLOCK trong giao dịch để người dùng nhận lỗi sớm và dễ hiểu. */
CREATE TRIGGER dbo.TR_ChiTietDatPhong_ChongTrung ON dbo.ChiTietDatPhong
AFTER INSERT, UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM inserted i
        JOIN dbo.ChiTietDatPhong r ON r.PhongId = i.PhongId AND r.Id <> i.Id AND r.DangHoatDong = 1
        WHERE i.PhongId IS NOT NULL AND i.DangHoatDong = 1
          AND i.TuNgay < r.DenNgay AND r.TuNgay < i.DenNgay)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50001, N'Phòng đã có đặt phòng khác trong khoảng thời gian này (đặt trùng phòng).', 1;
    END
END;
GO

/* ---------- 5. DỊCH VỤ, PHIẾU TÍNH TIỀN, HOÁ ĐƠN, THANH TOÁN ---------- */
CREATE TABLE dbo.DichVu (
    Id                  int IDENTITY(1,1) NOT NULL CONSTRAINT PK_DichVu PRIMARY KEY,
    Ma                  varchar(30)    NOT NULL,
    Ten                 nvarchar(150)  NOT NULL,
    NhomDichVu          varchar(20)    NOT NULL CONSTRAINT CK_DichVu_Nhom CHECK (NhomDichVu IN ('Minibar','DichVu','PhuThu')),
    DonGia              decimal(18,2)  NOT NULL CONSTRAINT CK_DichVu_Gia CHECK (DonGia >= 0),
    ThueSuat            decimal(5,2)   NOT NULL CONSTRAINT DF_DichVu_Thue DEFAULT 10,
    DangHoatDong        bit            NOT NULL CONSTRAINT DF_DichVu_DangHoatDong DEFAULT 1,
    DaXoa               bit            NOT NULL CONSTRAINT DF_DichVu_DaXoa DEFAULT 0,
    TaoLucUtc           datetime2(0)   NOT NULL CONSTRAINT DF_DichVu_TaoLuc DEFAULT SYSUTCDATETIME()
);
CREATE UNIQUE INDEX UX_DichVu_Ma ON dbo.DichVu(Ma) WHERE DaXoa = 0;

/* Phiếu tính tiền mở khi tạo đặt phòng (để nhận tiền cọc), đóng khi trả phòng. */
CREATE TABLE dbo.PhieuTinhTien (
    Id                  int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PhieuTinhTien PRIMARY KEY,
    DatPhongId          int           NOT NULL CONSTRAINT FK_PhieuTinhTien_DatPhong REFERENCES dbo.DatPhong(Id),
    TrangThai           varchar(10)   NOT NULL CONSTRAINT DF_PhieuTinhTien_TrangThai DEFAULT 'DangMo'
                  CONSTRAINT CK_PhieuTinhTien_TrangThai CHECK (TrangThai IN ('DangMo','DaDong')),
    MoLucUtc            datetime2(0)  NOT NULL CONSTRAINT DF_PhieuTinhTien_MoLuc DEFAULT SYSUTCDATETIME(),
    DongLucUtc          datetime2(0)  NULL,
    GhiChu              nvarchar(300) NULL,
    PhienBanDong        rowversion    NOT NULL,
    CONSTRAINT UQ_PhieuTinhTien_DatPhong UNIQUE (DatPhongId)
);

CREATE TABLE dbo.ChiTietPhieu (
    Id                  int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ChiTietPhieu PRIMARY KEY,
    PhieuId             int           NOT NULL CONSTRAINT FK_ChiTietPhieu_PhieuTinhTien REFERENCES dbo.PhieuTinhTien(Id),
    ChiTietDatPhongId   int           NULL CONSTRAINT FK_ChiTietPhieu_ChiTietDatPhong REFERENCES dbo.ChiTietDatPhong(Id),
    DichVuId            int           NULL CONSTRAINT FK_ChiTietPhieu_DichVu REFERENCES dbo.DichVu(Id),
    LoaiKhoan           varchar(15)   NOT NULL CONSTRAINT CK_ChiTietPhieu_Loai CHECK (LoaiKhoan IN ('TienPhong','Minibar','DichVu','PhuThu','GiamGia')),
    MoTa                nvarchar(300) NOT NULL,
    NgaySuDung          date          NOT NULL,
    SoLuong             decimal(10,2) NOT NULL CONSTRAINT CK_ChiTietPhieu_SoLuong CHECK (SoLuong > 0),
    DonGia              decimal(18,2) NOT NULL,      -- chốt đơn giá tại thời điểm ghi
    ThueSuat            decimal(5,2)  NOT NULL CONSTRAINT DF_ChiTietPhieu_Thue DEFAULT 0,
    ThanhTien           AS CAST(ROUND(SoLuong * DonGia, 2) AS decimal(18,2)) PERSISTED,
    NguoiTao            int           NULL CONSTRAINT FK_ChiTietPhieu_NguoiTao REFERENCES dbo.NguoiDung(Id),
    TaoLucUtc           datetime2(0)  NOT NULL CONSTRAINT DF_ChiTietPhieu_TaoLuc DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_ChiTietPhieu_Phieu ON dbo.ChiTietPhieu(PhieuId, NgaySuDung);

CREATE TABLE dbo.HoaDon (
    Id                  int IDENTITY(1,1) NOT NULL CONSTRAINT PK_HoaDon PRIMARY KEY,
    PhieuId             int           NOT NULL CONSTRAINT FK_HoaDon_PhieuTinhTien REFERENCES dbo.PhieuTinhTien(Id),
    ThayTheHoaDonId     int           NULL CONSTRAINT FK_HoaDon_ThayThe REFERENCES dbo.HoaDon(Id),
    SoHoaDon            varchar(30)   NOT NULL CONSTRAINT UQ_HoaDon_So UNIQUE,
    NgayLap             date          NOT NULL,
    TenNguoiMua         nvarchar(200) NOT NULL,
    MaSoThue            varchar(20)   NULL,
    DiaChiNguoiMua      nvarchar(300) NULL,
    TienTruocThue       decimal(18,2) NOT NULL,
    ThueSuatVat         decimal(5,2)  NOT NULL,
    TienVat             decimal(18,2) NOT NULL,
    TongTien            decimal(18,2) NOT NULL,
    TrangThai           varchar(10)   NOT NULL CONSTRAINT DF_HoaDon_TrangThai DEFAULT 'DaPhatHanh'
                      CONSTRAINT CK_HoaDon_TrangThai CHECK (TrangThai IN ('DaPhatHanh','DaHuy')),
    PhienBan            int           NOT NULL CONSTRAINT DF_HoaDon_PhienBan DEFAULT 1,
    NguoiLap            int           NULL CONSTRAINT FK_HoaDon_NguoiLap REFERENCES dbo.NguoiDung(Id),
    TaoLucUtc           datetime2(0)  NOT NULL CONSTRAINT DF_HoaDon_TaoLuc DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_HoaDon_Phieu ON dbo.HoaDon(PhieuId);
CREATE INDEX IX_HoaDon_Ngay  ON dbo.HoaDon(NgayLap);

CREATE TABLE dbo.ThanhToan (
    Id                  int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ThanhToan PRIMARY KEY,
    PhieuId             int           NOT NULL CONSTRAINT FK_ThanhToan_PhieuTinhTien REFERENCES dbo.PhieuTinhTien(Id),
    HoaDonId            int           NULL CONSTRAINT FK_ThanhToan_HoaDon REFERENCES dbo.HoaDon(Id),
    PhuongThuc          varchar(20)   NOT NULL CONSTRAINT CK_ThanhToan_PhuongThuc CHECK (PhuongThuc IN ('TienMat','The','ChuyenKhoan')),
    LoaiThanhToan       varchar(10)   NOT NULL CONSTRAINT CK_ThanhToan_Loai CHECK (LoaiThanhToan IN ('DatCoc','ThanhToan','HoanTien')),
    SoTien              decimal(18,2) NOT NULL CONSTRAINT CK_ThanhToan_SoTien CHECK (SoTien > 0),
    ThanhToanLucUtc     datetime2(0)  NOT NULL CONSTRAINT DF_ThanhToan_ThanhToanLuc DEFAULT SYSUTCDATETIME(),
    MaThamChieu         nvarchar(100) NULL,
    KhoaChongTrung      varchar(64)   NULL,
    NguoiThu            int           NULL CONSTRAINT FK_ThanhToan_NguoiThu REFERENCES dbo.NguoiDung(Id)
);
CREATE INDEX IX_ThanhToan_Phieu ON dbo.ThanhToan(PhieuId);
CREATE UNIQUE INDEX UX_ThanhToan_ChongTrung ON dbo.ThanhToan(KhoaChongTrung) WHERE KhoaChongTrung IS NOT NULL;

/* Số hoá đơn liên tục, an toàn khi hoàn tác giao dịch (khác SEQUENCE có thể bỏ số) – BR-08 */
CREATE TABLE dbo.BoDemHoaDon (
    [Nam]               int NOT NULL CONSTRAINT PK_BoDemHoaDon PRIMARY KEY,
    SoCuoi              int NOT NULL
);
GO
CREATE PROCEDURE dbo.usp_CapSoHoaDon @Nam int, @SoHoaDon varchar(30) OUTPUT AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @so int;
    UPDATE dbo.BoDemHoaDon WITH (UPDLOCK, HOLDLOCK) SET @so = SoCuoi = SoCuoi + 1 WHERE [Nam] = @Nam;
    IF @@ROWCOUNT = 0
    BEGIN
        INSERT dbo.BoDemHoaDon([Nam], SoCuoi) VALUES (@Nam, 1);
        SET @so = 1;
    END
    SET @SoHoaDon = 'HD' + CAST(@Nam AS varchar(4)) + RIGHT('000000' + CAST(@so AS varchar(10)), 6);
END;
GO

/* Tìm phòng trống trong khoảng [@TuNgay, @DenNgay) và (tuỳ chọn) theo loại phòng */
CREATE PROCEDURE dbo.usp_TimPhongTrong @TuNgay datetime2(0), @DenNgay datetime2(0), @LoaiPhongId int = NULL AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.Id, r.SoPhong, r.Tang, r.LoaiPhongId
    FROM dbo.Phong r
    WHERE r.DaXoa = 0 AND r.TrangThai <> 'BaoTri'
      AND (@LoaiPhongId IS NULL OR r.LoaiPhongId = @LoaiPhongId)
      AND NOT EXISTS (SELECT 1 FROM dbo.ChiTietDatPhong rr
                      WHERE rr.PhongId = r.Id AND rr.DangHoatDong = 1
                        AND rr.TuNgay < @DenNgay AND @TuNgay < rr.DenNgay);
END;
GO

/* ---------- 6. HỆ THỐNG: NHẬT KÝ, TÁC VỤ NỀN, CẤU HÌNH ---------- */
CREATE TABLE dbo.NhatKyThaoTac (      -- cố ý KHÔNG có khoá ngoại tới NguoiDung để nhật ký tồn tại độc lập
    Id                  bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_NhatKyThaoTac PRIMARY KEY,
    NguoiDungId         int            NULL,
    HanhDong            varchar(30)    NOT NULL,
    TenDoiTuong         varchar(60)    NOT NULL,
    DoiTuongId          varchar(64)    NOT NULL,
    GiaTriCu            nvarchar(max)  NULL,
    GiaTriMoi           nvarchar(max)  NULL,
    DiaChiIp            varchar(45)    NULL,
    MaTheoVet           varchar(64)    NULL,
    XayRaLucUtc         datetime2(0)   NOT NULL CONSTRAINT DF_NhatKyThaoTac_ThoiDiem DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_NhatKyThaoTac_DoiTuong ON dbo.NhatKyThaoTac(TenDoiTuong, DoiTuongId);
CREATE INDEX IX_NhatKyThaoTac_ThoiGian   ON dbo.NhatKyThaoTac(XayRaLucUtc DESC);

CREATE TABLE dbo.TacVuNen (
    Id                  bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_TacVuNen PRIMARY KEY,
    LoaiTacVu           varchar(50)    NOT NULL,
    ThamSoJson          nvarchar(max)  NULL,
    TrangThai           varchar(15)    NOT NULL CONSTRAINT DF_TacVuNen_TrangThai DEFAULT 'ChoXuLy'
                 CONSTRAINT CK_TacVuNen_TrangThai CHECK (TrangThai IN ('ChoXuLy','DangChay','ThanhCong','ThatBai')),
    SoLanThu            tinyint        NOT NULL CONSTRAINT DF_TacVuNen_SoLanThu DEFAULT 0,
    SoLanThuToiDa       tinyint        NOT NULL CONSTRAINT DF_TacVuNen_ToiDa DEFAULT 3,
    ChaySauLucUtc       datetime2(0)   NOT NULL CONSTRAINT DF_TacVuNen_ChaySau DEFAULT SYSUTCDATETIME(),
    KhoaLucUtc          datetime2(0)   NULL,
    LoiGanNhat          nvarchar(1000) NULL,
    TaoLucUtc           datetime2(0)   NOT NULL CONSTRAINT DF_TacVuNen_TaoLuc DEFAULT SYSUTCDATETIME(),
    HoanThanhLucUtc     datetime2(0) NULL
);
CREATE INDEX IX_TacVuNen_ChoXuLy ON dbo.TacVuNen(ChaySauLucUtc) WHERE TrangThai = 'ChoXuLy';

CREATE TABLE dbo.CauHinhHeThong (
    KhoaCauHinh         varchar(60)    NOT NULL CONSTRAINT PK_CauHinhHeThong PRIMARY KEY,
    GiaTri              nvarchar(200)  NOT NULL,
    MoTa                nvarchar(300)  NULL
);
GO

/* ---------- 7. DỮ LIỆU THAM CHIẾU BAN ĐẦU (seed ≥ 2.000 bản ghi làm ở công việc 1.1) ---------- */
INSERT dbo.VaiTro(Id, Ten, MoTa) VALUES
 (1, N'QuanTri',      N'Quản trị hệ thống'),
 (2, N'LeTan',  N'Lễ tân'),
 (3, N'KeToan', N'Kế toán'),
 (4, N'KhachHang',      N'Khách đặt phòng');

INSERT dbo.KenhDatPhong(Id, Ma, Ten) VALUES
 (1, 'TRUC_TIEP',  N'Trực tiếp tại quầy'),
 (2, 'DIEN_THOAI',   N'Điện thoại'),
 (3, 'VANG_LAI',  N'Khách vãng lai'),
 (4, 'TRANG_WEB', N'Website khách sạn'),
 (5, 'DAI_LY',     N'Đại lý trực tuyến (mô phỏng)');

INSERT dbo.CauHinhHeThong(KhoaCauHinh, GiaTri, MoTa) VALUES
 ('Vat.ThueSuat',               N'10',    N'Thuế suất VAT mặc định (%) – kiểm tra lại quy định hiện hành'),
 ('LuuTru.GioNhanPhong',       N'14:00', N'Giờ nhận phòng tiêu chuẩn'),
 ('LuuTru.GioTraPhong',      N'12:00', N'Giờ trả phòng tiêu chuẩn'),
 ('Gia.TranTheoGioBangMotDem',  N'true',  N'Tiền theo giờ không vượt giá một đêm (BR-05)'),
 ('Huy.MienPhiTruocSoGio', N'48',    N'Huỷ miễn phí trước giờ nhận phòng bao nhiêu giờ'),
 ('Huy.PhanTramPhi',      N'100',   N'Phí huỷ (% tiền phòng đêm đầu) khi huỷ muộn'),
 ('KhongDen.SauSoGio',      N'6',     N'Quá giờ nhận phòng bao nhiêu giờ thì đánh dấu khách không đến');
GO
