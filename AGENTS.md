# Project Instructions for AI

## 1. Project context

Đây là dự án website thương mại điện tử của sinh viên.

- Tên dự án: PawCare, website spa, grooming và cửa hàng thú cưng tại TP.HCM.
- Khách đặt lịch dịch vụ theo giờ trống của groomer; giỏ hàng chỉ chứa sản phẩm, lịch hẹn đi luồng riêng, hai loại đơn dùng chung bước đặt hàng và thanh toán.
- Công nghệ: ASP.NET Core MVC (.NET 10), Entity Framework Core, SQL Server (LocalDB khi phát triển, Somee khi triển khai), ASP.NET Core Identity, Bootstrap 5, Chart.js, VNPay sandbox (bảng công nghệ trong [README.md](README.md)).
- Mã backend: `backend/PawCare.Web`. Bản frontend tĩnh trong `frontend/` là baseline, không sửa nữa.
- Tài liệu cần đọc trước khi làm việc: README.md, docs/requirements.md, docs/architecture.md, docs/database-design.md, docs/business-workflow.md.

## Cấu trúc thư mục

```
backend/PawCare.Web/    Ứng dụng MVC: Controllers, Areas, Models, Views, Services, Data (Migrations, Seed), wwwroot
backend/PawCare.Tests/  Unit test xUnit
tests/e2e/              Kịch bản Playwright
docs/                   Tài liệu yêu cầu, thiết kế, hướng dẫn
frontend/               Bản frontend tĩnh (baseline, không sửa)
```

## 2. Scope

Chỉ triển khai các chức năng đã được nhóm thống nhất
trong docs/requirements.md (F01–F26).

- Không tự thêm chức năng mới. Có ý tưởng thì đề xuất để nhóm quyết định.
- Chức năng ghi "ngoài phạm vi" trong docs/requirements.md thì không làm.

## 3. Coding principles

- Giữ mã nguồn dễ đọc và dễ bảo trì.
- Không thay đổi kiến trúc lớn khi chưa được nhóm đồng ý.
- Không tự ý xóa chức năng đang hoạt động.
- Ưu tiên thay đổi nhỏ, có thể kiểm tra.
- Khi dùng hoặc sửa mã từ nguồn mẫu, ghi rõ file nào được kế thừa, file nào đã chỉnh sửa.
- Chú thích trong code viết bằng tiếng Việt.
- Mọi tính toán tiền (giá, phụ thu, khuyến mãi, voucher, phí giao, tổng tiền) và kiểm tra trùng lịch làm ở Controller/Service phía máy chủ; không nhận giá từ trình duyệt.
- Dùng lại các hàm có sẵn trong Model (`Product.CurrentPrice()`, `IsOnSale()`, `DiscountPercent()`, `IsLowStock`) thay vì tự viết công thức khác.
- Không tự thêm hoặc sửa bảng; cần đổi Model thì báo nhóm trước khi tạo migration.

## 4. Workflow

Trước khi sửa mã nguồn:
1. Đọc các tài liệu liên quan.
2. Phân tích hiện trạng.
3. Đề xuất phương án.
4. Chờ nhóm xác nhận.

Sau khi sửa mã nguồn:
1. Giải thích các thay đổi.
2. Nêu file đã sửa.
3. Hướng dẫn chạy và kiểm thử.
4. Báo cáo các giới hạn còn tồn tại.

Ghi nhận việc dùng AI: mỗi lần dùng AI cho việc quan trọng, thành viên ghi vào AI_USAGE_LOG.md (công cụ, mục đích, prompt, kết quả, quyết định của nhóm).

Git: AI không tự commit, push hay merge. Thành viên tự xem diff rồi commit trên nhánh riêng; mọi thay đổi vào `main` qua Pull Request.

## 5. Security

- Không đưa mật khẩu, API key hoặc token vào mã nguồn. Cấu hình bí mật đặt trong `dotnet user-secrets` (máy phát triển) hoặc `appsettings.Production.json` (đã chặn trong .gitignore).
- Không tự ý vô hiệu hóa kiểm tra bảo mật.
- Không sử dụng dữ liệu cá nhân thật khi chưa được phép.

## 6. Communication

Nếu yêu cầu chưa rõ, hãy hỏi lại trước khi triển khai.

## Cập nhật sau 16/12/2026

- Quy tắc ở trên không đổi. Tài liệu bổ sung sau ngày 16/12/2026 nằm ở [docs/CAP_NHAT_SAU_16_12.md](docs/CAP_NHAT_SAU_16_12.md) và [docs/KIEM_THU.md](docs/KIEM_THU.md) (cách chạy test).
- Cấu hình bí mật chỉ ghi tên khóa trong tài liệu, không ghi giá trị; `appsettings.json` chỉ chứa giá trị giữ chỗ.
