# 🐾 PawCare

Website spa, grooming và cửa hàng thú cưng tại TP.HCM: đặt lịch theo giờ trống của từng groomer, báo giá trước khi đặt, mua sản phẩm trực tuyến.

**Đồ án Nhóm 4** · Học phần Phát triển ứng dụng TMĐT · GV: TS. Nguyễn Mạnh Tuấn

| | |
|---|---|
| 🌐 **Bản frontend (baseline, GitHub Pages)** | https://ngocdoan206.github.io/NHOM-4-PTUDTMDT-UEH/ |
| 🚀 **Bản ASP.NET Core MVC (Somee)** | _[cập nhật link sau khi triển khai]_ |
| 📦 **Mã nguồn** | https://github.com/ngocdoan206/NHOM-4-PTUDTMDT-UEH |
| 📋 **Công việc (Issues)** | https://github.com/ngocdoan206/NHOM-4-PTUDTMDT-UEH/issues |

## Mục lục
1. [Giới thiệu](#1-giới-thiệu)
2. [Khách hàng mục tiêu](#2-khách-hàng-mục-tiêu)
3. [Chức năng](#3-chức-năng)
4. [Công nghệ](#4-công-nghệ)
5. [Cấu trúc thư mục](#5-cấu-trúc-thư-mục)
6. [Chạy dự án](#6-chạy-dự-án)
7. [Tiến độ](#7-tiến-độ)
8. [Quy ước làm việc](#8-quy-ước-làm-việc)
9. [Thành viên và phân công](#9-thành-viên-và-phân-công)
10. [Tài liệu liên quan](#10-tài-liệu-liên-quan)

## 1. Giới thiệu

PawCare là website của một tiệm spa và grooming chó mèo tại TP.HCM. Khách xem giá dự kiến theo đặc điểm của bé, chọn groomer và giờ còn trống để đặt lịch, mua thức ăn và phụ kiện trực tuyến.

**Vấn đề.** Khảo sát 6 website spa thú cưng (chi tiết ở [docs/competitor-analytics.md](docs/competitor-analytics.md)) cho thấy: phần lớn đã có biểu mẫu đặt lịch nhưng khách vẫn phải chờ tiệm gọi điện xác nhận; ba website phân tích sâu đều chưa cho chọn groomer; bảng giá chủ yếu là bảng tĩnh, khách tự tra theo cân nặng. Phía tiệm, nếu lịch được ghi nhận thủ công thì dễ xếp trùng giờ.

**Giải pháp.**
- Đặt lịch theo giờ trống của từng groomer, giữ chỗ 10 phút từ lúc bấm đặt hàng, máy chủ chặn trùng lịch.
- Báo giá tự động theo loài, cân nặng và độ dài lông trước khi đặt.
- Cửa hàng trực tuyến: giá khuyến mãi, thanh tồn kho, voucher, phí giao hàng theo khu vực.
- Lịch hẹn và đơn sản phẩm dùng chung một quy trình đặt hàng, thanh toán (VNPay sandbox, trả tại tiệm, COD) và theo dõi đơn.
- Admin quản lý dịch vụ, sản phẩm, groomer, lịch hẹn, đơn hàng; Dashboard thống kê.
- Điểm sáng tạo: Lộ trình chăm sóc theo hồ sơ của bé.

## 2. Khách hàng mục tiêu

Chủ nuôi chó mèo tại TP.HCM, chủ yếu dưới 45 tuổi, mới nuôi hoặc ít kinh nghiệm, hiện đặt lịch qua tin nhắn hoặc hotline. Khách phụ là gia đình nuôi từ 2 thú trở lên.

## 3. Chức năng

26 chức năng (F01 đến F26) chia làm 3 đợt. Chi tiết và tiêu chí nghiệm thu: [docs/requirements.md](docs/requirements.md).

| Đợt | Chức năng |
|---|---|
| **1. Nền tảng đặt lịch và mua hàng** | F01 Đăng ký · F02 Đăng nhập/đăng xuất · F03 Hồ sơ bé · F04 Danh sách dịch vụ, sản phẩm · F05 Chi tiết · F06 Tìm kiếm và lọc · F07 Báo giá tự động · F08 Chọn giờ trống và giữ chỗ · F09 Giỏ hàng · F10 Đặt hàng · F11 Thanh toán trực tuyến · F12 Theo dõi và hủy đơn · F13 Quản lý dịch vụ, sản phẩm · F14 Quản lý groomer và lịch · F15 Quản lý đơn và lịch hẹn |
| **2. Hoàn thiện** | F16 Voucher · F17 Phí giao hàng · F18 Đánh giá · F19 Trang chủ · F20 Dashboard · F21 Phiếu kết quả grooming · F23 Yêu thích và đã xem gần đây |
| **3. Điểm sáng tạo** | F22 Lộ trình chăm sóc |
| **Bổ sung 13/12/2026** | F24 Lỡ hẹn, đặt cọc và hoàn cọc · F25 Trang nội dung · F26 Trợ lý PawCare |

> **Điều chỉnh ngày 30/11/2026:** F09 đổi từ "giỏ hàng gộp" sang "giỏ hàng sản phẩm"; lịch hẹn đi luồng đặt lịch riêng. Bổ sung F23 và các trường theo Quy định V2 (giá khuyến mãi, tồn kho, banner, nhóm danh mục, đối tượng voucher, trạng thái giao). Xem [biên bản họp](docs/meetings/2026-11-30.md).

## 4. Công nghệ

**Bản ASP.NET Core MVC (đồ án cuối kỳ)** — chi tiết ở [docs/architecture.md](docs/architecture.md)

| Phần | Công nghệ | Dùng để |
|---|---|---|
| Ứng dụng | C#, ASP.NET Core MVC (.NET 10) | Controller, Service, Razor View |
| Truy cập dữ liệu | Entity Framework Core 10 | Model, migration, truy vấn |
| Cơ sở dữ liệu | SQL Server: LocalDB (phát triển), Somee (triển khai) | Lưu dữ liệu, chống đặt trùng lịch |
| Đăng nhập, phân quyền | ASP.NET Core Identity | Tài khoản Chủ nuôi và Admin |
| Giao diện | Razor View, Bootstrap 5, CSS kế thừa từ bản frontend | Giao diện đáp ứng nhiều màn hình |
| Biểu đồ | Chart.js | Dashboard Admin |
| Thanh toán | VNPay sandbox, trả tại tiệm, COD | Thanh toán đơn |
| Môi trường | VS Code, GitHub Codespaces (`.devcontainer/`) | Thành viên không cài được .NET 10 làm qua trình duyệt |
| Quản lý mã nguồn | GitHub (Issues, Pull Request) | Phối hợp nhóm |

**Bản frontend (baseline, Buổi 2 và 3):** HTML5, CSS3, JavaScript thuần, `localStorage`, GitHub Pages. Phân tích ở Chương II báo cáo.

## 5. Cấu trúc thư mục

```
.
├── backend/
│   ├── PawCare.Web/
│   │   ├── Controllers/       Nhận yêu cầu, kiểm tra quyền và dữ liệu, gọi Service
│   │   ├── Models/            Các lớp dữ liệu (19+ bảng nghiệp vụ), chú thích tiếng Việt
│   │   ├── Data/              ApplicationDbContext, Migrations, SeedData
│   │   │   └── Seed/          Dữ liệu mẫu dạng JSON (sản phẩm, groomer, phụ thu, voucher, banner)
│   │   ├── Views/             Razor View
│   │   └── wwwroot/           CSS, ảnh kế thừa từ bản frontend
│   ├── db/deploy.sql          Script tạo CSDL trên Somee
│   └── PawCare.slnx
├── frontend/                  Bản giao diện tĩnh (baseline), đưa lên GitHub Pages
├── docs/                      Yêu cầu, kiến trúc, CSDL, nghiệp vụ, khảo sát, kiểm thử, biên bản họp
├── .devcontainer/             Cấu hình GitHub Codespaces (.NET 10)
├── .github/                   Workflow GitHub Pages, mẫu pull request
├── AGENTS.md                  Quy ước cho công cụ AI
├── AI_USAGE_LOG.md            Nhật ký sử dụng AI
└── README.md
```

## 6. Chạy dự án

### 6.1. Bản ASP.NET Core MVC trên máy (Windows, VS Code)

Cần: .NET 10 SDK, SQL Server Express LocalDB (đi kèm Visual Studio, hoặc cài riêng), extension C# Dev Kit.

```powershell
git clone https://github.com/ngocdoan206/NHOM-4-PTUDTMDT-UEH.git
cd NHOM-4-PTUDTMDT-UEH\backend\PawCare.Web

# Tài khoản Admin cho dữ liệu mẫu (lưu ngoài repo, không gửi mật khẩu vào nhóm chat)
dotnet user-secrets set "Seed:AdminEmail" "admin@pawcare.vn"
dotnet user-secrets set "Seed:AdminPassword" "<mật khẩu có chữ hoa, chữ thường, số, ký tự đặc biệt>"

dotnet tool install --global dotnet-ef   # chỉ cần lần đầu
dotnet ef database update                # tạo CSDL LocalDB
dotnet run                               # dữ liệu mẫu tự nạp khi khởi động
```
Mở đường link hiện trong terminal (ví dụ `http://localhost:5211`).

Cần làm lại dữ liệu mẫu từ đầu: `dotnet ef database drop -f` rồi `dotnet ef database update`.

### 6.2. Bằng GitHub Codespaces (máy không cài được .NET 10)

Trang repo → **Code → Codespaces → Create codespace on main**. Trong terminal của Codespace:
```bash
docker run --name pawcare-sql -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=PawDev#2026" -p 1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest
cd backend/PawCare.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=PawCareDev;User Id=sa;Password=PawDev#2026;TrustServerCertificate=True"
dotnet user-secrets set "Seed:AdminEmail" "admin@pawcare.vn"
dotnet user-secrets set "Seed:AdminPassword" "<tự đặt>"
dotnet ef database update
dotnet run
```
Lần sau mở lại đúng Codespace cũ, chạy `docker start pawcare-sql` trước `dotnet run`. Xong việc thì **Stop codespace** để không tốn giờ miễn phí. Mật khẩu `PawDev#2026` chỉ dùng cho CSDL thử trong Codespace.

### 6.3. Bản frontend (baseline)
Mở https://ngocdoan206.github.io/NHOM-4-PTUDTMDT-UEH/ hoặc mở `frontend/index.html` bằng trình duyệt.

## 7. Tiến độ

| Giai đoạn | Nội dung | Trạng thái |
|---|---|---|
| Buổi 2 | Giao diện HTML5, CSS3: trang chủ, danh sách, chi tiết, giới thiệu | Hoàn thành |
| Buổi 3 | JavaScript: tìm kiếm, lọc, giỏ hàng `localStorage`, báo giá, đặt lịch mô phỏng | Hoàn thành |
| 20/11 | Khung ASP.NET Core MVC, Identity, script CSDL cho Somee (PR #83) | Hoàn thành |
| 27/11 | Codespaces (PR #82), chặn file bí mật trong .gitignore (PR #84) | Hoàn thành |
| 30/11 | Họp chốt kiến trúc; Model, CSDL và dữ liệu mẫu cho F01–F23 | Đang review |
| 01/12 – 06/12 | Đợt 1: F01–F15 | Chưa bắt đầu |
| 06/12 – 08/12 | Đợt 2: F16–F21, F23; Đợt 3: F22 | Chưa bắt đầu |
| 07/12 – 10/12 | Kiểm thử tích hợp, bảo mật, triển khai Somee | Chưa bắt đầu |

## 8. Quy ước làm việc

**Git**
- Trước khi làm bất cứ việc gì: `git switch main` rồi `git pull`.
- Nhánh: `loại/tên-việc`, chức năng đặt theo mã: `feat/f07-bao-gia`.
- Commit: `loại: việc đã làm`, với loại là `feat`, `fix`, `style`, `docs`, `images`, `chore`.
- Không commit thẳng vào `main`; mở Pull Request theo mẫu, có người duyệt, không tự gộp PR của mình.

**Backend**
- Chú thích trong code viết bằng tiếng Việt.
- Mọi tính toán tiền và kiểm tra trùng lịch làm ở Controller/Service, không lấy giá từ trình duyệt. Dùng các hàm có sẵn trong `Product` (`CurrentPrice()`, `IsOnSale()`, `DiscountPercent()`, `IsLowStock`).
- Model chung đã dựng sẵn. Cần thêm hoặc sửa bảng thì báo nhóm trước; `git pull` main rồi mới `dotnet ef migrations add <TenRoRang>`. PR bị xung đột ModelSnapshot: xóa migration của mình, pull main, tạo lại.
- Thêm sản phẩm, dịch vụ mẫu: sửa `Data/Seed/products.json`, không sửa code.

**Bảo mật**
- Không ghi mật khẩu, chuỗi kết nối Somee vào bất kỳ file nào trong repo, không gửi vào nhóm chat.
- Trước mỗi commit: `git status` và `git diff --cached`. Thấy `appsettings.Production.json`, file `.zip`, thư mục `bin/`, `obj/`, publish thì dừng lại.
- Lỡ đẩy mật khẩu lên GitHub: đổi mật khẩu trên Somee ngay, rồi báo trưởng nhóm.

**AI và báo cáo**
- Dùng AI thì ghi vào `AI_USAGE_LOG.md` ngay, ở mục có tên mình.
- Phần A Chương III (mô tả, yêu cầu, thiết kế, CSDL) viết trước khi code; phần B viết trong 1 ngày sau khi PR được merge, kèm ảnh Trước/Sau.

## 9. Thành viên và phân công

| Họ tên | Phần code (đồ án cuối kỳ) | Mục Chương III |
|---|---|---|
| Đoàn Thị Thu Ngọc (trưởng nhóm) | Model, CSDL, dữ liệu mẫu; F01, F02; F11 VNPay, F16 Voucher, F12 Theo dõi và hủy đơn; F24, F25, F26 (bổ sung 13/12/2026) | 3.1, 3.2, 3.7, 3.8, 3.9 |
| Nguyễn Hồng Hạnh | F04, F05, F06, F19, F18 (danh mục, chi tiết, tìm kiếm, trang chủ, đánh giá) | 3.3 |
| Nguyễn Thanh Hà | F03, F07, F21, F22 (hồ sơ bé, báo giá, phiếu kết quả, lộ trình); giao diện và hiệu ứng | 3.4, 3.11, 3.12, 3.13 |
| Dương Thành Đạt | F14, F08 (groomer, ca làm, giờ trống, giữ chỗ, chống trùng) | 3.5 |
| Phạm Bảo Ngọc | F09, F10, F17 (giỏ hàng, đặt hàng, phí giao) | 3.6 |
| Nguyễn Thị Huỳnh Giao | F13, F15, F20 (quản trị, Dashboard) | 3.10 |
| Nguyễn Hoàng Bảo Nghi | Triển khai Somee; F23 (yêu thích, đã xem); kiểm thử tích hợp, bảo mật | 3.14, Chương IV |

Chi tiết phân công và hạn: [docs/project-plan.md](docs/project-plan.md), [biên bản họp 30/11](docs/meetings/2026-11-30.md).

## 10. Tài liệu liên quan

| Tài liệu | Liên kết |
|---|---|
| Yêu cầu chức năng (F01–F26) | [docs/requirements.md](docs/requirements.md) |
| Kiến trúc hệ thống | [docs/architecture.md](docs/architecture.md) |
| Thiết kế cơ sở dữ liệu | [docs/database-design.md](docs/database-design.md) |
| Quy trình nghiệp vụ | [docs/business-workflow.md](docs/business-workflow.md) |
| Khảo sát website tương tự | [docs/competitor-analytics.md](docs/competitor-analytics.md) |
| Kế hoạch dự án | [docs/project-plan.md](docs/project-plan.md) |
| Biên bản họp | [docs/meetings/](docs/meetings/) |
| Thiết kế giao diện | [docs/ui-design.md](docs/ui-design.md) |
| Kiểm thử bản frontend | [docs/testing/](docs/testing/) |
| Ảnh chụp minh chứng | [docs/screenshots/](docs/screenshots/) |
| **Nhật ký sử dụng AI** | [AI_USAGE_LOG.md](AI_USAGE_LOG.md) |
| Quy ước cho công cụ AI | [AGENTS.md](AGENTS.md) |
