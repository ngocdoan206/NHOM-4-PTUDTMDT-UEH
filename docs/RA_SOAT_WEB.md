# Rà soát web PawCare (19/12/2026)

## Trạng thái các phát hiện (cập nhật 19/12/2026)

| # | Phát hiện | Trạng thái |
|---|---|---|
| 1 | Seed demo cũ ở production | Đã xử lý trong mã (`SeedDemo.DuocPhepChay`); dọn dữ liệu đã có trên production: hoãn, nhóm tự quyết |
| 2 | Bí mật production trong file cấu hình máy dev | Chưa xử lý, nhóm tự thực hiện |
| 3 | Gói Identity NU1902 | Chưa xử lý |
| 4 | PendingModelChangesWarning khi Migrate | Đã xử lý ở phía test; đề xuất đặt độ dài khóa trong mã chưa làm |
| 5 | Seed làm sập ứng dụng khi lệch schema | Chưa xử lý |
| 6 | Giới hạn bé và tạo nhanh chưa khóa dòng | Chưa xử lý |
| 7 | Nhóm lông giống lai không lưu | Hoãn (cần migration, chờ nhóm) |
| 8 | Một bé một lịch mỗi ngày chỉ nằm trong mã | Chấp nhận |
| 9 | Cảnh báo CS8632, CS9113 | Chưa xử lý |
| 10 | Hủy đơn của người khác | Đã kiểm chứng, không cần sửa |
| 11 | Transaction nhiều bước (xác nhận trả tại tiệm không khóa) | Chưa xử lý |
| 12 | SEO cơ bản | Chưa xử lý |
| 13 | Khả năng truy cập | Chưa xử lý đầy đủ (mới rà hai trang) |
| 14 | Hiệu năng | Chỉ đo, chưa có thay đổi |
| 15 | Chính tả "tuỳ" và "tùy" | Chưa xử lý |
| 16 | Bộ test cần LocalDB | Chưa xử lý; nay có hướng dẫn ở [KIEM_THU.md](KIEM_THU.md) |

Phạm vi đã rà thật: Lộ trình, Đặt lịch, Hồ sơ bé, seed, gói thư viện, cảnh báo build. Chưa rà sâu: hiệu năng đo thực tế, SEO, chính tả toàn web, khả năng truy cập toàn web (chỉ làm trang Lộ trình và Đặt lịch bước 1). Các mục đó cần một lượt riêng, không có bằng chứng thì không ghi ở đây.

## Cao

### 1. Seed demo cũ có thể đang chạy ở production
- Vị trí: `Data/SeedData.cs` hàm `SeedDemoReviewsAsync` (trước khi sửa chỉ phụ thuộc `Seed:DemoCustomerPassword`).
- Bằng chứng: file `appsettings.Production.json` trên máy dev có khóa `Seed:DemoCustomerPassword`. Nếu file này được dùng để triển khai Somee thì tài khoản `khachdemo@pawcare.vn` và đơn `DEMO-DANHGIA` đang nằm trên production.
- Hậu quả: tài khoản có mật khẩu đã biết trên hệ thống thật; đơn mẫu 0 đồng và 5 đánh giá mẫu hiện ở trang chủ.
- Đã vá: seed chỉ chạy khi Development hoặc `Seed:Demo:Enabled = true` (`SeedDemo.DuocPhepChay`). Không xóa dữ liệu đang có. Công sức: đã xong.
- Việc nhóm tự quyết: gỡ khóa `Seed:DemoCustomerPassword` khỏi cấu hình production, và nếu muốn xóa dữ liệu demo thì chạy lệnh dưới đây (đừng chạy khi chưa xem kết quả `SELECT`):

