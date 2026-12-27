-- Chi dung khi phat trien: nang tai khoan admin@hotel.local (da dang ky qua API) thanh QuanTri
USE QuanLyKhachSan;
UPDATE dbo.NguoiDung SET VaiTroId = 1, CapNhatLucUtc = SYSUTCDATETIME()
WHERE Email = N'admin@hotel.local' AND DaXoa = 0;
SELECT Email, VaiTroId FROM dbo.NguoiDung WHERE Email = N'admin@hotel.local';
