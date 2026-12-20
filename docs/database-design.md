# Thiết kế cơ sở dữ liệu – PawCare

Model nằm trong `backend/PawCare.Web/Models/`, mỗi lớp và thuộc tính quan trọng có chú thích tiếng Việt; `Data/ApplicationDbContext.cs` khai báo khóa, chỉ mục và cách xóa. Cơ sở dữ liệu gồm các bảng Identity (`AspNet*`) và **24 bảng nghiệp vụ**.

| Migration (`Data/Migrations/`) | Ngày | Nội dung |
|---|---|---|
| `CreateIdentitySchema` | – | Bảng Identity |
| `NenTang_Models` | 30/11/2026 | Các bảng nghiệp vụ nền |
| `BoSung_YeuCauV2` | 30/11/2026 | Bổ sung theo Quy định V2 |
| `B2_DatLichNhieuBe` | 12/12/2026 | Đặt nhiều bé: `Orders.CachXep`, `Products.ThanhPhan` |
| `ThemBangEmailOtp`, `CapNhatEmailDaXacThuc` | 12/12/2026 | Bảng `EmailOtps`; đặt `EmailConfirmed = 1` cho tài khoản đã có |
| `ThemCachNhanHang` | 12/12/2026 | `Orders.FulfillmentMethod`, `Orders.PickupDueAt` |
| `B3_CocLoHen` | 12/12/2026 | Cột cọc, hoàn tiền, không đến; bảng `WaitlistEntries` |
| `ThanhVienThanThiet` (bổ sung 12/2026) | 16/12/2026 | Bảng `LoyaltyAccounts`, `LoyaltyTransactions`; `Vouchers.OwnerUserId`, `Vouchers.Source`; `Orders.PhiGiaoDuocMien` |
| `PetTuoiThayNgaySinh` (bổ sung 12/2026) | 19/12/2026 | `Pets.AgeMonthsAtRecord`, `Pets.AgeRecordedOn` thay cột `BirthDate`; dữ liệu cũ được đổi từ ngày sinh sang tuổi |

## 1. Danh sách bảng

| Nhóm | Bảng | Nội dung chính | Yêu cầu |
|---|---|---|---|
| Tài khoản | `AspNetUsers` (`ApplicationUser`, bảng Identity) | Thêm họ tên, ngày tạo; `EmailConfirmed` cho biết đã xác thực email | F01, F02 |
| | `EmailOtps` | Mã OTP: bản băm SHA-256 có muối, thời điểm gửi, hạn dùng, số lần nhập sai, đã dùng. Mỗi lần gửi là một dòng, dùng để đếm giới hạn gửi trong 1 giờ | F01 |
| Danh mục, mặt hàng | `Categories` | Danh mục; `ParentId` tạo nhóm cha con | F04, F06, F13 |
| | `Products` | Dịch vụ và sản phẩm chung một bảng (`Type`): giá, giá khuyến mãi và thời hạn, hệ số phụ thu, thời lượng, thành phần dịch vụ (`ThanhPhan`), tồn kho và ngưỡng cảnh báo | F04–F07, F13, F19 |
| | `ProductImages` | Ảnh phụ của trang chi tiết | F05 |
| | `Banners` | Slider trang chủ, tự ẩn theo ngày | F19 |
| Báo giá | `SurchargeRules` | Phụ thu theo cân nặng và độ dài lông; phụ thu theo loài | F07, F13 |
| Thú cưng | `Pets` | Hồ sơ bé | F03 |
| | `BreedCareCycles` | Chu kỳ chăm sóc tham khảo theo giống; hiện chỉ seed Poodle, chưa phải nguồn tính lộ trình hiện tại | F03, F22 |
| Groomer | `Groomers`, `GroomerServices`, `WorkShifts`, `GroomerDaysOff` | Groomer, dịch vụ làm được, ca theo thứ trong tuần, ngày nghỉ | F08, F14 |
| Đơn hàng | `Orders` | Mã đơn, trạng thái, thanh toán, các khoản tiền, mã giảm giá, giao hàng hoặc lấy tại tiệm, hạn giữ chỗ, cách xếp các bé, cọc và hoàn tiền | F10, F12, F15, F17, F24 |
| | `OrderItems` | Dòng sản phẩm, đơn giá lúc mua | F10 |
| | `Appointments` | Mỗi cặp (bé, dịch vụ) một dòng: groomer, giờ bắt đầu và kết thúc, thông tin bé lúc đặt, giá, giá điều chỉnh, check-in, không đến | F08, F10, F15, F24 |
| | `WaitlistEntries` | Khách chờ tại quầy: tên, số điện thoại, bé, dịch vụ, giờ đến | F15 |
| Giỏ hàng | `CartItems` | Giỏ sản phẩm theo tài khoản | F09 |
| Thanh toán | `Payments` | Giao dịch VNPay: mã giao dịch, số tiền, mã phản hồi, trạng thái | F11 |
| Khuyến mãi | `Vouchers` | Kiểu giảm, mức giảm, giảm tối đa, đơn tối thiểu, thời hạn, tổng lượt, lượt mỗi khách, đối tượng | F16 |
| Giao hàng | `ShippingZones` | Nội thành, ngoại thành và phí | F17 |
| Phản hồi | `Reviews` | Đánh giá 1–5 sao | F18 |
| | `GroomingReports` | Phiếu kết quả sau grooming | F21 |
| Khách hàng | `WishlistItems`, `ProductViews` | Yêu thích; đã xem gần đây | F23 |
| Thành viên thân thiết (bổ sung 12/2026) | `LoyaltyAccounts` | Mỗi khách một dòng: hạng, mốc vào hạng, ân hạn xuống hạng, điểm nợ | Chương trình bổ sung, ngoài F01–F26 |
| | `LoyaltyTransactions` | Sổ cái điểm, chỉ thêm dòng: loại giao dịch, số điểm, số điểm còn lại của lô, hạn dùng, hạn chờ, người thực hiện | Chương trình bổ sung, ngoài F01–F26 |