```sql
-- 1) Xem trước: phải chỉ ra đúng tài khoản demo
SELECT Id, Email FROM AspNetUsers WHERE Email = 'khachdemo@pawcare.vn';
SELECT Id, Code, Total FROM Orders WHERE Code = 'DEMO-DANHGIA' AND Total = 0;
-- 2) Chỉ khi đúng, chạy trong một transaction
BEGIN TRAN;
DECLARE @uid nvarchar(450) = (SELECT Id FROM AspNetUsers WHERE Email = 'khachdemo@pawcare.vn');
DECLARE @oid int = (SELECT Id FROM Orders WHERE Code = 'DEMO-DANHGIA' AND Total = 0 AND UserId = @uid);
DELETE FROM Reviews WHERE OrderId = @oid AND UserId = @uid;
DELETE FROM Appointments WHERE OrderId = @oid;
DELETE FROM Orders WHERE Id = @oid;
-- Không xóa cứng bé nếu đã có lịch thật; ở đây các bé chỉ gắn lịch mẫu vừa xóa
DELETE FROM Pets WHERE OwnerId = @uid AND NOT EXISTS (SELECT 1 FROM Appointments a WHERE a.PetId = Pets.Id);
-- Bảng Identity của tài khoản (nếu có dòng)
DELETE FROM AspNetUserRoles WHERE UserId = @uid;
DELETE FROM AspNetUserClaims WHERE UserId = @uid;
DELETE FROM AspNetUserLogins WHERE UserId = @uid;
DELETE FROM AspNetUserTokens WHERE UserId = @uid;
-- Kiểm tra số dòng rồi mới COMMIT; sai thì ROLLBACK
-- COMMIT;  -- hoặc ROLLBACK;
```
Tên bảng và cột lấy theo `ApplicationDbContext`; kiểm tra lại trên database thật trước khi chạy.

### 2. Bí mật production nằm dạng chữ thường trong file cấu hình trên máy dev
- Vị trí: `backend/PawCare.Web/appsettings.Production.json` (đã chặn trong `.gitignore`, không có trong repo).
- Bằng chứng: lần đọc file ngày 19/12/2026 hiện chuỗi kết nối, khóa VNPay và email SMTP. Nhóm trưởng đã nhận và sẽ tự đổi mật khẩu SQL, `HashSecret` VNPay, mật khẩu SMTP.
- Đề xuất: trên Somee đặt bằng biến môi trường hoặc cấu hình của host, bỏ giá trị khỏi file trên máy dev. Công sức: nhỏ.

### 3. Gói Identity có lỗ hổng mức vừa (NU1902)
- Vị trí: `PawCare.Web.csproj`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15, advisory GHSA-47j5-f64q-w7xc.
- Bằng chứng: `dotnet list package --vulnerable` liệt kê đúng gói này (mức Moderate). `dotnet list package --outdated` báo bản mới nhất là 11.0.1 (nhảy phiên bản chính).
- Đề xuất: tìm bản vá 10.0.x trong trang advisory; nếu chưa có thì cân nhắc nâng cả bộ gói lên 11.x sau khi chạy `dotnet test`. Không nâng khi chưa đọc advisory. Công sức: nhỏ đến vừa.

## Trung bình

### 4. `PendingModelChangesWarning` khi Migrate: nguyên nhân là test, production không bị
- Triệu chứng: dựng database test bằng `Database.Migrate()` chập chờn ném `PendingModelChangesWarning` (có lần kèm câu "model changes each time it is built").
- Nguyên nhân gốc (đã chứng minh bằng so sánh `IMigrationsModelDiffer` giữa snapshot và model): 4 cột Identity (`AspNetUserLogins.LoginProvider/ProviderKey`, `AspNetUserTokens.LoginProvider/Name`) có độ dài khóa 128 trong snapshot (do Identity UI đặt `MaxLengthForKeys = 128` khi chạy qua DI) nhưng 450 khi `ApplicationDbContext` được dựng "trần" không qua DI. EF lưu model trong bộ nhớ đệm chung của tiến trình, nên test nào dựng context trần trước (`EmailOtpServiceTests`, `GoiYTimKiemTests`, `KhoaDangNhapTests`) làm hỏng model của test khác: lúc có lúc không. Không có `HasData` và không có giá trị động trong model.
- Production: ứng dụng luôn dựng context qua DI nên model khớp snapshot. Đã chứng minh bằng `MigrateTests` chạy `Migrate()` đúng như production (không bỏ qua cảnh báo) trên database trống và trên database ở migration trước migration cuối có dữ liệu cũ (ngày sinh được đổi thành tuổi 24 tháng, bé chưa rõ tuổi giữ nguyên). `dotnet ef migrations has-pending-model-changes` cũng báo không có thay đổi. Không cần migration sửa.
- Đã sửa: thêm `TestDbOptions` để mọi test dựng model giống ứng dụng thật; bộ test chạy 5 lần liên tiếp đều đạt. Không còn đoạn bỏ qua cảnh báo trong mã.
- Đề xuất nhỏ: đặt `options.Stores.MaxLengthForKeys = 128` rõ ràng trong `Program.cs` để model không phụ thuộc gói Identity UI ngầm đặt giá trị.

