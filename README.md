# HotelSystem – Quản lý khách sạn (đặt phòng)

Công nghệ: .NET 8, SQL Server, Dapper, YARP, Redis, AngularJS, xUnit, Docker Compose

## Cấu trúc
| Thư mục | Vai trò | Tham chiếu |
|---|---|---|
| Model | Entity, DTO | – |
| BLL | Nghiệp vụ, interface repository | Model |
| DAL | Dapper, repository | BLL, Model |
| API | Controller | BLL, DAL |
| Gateway | YARP, rate limit, CORS | – |
| Tests | Unit test, integration test | |
| Database | Script SQL | |

## Chạy
1. Chạy `Database/QuanLyKhachSan.sql` trên SQL Server.
2. Chạy đồng thời API (cổng 5100) và Gateway (cổng 5000), profile `http`.
3. Mở http://localhost:5000/api/ping

## Quy ước nhánh
`main` ← `develop` ← `feature/<mã-task>-<mô-tả>`
Commit: `feat:`, `fix:`, `test:`, `docs:`, `chore:`
Không commit mật khẩu, JWT key, chuỗi kết nối có mật khẩu.
