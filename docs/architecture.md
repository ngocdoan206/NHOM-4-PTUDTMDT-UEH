# Kiến trúc hệ thống – PawCare

> Chốt ngày 30/11/2026 (xem [biên bản](meetings/2026-11-30.md)). Nội dung đầy đủ ở mục 3.1 báo cáo.

## 1. Lựa chọn kiến trúc

| Tiêu chí | A. ASP.NET Core MVC + SQL Server + Somee | B. Frontend tĩnh + Supabase + Cloudflare Pages | Phù hợp hơn |
|---|---|---|---|
| Bám nội dung và cách đánh giá của học phần | Đúng bộ công nghệ trong tài liệu hướng dẫn; có Controller/Service, khớp tiêu chí sửa lỗi trong Controller/Service | Logic nằm trong hàm SQL và Edge Functions | A |
| Chống đặt trùng lịch | Tự kiểm tra trong một giao dịch | PostgreSQL có ràng buộc loại trừ | B |
| Tận dụng bản frontend | Chuyển sang Razor View | Giữ nguyên HTML, CSS | B |
| Lượng mã phải viết | Nhiều hơn | Ít hơn | B |
| Máy yếu, máy Mac đời cũ | Cần .NET 10 hoặc Codespaces | Chỉ cần trình duyệt | B |
| Duy trì website đến khi có điểm | Somee theo hướng dẫn | Gói miễn phí tạm dừng khi không hoạt động | A |
| Tiến độ tại thời điểm quyết định | Đã có khung dự án, Identity, script CSDL | Bắt đầu lại phần máy chủ | A |

**Quyết định:** phương án A. Khắc phục điểm yếu: chống trùng lịch bằng giao dịch có khóa dòng ở máy chủ; Razor View kế thừa CSS và ảnh của bản frontend; thành viên không cài được .NET 10 dùng GitHub Codespaces.

## 2. Tổ chức ứng dụng

```mermaid
flowchart LR
    U[Trình duyệt] -->|yêu cầu HTTP| C[Controller<br/>kiểm tra quyền, dữ liệu vào]
    C --> S[Service<br/>tính giá, giờ trống, voucher, phí giao]
    S --> D[ApplicationDbContext<br/>EF Core]
    D --> DB[(SQL Server<br/>LocalDB / Somee)]
    C -->|chọn View| V[Razor View] --> U
    C <--> I[ASP.NET Core Identity]
    S <--> P[VNPay sandbox]
```

| Lớp | Thư mục | Trách nhiệm | Không được làm |
|---|---|---|---|
| Controller | `Controllers/` | Nhận yêu cầu, `[Authorize]`, kiểm tra ModelState, gọi Service, chọn View | Viết công thức tính tiền, truy vấn phức tạp |
| Service | `Services/` | Nghiệp vụ: báo giá, giờ trống, giữ chỗ, chống trùng, voucher, phí giao, tạo đơn | Đọc giá từ dữ liệu trình duyệt gửi lên |
| Model | `Models/` | Lớp dữ liệu, ràng buộc, hàm tính chung (`CurrentPrice()`, `IsOnSale()`, `DiscountPercent()`, `IsLowStock`) | – |
| Data | `Data/` | `ApplicationDbContext`, migration, `SeedData` | – |
| View | `Views/` | Hiển thị, form, JavaScript giao diện | Tự tính tổng tiền làm căn cứ đặt hàng |

## 3. Nguyên tắc nghiệp vụ phía máy chủ

- Trình duyệt chỉ gửi lựa chọn (mã sản phẩm, số lượng, mã groomer, giờ bắt đầu, mã voucher). Máy chủ tự lấy giá, tự tính tổng.
- Chống trùng lịch (F08): trong một giao dịch, khóa dòng tài khoản khách rồi khóa các dòng groomer theo thứ tự Id (`UPDLOCK`), kiểm tra khoảng giờ giao nhau với lịch còn hiệu lực, không trùng thì ghi. Lịch "Chờ thanh toán" quá 10 phút được coi là đã trả chỗ.
- Chỉ tài khoản sở hữu mới xem, sửa được đơn, lịch hẹn, hồ sơ bé của mình (chống IDOR).

## 4. Môi trường

| Môi trường | CSDL | Cấu hình bí mật |
|---|---|---|
| Phát triển (Windows) | SQL Server LocalDB | `dotnet user-secrets` |
| Phát triển (Codespaces) | SQL Server chạy bằng Docker trong Codespace | `dotnet user-secrets` |
| Triển khai | SQL Server trên Somee | `appsettings.Production.json`, chỉ có trên máy người triển khai, đã chặn trong .gitignore |

Script CSDL cho Somee: `dotnet ef migrations script --idempotent -o ../db/deploy.sql` (chạy trong `backend/PawCare.Web`).