### 5. Seed chạy lúc khởi động có thể làm sập ứng dụng khi lệch schema
- Vị trí: `Program.cs` gọi `SeedData.InitializeAsync` ngay khi khởi động (ví dụ lỗi cột `AgeMonthsAtRecord` khi chưa chạy `database update`).
- Đề xuất: bọc seed bằng try/catch ghi log và vẫn cho ứng dụng chạy; hoặc kiểm tra `GetPendingMigrationsAsync()` trước khi seed. Nhắc dev chạy `dotnet ef database update`. Công sức: nhỏ.

### 6. Giới hạn bé và tạo nhanh có thể vượt nhẹ khi nhiều yêu cầu cùng lúc
- Vị trí: `PetLimits.CheckCreateAsync` (đếm rồi mới thêm, không khóa).
- Hậu quả: ai gửi nhiều yêu cầu song song có thể thêm vài bé quá mức 10. Không ảnh hưởng doanh thu. Đề xuất: khóa dòng người dùng như `BookingService` đã làm. Công sức: nhỏ.

### 7. Nhóm lông của "Giống khác / giống lai" không được lưu
- `Pet` chỉ có `Coat` (ngắn hoặc dài), nên bé lai lưu vào hồ sơ mất nhóm xoăn hoặc lông kép. Lần sau "Lấy từ hồ sơ bé" gợi ý nhóm theo độ dài lông. Đề xuất: nếu nhóm muốn giữ, thêm cột `CoatGroup` (cần migration và duyệt). Công sức: vừa.

### 8. Ràng buộc "một bé một lịch mỗi ngày" chỉ nằm trong mã
- Vị trí: `BookingService.KiemTraTaiKhoanAsync` dưới khóa UPDLOCK. Bộ test đua giờ (`Hold_ChiMotYeuCauThanhCong_KhiHaiTabDatCungBeCungGio`) đạt, nên luật đang được giữ đúng.
- Không có chỉ mục duy nhất ở database (khó biểu diễn vì lịch có nhiều dòng theo dịch vụ). Rủi ro thấp, không đề xuất migration.

## Thấp

### 9. CS8632 (18 chỗ) và CS9113 (2 chỗ)
- CS8632: dùng `string?` khi project đặt `<Nullable>disable</Nullable>` (`AccountController.cs` dòng 38 và 57, `CatalogService.cs`, `DecimalModelBinder.cs`, `VietnameseIdentityErrorDescriber.cs`, `FavoritesController.cs`). Cách xử lý: bỏ dấu `?`, hoặc thêm `#nullable enable` trong file đó.
- CS9113: tham số `timeProvider` của `CatalogService` không dùng. Bỏ tham số hoặc dùng nó. Công sức: nhỏ.

### 10. Hủy đơn của người khác: phản hồi giống đơn không tồn tại (đã kiểm chứng)
- `OrderService.CancelAsync` trả cùng một kết quả và cùng câu "Không tìm thấy đơn hàng." cho đơn của người khác và đơn không tồn tại; trang chi tiết trả 404 cho cả hai. Test `HuyDon_CuaNguoiKhac_CungPhanHoiVoiDonKhongTonTai`. Không lộ đơn có tồn tại hay không, đơn không đổi trạng thái. Không cần sửa.

