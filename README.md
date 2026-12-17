# Sports Field Booking System (PRN232)

Hệ thống đặt sân thể thao — **ASP.NET Core 8 RESTful Web API + OData v8 + JWT Bearer + JS Client**, kiến trúc phân tầng sạch trên SQL Server.

## Cấu trúc solution

```text
SportsFieldBooking.sln
├── SportsFieldBooking.DataAccess   → Entities, DbContext, Repository + Unit of Work
├── SportsFieldBooking.Business     → 14 Services nghiệp vụ + Design Patterns (Strategy, Factory, Singleton)
├── SportsFieldBooking.API          → RESTful Web API, OData (/odata), JWT Bearer, JSON/XML, Swagger, CORS
└── SportsFieldBooking.Client       → Frontend HTML/CSS/JS gọi API (Bootstrap 5 + VietQR TPBank)
Database/SportsFieldBookingDB.sql   → Script tạo DB + seed data (DB-First)
```

## Cách chạy (Visual Studio 2022)

1. **Tạo database**: mở SSMS → chạy file `Database/SportsFieldBookingDB.sql`.
2. **Kiểm tra connection string** trong `SportsFieldBooking.API/appsettings.json` (mặc định `.\SQLEXPRESS`, Windows Authentication).
3. Mở `SportsFieldBooking.sln` bằng Visual Studio → cấu hình **Multiple Startup Projects** chạy đồng thời:
   - `SportsFieldBooking.API` (Start) — Swagger tại `https://localhost:7100/swagger`
   - `SportsFieldBooking.Client` (Start) — Giao diện web người dùng
4. Nhấn **F5** để chạy.

## Tài khoản demo (mật khẩu: `123456`)

| Vai trò | Email | Ghi chú |
|---|---|---|
| Admin | `admin@sfb.com` | Đăng nhập tại tab **Quản trị** — duyệt bảo trì, quản lý user/ví/điểm, khuyến mãi & ngày vàng hệ thống |
| Owner (chủ sân) | `owner@sfb.com` | Quản lý 4 sân mẫu, bảng giá & khung giờ, duyệt chuyển khoản VietQR, đặt hộ khách, khuyến mãi, bảo trì |
| Owner 2 | `staff@sfb.com` | Chủ sân thứ hai (chưa có sân) — dùng test phân quyền theo chủ sân |
| Customer | `customer@sfb.com` | Ví có sẵn 500.000đ để demo |

Mã giảm giá mẫu: `SUMMER26` (-20%), `NEWBIE10` (-10%), `OWNER15` (-15%).

## Các chức năng chính trên `SportsFieldBooking.Client`

- **Tìm kiếm & Chi tiết sân** (`index.html`, `field-detail.html`): Lọc theo từ khóa, loại sân, tỉnh/TP, giá, đánh giá hoặc lọc bằng OData; khung giờ đã đặt / đã qua tự động khóa và đổi màu xám nhạt.
- **Đăng nhập, Đăng ký & Quên mật khẩu OTP** (`login.html`): JWT Bearer, điền nhanh tài khoản demo, khôi phục mật khẩu 2 bước qua OTP.
- **Đặt sân & Thanh toán VietQR TPBank** (`my-bookings.html`): Chống trùng lịch 2 lớp (Transaction + Unique Filtered Index); chuyển khoản VietQR tự điền số tiền sau trừ điểm & nội dung `BOOKING <id>`, chờ chủ sân kiểm tra tiền về và duyệt (`Confirmed`).
- **Ví tiền ảo, Điểm thưởng & Hạng thành viên** (`wallet.html`): Nạp ví qua VietQR TPBank (khuyến mãi nạp ≥200k tặng 15k, ≥500k tặng 50k), đổi điểm lấy voucher gửi email, hạng Thường/Bạc/Vàng/Kim cương.
- **Hồ sơ cá nhân** (`profile.html`): Cập nhật thông tin liên hệ và tài khoản ngân hàng nhận hoàn tiền.
- **Bảng điều khiển Chủ sân** (`owner.html`): Thêm/Sửa/Xóa sân, quản lý bảng giá đa cấp & khung giờ, đặt hộ khách (walk-in), duyệt/từ chối chuyển khoản VietQR & tiền mặt, tạo/bật tắt/gửi email khuyến mãi, ngày vàng, yêu cầu bảo trì và báo cáo doanh thu.
- **Quản trị Hệ thống** (`admin.html`): Quản lý người dùng, khóa/mở tài khoản, điều chỉnh ví & điểm có lý do đối soát, duyệt bảo trì, tạo khuyến mãi & ngày vàng hệ thống, cấp/thu hồi Admin (SuperAdmin).
