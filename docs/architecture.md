# Kiến trúc hệ thống – PawCare

> Phương án công nghệ chốt ngày 30/11/2026. Nội dung đầy đủ ở mục 2.6.1 báo cáo.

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
    U[Trình duyệt] -->|yêu cầu HTTP| C[Controller<br/>quyền, dữ liệu vào]
    C --> S[Service<br/>giá, giờ trống, đơn, mã giảm giá]
    S --> D[ApplicationDbContext<br/>EF Core]
    D --> DB[(SQL Server<br/>LocalDB hoặc Somee)]
    C --> V[Razor View] --> U
    C <--> I[ASP.NET Core Identity]

    subgraph BG[Tác vụ nền]
        H1[HoldCleanupService<br/>mỗi 1 phút]
        H2[ProductHoldExpiryService<br/>mỗi 20 giây]
        H3[NoShowService<br/>mỗi 1 phút]
    end
    H1 --> S
    H3 --> S
    H2 --> D

    subgraph EXT[Dịch vụ ngoài]
        VNP[VNPay sandbox]
        GM[Gmail SMTP]
        CJ[Chart.js qua CDN]
        MAP[Google Maps]
        YT[YouTube]
    end
    S <--> VNP
    S -->|mã OTP| GM
    U -.->|biểu đồ Dashboard| CJ
    U -.->|bản đồ trang chủ| MAP
    U -.->|video trang Giới thiệu| YT
```

| Lớp | Thư mục | Trách nhiệm | Không được làm |
|---|---|---|---|
| Controller | `Controllers/` | Nhận yêu cầu, `[Authorize]`, kiểm tra ModelState, gọi Service, chọn View | Viết công thức tính tiền |
| Service | `Services/` | Nghiệp vụ: báo giá, giờ trống, giữ chỗ, chống trùng, mã giảm giá, phí giao, tạo đơn, hủy và lỡ hẹn | Đọc giá từ dữ liệu trình duyệt gửi lên |
| Model | `Models/` | Lớp dữ liệu, ràng buộc, hàm tính chung (`CurrentPrice()`, `IsOnSale()`, `DiscountPercent()`, `IsLowStock`) | – |
| Data | `Data/` | `ApplicationDbContext`, migration, `SeedData` | – |
| View | `Views/` | Hiển thị, form, JavaScript giao diện | Tự tính tổng tiền làm căn cứ đặt hàng |

Ba tác vụ nền chạy trong cùng tiến trình web:

- `HoldCleanupService` hủy các đơn lịch hẹn quá 10 phút giữ chỗ chưa thanh toán.
- `ProductHoldExpiryService` hủy đơn sản phẩm chờ VNPay quá 10 phút và trả hàng về kho.
- `NoShowService` chuyển bé quá giờ hẹn 15 phút chưa check-in sang Không đến.

Video ở trang Giới thiệu chỉ phát qua YouTube khi cấu hình `Media:IntroVideoYouTubeId`; để trống thì phát video đặt trong `wwwroot/media`.

## 3. Nguyên tắc nghiệp vụ phía máy chủ

- Trình duyệt chỉ gửi lựa chọn (mã mặt hàng, số lượng, groomer, giờ bắt đầu, mã giảm giá). Máy chủ tự lấy giá, tự tính tổng.
- Lịch "Chờ thanh toán" quá 10 phút được coi là đã trả chỗ, kể cả khi tác vụ nền chưa chạy kịp.
- Chỉ tài khoản sở hữu mới xem, sửa được đơn, lịch hẹn, hồ sơ bé của mình (chống IDOR).

### Các điểm khóa chống tranh chấp

| Tài nguyên | Cách khóa | Nơi áp dụng |
|---|---|---|
| Tài khoản khách | `UPDLOCK` dòng `AspNetUsers`, để hai tab của cùng khách không vượt hạn mức hoặc đặt trùng bé trong ngày | `BookingService.GiuChoAsync` |
| Giờ của groomer | `UPDLOCK` các dòng `Groomers` theo thứ tự Id (tránh deadlock), rồi kiểm tra lại giờ trống trước khi ghi | `BookingService`, `LichKeoThaService`, `AdminOrderService`, `GroomerAdminService` |
| Lượt mã giảm giá | `UPDLOCK` dòng `Vouchers`, kiểm tra lại điều kiện rồi mới tăng `UsedCount` | `VoucherService.ReserveAsync` |
| Tồn kho | Trừ kho có điều kiện (`UPDATE ... WHERE Stock >= số lượng`); không trừ được thì không tạo đơn | `CheckoutService.PlaceAsync` |
| Đơn hàng | `UPDLOCK` dòng `Orders` khi nhận kết quả VNPay, hủy, check-in hoặc đánh dấu không đến | `ThanhToanController`, `HuyLichService`, `AdminOrderService` |

## 4. Môi trường và triển khai

| Môi trường | CSDL | Cấu hình bí mật |
|---|---|---|
| Phát triển (Windows) | SQL Server LocalDB | `dotnet user-secrets` |
| Phát triển (Codespaces) | SQL Server chạy bằng Docker trong Codespace | `dotnet user-secrets` |
| Triển khai | SQL Server trên Somee | `appsettings.Production.json`, chỉ có trên máy người triển khai, đã chặn trong .gitignore |

```mermaid
flowchart LR
    Dev[Máy người triển khai<br/>dotnet publish] -->|tải tệp lên| SM[Somee<br/>website PawCare]
    CFG[appsettings.Production.json] --> SM
    SM -->|khởi động ở Production:<br/>tự áp migration| SQL[(SQL Server Somee)]
    KH[Khách, Admin] -->|HTTP| SM
