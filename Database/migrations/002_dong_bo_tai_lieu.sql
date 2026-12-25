/* Migration 002 – chạy sau QuanLyKhachSan.sql; chạy lại nhiều lần không sao */
USE QuanLyKhachSan;
GO
SET QUOTED_IDENTIFIER ON;
GO
/* Một phiếu tính tiền chỉ có một hoá đơn còn hiệu lực (BR-08) */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_HoaDon_PhieuHieuLuc')
    CREATE UNIQUE INDEX UX_HoaDon_PhieuHieuLuc ON dbo.HoaDon(PhieuId) WHERE TrangThai = 'DaPhatHanh';
GO
/* Mức phụ thu (BR-10) – giá trị mẫu để demo */
IF NOT EXISTS (SELECT 1 FROM dbo.CauHinhHeThong WHERE KhoaCauHinh = 'PhuThu.TraMuonMoiGio')
    INSERT dbo.CauHinhHeThong VALUES ('PhuThu.TraMuonMoiGio', N'100000', N'Phụ thu trả phòng muộn, mỗi giờ (VND)');
IF NOT EXISTS (SELECT 1 FROM dbo.CauHinhHeThong WHERE KhoaCauHinh = 'PhuThu.ThemNguoiMoiDem')
    INSERT dbo.CauHinhHeThong VALUES ('PhuThu.ThemNguoiMoiDem', N'150000', N'Phụ thu thêm người, mỗi đêm (VND)');
GO