### 11. Rà soát transaction cho các thao tác nhiều bước
Kết quả đọc mã (19/12/2026):

| Thao tác | Vị trí | Trong transaction? | Ghi chú |
|---|---|---|---|
| Giữ chỗ (tạo đơn, lịch, khóa groomer và tài khoản) | `BookingService.GiuChoAsync` | Có, UPDLOCK tài khoản và groomer | Bộ test đua giờ đạt |
| Áp và bỏ voucher cho đơn đang giữ chỗ | `VoucherService.ApplyToOrderAsync`, `RemoveFromOrderAsync` | Có | Cập nhật có điều kiện theo hạn giữ chỗ |
| Đặt hàng sản phẩm | `CheckoutService.PlaceAsync` | Có | |
| Kết quả VNPay (Return và IPN) | `ThanhToanController.CapNhatKetQua` | Có, khóa dòng đơn | Gọi hai lần chỉ cập nhật một lần |
| Hoàn tất đơn, cộng điểm, lên hạng | `AdminOrderService` (hai đường Hoàn tất) | Có, cùng transaction với đổi trạng thái | `GhiNhanHoanTatAsync` dùng chung |
| Đổi điểm lấy voucher, điều chỉnh, thu hồi điểm | `LoyaltyService` | Có | |
| Hủy đơn của khách | `OrderService.CancelAsync` | Có | Cập nhật có điều kiện theo trạng thái |
| Tự nhả giờ quá hạn, không đến, hoàn tác | `BookingService.ReleaseExpiredHoldsAsync`, `HuyLichService` | Có | |
| **Xác nhận trả tại tiệm** | `BookingController.ChonThanhToan` (nhánh `TraTaiTiem`) | **Không có khóa**, chỉ một `SaveChangesAsync` | Atomic nhưng không có điều kiện: nếu job nhả giờ hủy đơn đúng lúc, bản ghi có thể bị ghi đè sang "Đã xác nhận". Đề xuất: cập nhật có điều kiện `Status == ChoThanhToan && HoldExpiresAt > now` bằng `ExecuteUpdate` (như `ApplyToOrderAsync`). Rủi ro thấp (khoảng thời gian rất ngắn), công sức nhỏ. |

Chưa thêm được test "lỗi giữa chừng" vì cần chèn lỗi vào `DbContext` (không có điểm chèn trong mã hiện tại). Cách làm nếu nhóm muốn: tách tạo lịch qua một hàm có thể giả lập lỗi, hoặc dùng `SaveChangesInterceptor` trong `TestApp` để ném lỗi ở lần lưu thứ hai rồi khẳng định không còn đơn nửa vời.

### 12. SEO cơ bản (đã đo trên 8 trang bằng trình duyệt)
- Không có `meta description`, thẻ Open Graph (`og:title`), `link rel=canonical` ở trang nào đã đo; không có `robots.txt` và `sitemap.xml` trong `wwwroot`. Hậu quả: kết quả tìm kiếm và chia sẻ liên kết (Zalo, Facebook) hiện tiêu đề thô, không có mô tả. Đề xuất: thêm `ViewData["Description"]` trong `_Layout` và `robots.txt`, `sitemap.xml` tĩnh cho các trang công khai. Công sức: nhỏ đến vừa.
- Tiêu đề trang (`<title>`) và `lang="vi"` đều có. Mọi ảnh đã đo đều có thuộc tính `alt`.
- Trang `/Account/Login` không có thẻ `h1`. Mức thấp.