```

Somee chèn quảng cáo vào trang HTML, vì vậy máy chủ chỉ nén CSS, JavaScript, JSON và SVG, không nén HTML.

---

## Cập nhật sau 16/12/2026

> Phần trên giữ nguyên như bản nộp ngày 15/12/2026; phần này chỉ bổ sung điều thay đổi sau đó. Tổng hợp: [CAP_NHAT_SAU_16_12.md](CAP_NHAT_SAU_16_12.md).

- **Dịch vụ mới:** `LoyaltyService` và `LoyaltyRules` (điểm, hạng, đổi voucher, thu hồi điểm); `LoyaltyBackgroundService` (tác vụ nền); `CareService`, `CareBreeds`, `CareSources`, `CareMapLayout` (Lộ trình chăm sóc, nhóm lông, nguồn tham khảo, bố cục bản đồ 3 chặng); `PetService` (tuổi của bé, giới hạn bé); `SeedDemo` (dữ liệu demo).
- **Tác vụ nền:** nay có 4: giải phóng giữ chỗ (1 phút), hết hạn giữ hàng (20 giây), lịch không đến (1 phút), điểm thành viên (1 giờ: trừ điểm hết hạn, xét xuống hạng, tặng quà hạng Vàng).
- **Khóa dòng:** thêm khóa cho tài khoản điểm (`LoyaltyAccounts.UpdatedAt`) khi đổi điểm, thu hồi hoặc hoàn tất đơn.
- **Cấu hình:** `appsettings.json` trong repo chỉ có giá trị giữ chỗ (`YOUR_...`); chuỗi kết nối thật và các khóa SMTP, VNPay, Seed đặt bằng `dotnet user-secrets` hoặc biến môi trường. Production tự `Database.Migrate()` khi khởi động; môi trường Development không tự migrate (chạy `dotnet ef database update`).
- **Dữ liệu demo:** `SeedDemo.DuocPhepChay` chỉ đúng khi môi trường là Development hoặc cấu hình `Seed:Demo:Enabled = true`, nên Production mặc định không nạp dữ liệu demo.
- **Kiểm thử:** thêm bộ test tích hợp dựng ứng dụng thật (`TestApp`) trên LocalDB riêng của mỗi lần chạy; chi tiết ở [KIEM_THU.md](KIEM_THU.md).