Trang nội dung (F25) và Trợ lý PawCare (F26) không lưu dữ liệu riêng trong cơ sở dữ liệu.

Hai bảng `LoyaltyAccounts` và `LoyaltyTransactions` được bổ sung từ 12/2026 (migration `ThanhVienThanThiet`). Con số 24 bảng nghiệp vụ ở đầu tài liệu là số của bản nộp ngày 15/12/2026; từ 12/2026 `ApplicationDbContext` khai báo 26 `DbSet` nghiệp vụ.

### Cột phục vụ cọc, hoàn tiền, cách xếp và thành phần dịch vụ

| Bảng.cột | Ý nghĩa |
|---|---|
| `Orders.DepositAmount` | Tiền cọc phải trả qua VNPay; 0 là không phải cọc |
| `Orders.PaidAmount` | Số đã thanh toán qua VNPay |
| `Orders.RefundAmount`, `RefundStatus` | Số được hoàn và trạng thái hoàn (Admin chuyển thủ công) |
| `Orders.CoTinhLoi` | Đơn bị tính 1 lần không đến. Số lần không đến của tài khoản được đếm từ cột này, không lưu trên `AspNetUsers` |
| `Orders.CachXep` | Các bé làm cùng lúc hay nối tiếp |
| `Orders.FulfillmentMethod`, `PickupDueAt` | Giao tận nơi hay lấy tại tiệm; hạn lấy hàng |
| `Appointments.CheckedInAt`, `NoShowAt`, `NoShowUndoneAt` | Mốc check-in, chuyển Không đến và Admin hoàn tác |
| `Appointments.AdjustedPrice`, `AdjustmentNote`, `IsAdjustmentConfirmed` | Giá đề nghị mới sau check-in và xác nhận của khách |
| `Products.ThanhPhan` | Thành phần dịch vụ (cờ bit) để chặn chọn trùng trong một bé |
| `Pets.AgeMonthsAtRecord`, `AgeRecordedOn` (bổ sung 12/2026) | Tuổi của bé tính bằng tháng (0 đến 360) tại ngày ghi, thay cho `BirthDate`. Tuổi hiện tại = tuổi lúc ghi cộng số tháng tròn từ ngày ghi đến hôm nay; cả hai cột cùng trống nghĩa là chưa rõ tuổi |
| `Vouchers.OwnerUserId`, `Source` (bổ sung 12/2026) | Mã riêng của một khách (mã đổi từ điểm, quà hạng Vàng) và nguồn của mã (Admin hoặc Loyalty) |
| `Orders.PhiGiaoDuocMien` (bổ sung 12/2026) | Phí giao được miễn nhờ hạng thành viên |

## 2. Sơ đồ quan hệ (các bảng chính)