### 13. Khả năng truy cập
- Chạy axe-core (WCAG 2 A và AA) trên 8 trang: `/`, `/Products`, `/Account/Login`, `/LoTrinh`, `/Home/Privacy`, trang 404 và hai địa chỉ đoán sai (404). Chỉ `/Products` có 1 nút vi phạm `color-contrast`. Chưa xác định phần tử cụ thể; cần mở axe trên trang này để lấy mục tiêu CSS. Mức thấp đến trung bình vì ảnh hưởng một trang chính.
- Trang Lộ trình (có kết quả, có khối nguồn mở) và Đặt lịch bước 1 (Thêm nhanh bé, Miu chọn sẵn): 0 lỗi axe WCAG A/AA, gồm 0 lỗi tương phản.
- Chỉ đo trang công khai và hai trang đã sửa; chưa quét trang quản trị và các bước 2 và 3 của Đặt lịch.

### 14. Hiệu năng (đo ở máy dev, không phải Somee)
- HTML từ 27 đến 54 KB mỗi trang, tải đầy đủ trong khoảng 160 đến 500 ms (lần đầu của trang chủ khoảng 2 giây do khởi động nguội). Ảnh lớn nhất trong `wwwroot` là 101 KB (`gioithieu-cuahang.jpg`), các ảnh khác nhỏ hơn. Chưa có ảnh nào nặng bất thường.
- Cố ý không nén HTML vì Somee chèn quảng cáo (ghi trong `Program.cs`). Giữ nguyên.
- Chưa đo trên Somee và chưa đo điểm Lighthouse hiệu năng, nên chưa kết luận về tốc độ thật.

### 15. Chính tả và đồng nhất chữ
- "tuỳ" (Lộ trình, theo câu nhóm yêu cầu) và "tùy" (3 file View khác) cùng tồn tại. Đề xuất chọn một kiểu cho cả web (nên dùng "tùy" cho khớp phần còn lại).
- Chưa quét chính tả toàn bộ nội dung; cần một người đọc lại hoặc công cụ kiểm tra tiếng Việt. Không có bằng chứng lỗi khác nên không ghi thêm.

### 16. Bộ test: cần máy có SQL Server LocalDB
- `TestApp` và các test cũ dùng `(localdb)\MSSQLLocalDB`. Chạy CI trên Linux sẽ không chạy được các test này. Đề xuất: nếu cần CI, dùng container SQL Server hoặc biến `PAWCARE_TEST_CHUOI_KET_NOI` (các test cũ đã hỗ trợ; `TestApp` chưa đọc biến này).

## Đề xuất không gian 3D (chưa làm, chờ duyệt)

| Hạng | Chỗ dùng | Khách thấy gì | Kỹ thuật | Dung lượng thêm | Rủi ro / công sức |
|---|---|---|---|---|---|
| 1 | Bước đặt lịch | Bé đi theo 4 bước như trang Lộ trình, nền chuyển lớp nhẹ khi cuộn | SVG và CSS transform, dùng lại ý của `lo-trinh-ban-do.js`; không cần thư viện | Dưới 30 KB | Thấp; vừa. Tôn trọng `prefers-reduced-motion` bằng cách tắt chuyển động |
| 2 | Trang trống, 404, cảm ơn đặt lịch | Linh vật có độ sâu: các lớp ảnh lệch theo con trỏ hoặc cuộn | CSS transform nhiều lớp (parallax), ảnh webp đã có trong `images/mascot` | Dưới 60 KB | Rất thấp; nhỏ |
| 3 | Trang sản phẩm | Thẻ nghiêng 3D khi rê chuột | CSS `perspective` và `rotateX/Y`, chỉ bật trên thiết bị có hover | Dưới 5 KB | Thấp; nhỏ. Tắt trên điện thoại |
| 4 | Trang chủ | Cuộn vào "tiệm PawCare", bé dẫn khách qua ba nhóm dịch vụ | Chuỗi ảnh theo cuộn trên canvas 2D | 150 đến 200 KB ảnh | Cao nhất: nặng trên điện thoại, cần ảnh mới; lớn. Làm sau cùng |

Không đề xuất WebGL vì không có lý do cần thiết cho các chỗ trên. Không sao chép mã hay hình của nhóm khác.
