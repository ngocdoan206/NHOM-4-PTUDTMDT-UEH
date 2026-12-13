# Thiết kế cơ sở dữ liệu – PawCare

> Migration: `NenTang_Models` (30/11/2026), `BoSung_YeuCauV2` (30/11/2026), `ThemBangEmailOtp` và `CapNhatEmailDaXacThuc` (12/12/2026, xác thực email F01: thêm bảng `EmailOtps`, đặt `EmailConfirmed = 1` cho tài khoản đã có). Model nằm trong `backend/PawCare.Web/Models/`, mỗi lớp và thuộc tính có chú thích tiếng Việt. ERD: [[chèn ảnh xuất từ SSMS hoặc EF Core Power Tools]].

## 1. Danh sách bảng

| Nhóm | Bảng | Nội dung chính | Yêu cầu |
|---|---|---|---|
| Tài khoản | AspNetUsers (`ApplicationUser`) | Tài khoản Identity, thêm Họ tên, ngày tạo; `EmailConfirmed` cho biết đã xác thực email chưa | F01, F02 |
| | `EmailOtp` | Mã OTP xác thực email: chỉ lưu bản băm SHA-256 có muối, thời điểm gửi và hết hạn, số lần nhập sai, đã dùng/vô hiệu hóa. Mỗi lần gửi là một dòng; dòng cũ dùng để đếm giới hạn gửi trong 1 giờ | F01 |
| Danh mục, mặt hàng | `Category` | Danh mục; `ParentId` tạo nhóm danh mục | F04, F06, F13 |
| | `Product` | Dịch vụ và sản phẩm chung một bảng (`Type`); giá, giá khuyến mãi và thời hạn, hệ số phụ thu, thời lượng, tồn kho và ngưỡng cảnh báo | F04–F07, F13, F19 |
| | `ProductImage` | Ảnh phụ của trang chi tiết | F05 |
| | `Banner` | Slider trang chủ, tự hiện/ẩn theo ngày | F19 |
| Báo giá | `SurchargeRule` | Phụ thu theo cân nặng, độ dài lông; phụ thu theo loài | F07, F13 |
| Thú cưng | `Pet` | Hồ sơ bé | F03 |
| | `BreedCareCycle` | Chu kỳ chăm sóc tham khảo theo giống | F22 |
| Groomer | `Groomer`, `GroomerService`, `WorkShift`, `GroomerDayOff` | Groomer, dịch vụ làm được, ca tuần, ngày nghỉ | F08, F14 |
| Đơn hàng | `Order` | Mã đơn, trạng thái, phương thức thanh toán, các khoản tiền, voucher, giao hàng, trạng thái giao, hạn giữ chỗ | F10, F12, F15, F17 |
| | `OrderItem` | Dòng sản phẩm, đơn giá lúc mua | F10 |
| | `Appointment` | Lịch hẹn: groomer, giờ bắt đầu/kết thúc, thông tin bé lúc đặt, giá, giá điều chỉnh, trạng thái | F08, F10, F15 |
| Giỏ hàng | `CartItem` | Giỏ hàng sản phẩm theo tài khoản | F09 |
| Thanh toán | `Payment` | Giao dịch VNPay: mã giao dịch, số tiền, mã phản hồi, trạng thái | F11 |
| Khuyến mãi | `Voucher` | Kiểu giảm, mức giảm, đơn tối thiểu, thời hạn, tổng lượt, lượt mỗi khách, đối tượng | F16 |
| Giao hàng | `ShippingZone` | Nội thành, ngoại thành và phí | F17 |
| Phản hồi | `Review` | Đánh giá 1–5 sao | F18 |
| | `GroomingReport` | Phiếu kết quả sau grooming | F21 |
| Khách hàng | `WishlistItem`, `ProductView` | Yêu thích; đã xem gần đây | F23 |

## 2. Trạng thái

| Enum | Giá trị |
|---|---|
| `OrderStatus` (đơn và lịch hẹn) | ChoThanhToan, DaXacNhan, DaCheckIn, DangThucHien, SanSangDon, HoanTat, DaHuy, KhongDen |
| `DeliveryStatus` (đơn có sản phẩm giao) | ChoLayHang, DangGiao, DaGiao, GiaoThatBai |
| `PaymentMethod` | VNPay, TraTaiTiem, COD |
| `PaymentStatus` | ChoXuLy, ThanhCong, ThatBai |
| `VoucherAudience` | TatCa, KhachMoi (chưa có đơn Hoàn tất) |

## 3. Nguyên tắc thiết kế

1. **Lưu giá tại thời điểm đặt:** `OrderItem.UnitPrice`, `Appointment.Price` và thông tin bé lúc đặt không đổi khi giá hay hồ sơ bé thay đổi sau đó.
2. **Quy tắc giá là dữ liệu:** `Product.SurchargeMultiplier` (0, 1, 2) và bảng `SurchargeRule` thay cho bảng phụ thu viết cứng trong `price-calculator.js`.
3. **Ràng buộc duy nhất:** SKU, mã đơn, mã voucher, mã giao dịch VNPay; mỗi khách một đánh giá cho mỗi mặt hàng trong mỗi đơn; mỗi lịch hẹn một phiếu kết quả; mỗi khách một dòng yêu thích, một dòng đã xem cho mỗi mặt hàng.
4. **Không xóa dây chuyền:** mọi khóa ngoại giữa bảng nghiệp vụ là `Restrict`. "Xóa" sản phẩm, groomer, hồ sơ bé là đặt `IsActive = false`.
5. **Chỉ mục kiểm tra trùng lịch:** `Appointment (GroomerId, StartAt, EndAt)`.

## 4. Dữ liệu mẫu (`Data/Seed/`)

| Tệp | Nội dung | Nguồn |
|---|---|---|
| `products.json` | 15 mặt hàng (7 dịch vụ, 8 sản phẩm), nhóm và danh mục, tồn kho, 2 sản phẩm khuyến mãi | `frontend/js/data/products.js`; tồn kho và giá khuyến mãi là số liệu mẫu |
| `groomers.json` | 3 groomer, dịch vụ làm được, ca tuần, nghỉ trưa | `frontend/js/data/groomers.js` (thông tin mẫu) |
| `surcharges.json` | 8 mức phụ thu cân nặng/lông, phụ thu mèo 50.000 đ | `SURCHARGE_TABLE` trong `price-calculator.js` |
| `shipping-zones.json` | Nội thành 20.000 đ, ngoại thành 35.000 đ | [[nhóm chốt mức phí]] |
| `breed-care.json` | Poodle | Ví dụ trong F22; giống khác bổ sung kèm nguồn |
| `vouchers.json` | PAWCARE10, KHACHMOI | Mã thử nghiệm |
| `banners.json` | 2 banner | Ảnh có sẵn trong `wwwroot/images/pages` |

Kiểm tra sau khi nạp (truy vấn đếm dòng): Products 15, Categories 9, ProductImages 4, Groomers 3, GroomerServices 18, WorkShifts 18, SurchargeRules 9, ShippingZones 2, BreedCareCycles 1, Vouchers 2, Banners 2.