```mermaid
erDiagram
    AspNetUsers ||--o{ Pets : "sở hữu"
    AspNetUsers ||--o{ Orders : "đặt"
    AspNetUsers ||--o{ CartItems : "có giỏ"
    AspNetUsers ||--o{ EmailOtps : "nhận mã"
    AspNetUsers ||--o{ Reviews : "viết"
    AspNetUsers ||..o| LoyaltyAccounts : "điểm thành viên (bổ sung 12/2026)"
    AspNetUsers ||..o{ LoyaltyTransactions : "sổ cái điểm (bổ sung 12/2026)"
    Orders |o..o{ LoyaltyTransactions : "điểm của đơn (bổ sung 12/2026)"
    Categories ||--o{ Products : "chứa"
    Products ||--o{ ProductImages : "có ảnh"
    Products ||--o{ CartItems : "trong giỏ"
    Products ||--o{ OrderItems : "được mua"
    Products ||--o{ Appointments : "dịch vụ"
    Products ||--o{ Reviews : "được đánh giá"
    Products ||--o{ GroomerServices : "được làm bởi"
    Groomers ||--o{ GroomerServices : "làm được"
    Groomers ||--o{ WorkShifts : "ca tuần"
    Groomers ||--o{ GroomerDaysOff : "ngày nghỉ"
    Groomers ||--o{ Appointments : "phụ trách"
    Orders ||--o{ OrderItems : "gồm sản phẩm"
    Orders ||--o{ Appointments : "gồm lịch hẹn"
    Orders ||--o{ Payments : "giao dịch"
    Orders ||--o{ Reviews : "căn cứ"
    Vouchers |o--o{ Orders : "áp dụng"
    ShippingZones |o--o{ Orders : "khu vực giao"
    Pets |o--o{ Appointments : "bé được làm"
    Appointments ||--o| GroomingReports : "phiếu kết quả"

    Orders {
        int Id PK
        string Code UK
        string UserId FK
        int Status
        decimal Total
        decimal DepositAmount
        decimal PaidAmount
        decimal RefundAmount
        int CachXep
        datetime HoldExpiresAt
    }
    Appointments {
        int Id PK
        int OrderId FK
        int PetId FK
        int ServiceId FK
        int GroomerId FK
        datetime StartAt
        datetime EndAt
        decimal Price
        int Status
    }
    Products {
        int Id PK
        string Sku UK
        int Type
        decimal Price
        int ThanhPhan
        int Stock
    }
```

## 3. Trạng thái

| Enum | Giá trị |
|---|---|
| `OrderStatus` (đơn và lịch hẹn) | ChoThanhToan, DaXacNhan, DaCheckIn, DangThucHien, SanSangDon, HoanTat, DaHuy, KhongDen |
| `DeliveryStatus` (đơn có sản phẩm) | ChoLayHang, DangGiao, DaGiao, GiaoThatBai. Đơn lấy tại tiệm dùng ChoLayHang = "Chờ lấy", DaGiao = "Đã lấy" |
| `FulfillmentMethod` | GiaoTanNoi, LayTaiTiem |
| `TrangThaiHoan` | KhongHoan, ChoHoan, DaHoan |
| `PaymentMethod` | VNPay, TraTaiTiem, COD |
| `PaymentStatus` | ChoXuLy, ThanhCong, ThatBai |
| `VoucherAudience` | TatCa, KhachMoi (chưa có đơn Hoàn tất) |
| `CachXep` | CungLuc = 1, NoiTiep = 2 (mặc định, gồm cả đơn cũ) |
| `ThanhPhanDichVu` (cờ bit) | KhongCo = 0, Tam = 1, CatTia = 2, Tai = 4, Mong = 8; combo cộng nhiều cờ |
| `HangThanhVien` (bổ sung 12/2026) | ThanhVien = 1, Bac = 2, Vang = 3 |
| `LoyaltyTxType` (bổ sung 12/2026) | Cong = 1, DoiVoucher = 2, HetHan = 3, ThuHoi = 4, DieuChinh = 5, QuaVang = 6 |
| `VoucherSource` (bổ sung 12/2026) | Admin = 0, Loyalty = 1 |

## 4. Nguyên tắc thiết kế

1. **Lưu giá tại thời điểm đặt:** `OrderItems.UnitPrice`, `Appointments.Price` và thông tin bé lúc đặt không đổi khi giá hay hồ sơ bé thay đổi sau đó.
2. **Quy tắc giá là dữ liệu:** `Products.SurchargeMultiplier` (0, 1, 2) và bảng `SurchargeRules` thay cho bảng phụ thu viết cứng trong `price-calculator.js` của bản frontend.
3. **Ràng buộc duy nhất:** SKU, mã đơn, mã giảm giá, mã giao dịch VNPay; mỗi khách một đánh giá cho mỗi mặt hàng trong mỗi đơn; mỗi lịch hẹn tối đa một phiếu kết quả; mỗi khách một dòng giỏ, một dòng yêu thích, một dòng đã xem cho mỗi mặt hàng.
4. **Không xóa dây chuyền:** khóa ngoại giữa các bảng nghiệp vụ là `Restrict`, riêng `EmailOtps` xóa theo tài khoản. "Xóa" sản phẩm, groomer, hồ sơ bé là đặt `IsActive = false`.
5. **Chỉ mục kiểm tra trùng lịch:** `Appointments (GroomerId, StartAt, EndAt)`.
6. **Giữ chỗ trong một giao dịch:** khóa dòng tài khoản và các groomer liên quan (`UPDLOCK`), kiểm tra lại giờ trống rồi mới ghi cả lần hẹn.
7. **Từ 12/2026, hai chỉ mục duy nhất của sổ điểm:** `LoyaltyTransactions (OrderId, Type)` khi `Type = 1` để mỗi đơn chỉ cộng điểm một lần; `LoyaltyTransactions (UserId, NamHang)` khi `Type = 6` để mỗi năm hạng chỉ tặng một mã quà Vàng. Giới hạn 10 bé đang dùng mỗi tài khoản và 5 bé tạo trong 1 phút nằm trong mã (`PetLimits`), không có ràng buộc ở cơ sở dữ liệu.

## 5. Dữ liệu mẫu (`Data/Seed/`)

| Tệp | Nội dung | Nguồn |
|---|---|---|
| `products.json` | 15 mặt hàng (7 dịch vụ, 8 sản phẩm), danh mục, tồn kho, giá khuyến mãi mẫu, thành phần của 7 dịch vụ | `frontend/js/data/products.js`; tồn kho và giá khuyến mãi là số liệu mẫu |
| `groomers.json` | 3 groomer, dịch vụ làm được, ca tuần, nghỉ trưa | `frontend/js/data/groomers.js` (thông tin mẫu) |
| `surcharges.json` | 8 mức phụ thu cân nặng và lông, phụ thu mèo 50.000 đ | `SURCHARGE_TABLE` trong `price-calculator.js` |
| `shipping-zones.json` | Nội thành 20.000 đ, ngoại thành 35.000 đ | Số liệu mẫu |
| `breed-care.json` | Poodle: chu kỳ tắm 14 ngày, cắt tỉa 28 ngày | Seed bảng `BreedCareCycles`; danh sách giống gợi ý và phân nhóm lông được quản lý trong `CareBreeds.cs`, cách tính lộ trình hiện tại nằm trong `CareService.cs` |
| `vouchers.json` | PAWCARE10, KHACHMOI | Mã thử nghiệm |
| `banners.json` | 2 banner | Ảnh trong `wwwroot/images/pages` |

`SeedData` chỉ nạp vào bảng còn trống. Ngoài các tệp trên, nó tạo tài khoản Admin từ cấu hình `Seed:AdminEmail`, `Seed:AdminPassword`; khi có `Seed:DemoCustomerPassword` thì tạo tài khoản khách demo cùng đánh giá mẫu gắn với đơn có mã bắt đầu bằng `DEMO-`.

Bổ sung từ 12/2026: `vouchers.json` có 6 mã (PAWCARE10, KHACHMOI, SPA20K, THANTHIET15, CUOITUAN50, NAMMOI2027); `breed-care.json` vẫn chỉ là dữ liệu của bảng `BreedCareCycles`, chu kỳ lộ trình hiện tính theo 6 nhóm lông trong `CareBreeds.cs` (chó lông ngắn 28 ngày; chó lông xoăn và chó lông dài tắm 28 ngày, cắt tỉa 42 ngày; chó lông kép 35 ngày; mèo lông ngắn 42 ngày; mèo lông dài tắm 35 ngày, cắt tỉa 56 ngày). `SeedDemo` nạp tài khoản `@pawcare.test`, bé, đơn và điểm mẫu, chỉ chạy ở Development hoặc khi `Seed:Demo:Enabled = true` (xem mục "Dữ liệu demo cục bộ" trong [TaiLieuChoNhaPhatTrien.md](TaiLieuChoNhaPhatTrien.md)).
