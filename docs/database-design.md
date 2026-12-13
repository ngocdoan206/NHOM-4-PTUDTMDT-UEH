# Thiết kế cơ sở dữ liệu – PawCare

> Migration: `NenTang_Models` (30/11/2026), `BoSung_YeuCauV2` (30/11/2026), `B2_DatLichNhieuBe` (12/12/2026). Model nằm trong `backend/PawCare.Web/Models/`, mỗi lớp và thuộc tính có chú thích tiếng Việt. ERD: [[chèn ảnh xuất từ SSMS hoặc EF Core Power Tools]].

## 1. Danh sách bảng

| Nhóm | Bảng | Nội dung chính | Yêu cầu |
|---|---|---|---|
| Tài khoản | AspNetUsers (`ApplicationUser`) | Tài khoản Identity, thêm Họ tên, ngày tạo | F01, F02 |
| Danh mục, mặt hàng | `Category` | Danh mục; `ParentId` tạo nhóm danh mục | F04, F06, F13 |
| | `Product` | Dịch vụ và sản phẩm chung một bảng (`Type`); giá, giá khuyến mãi và thời hạn, hệ số phụ thu, thời lượng, thành phần dịch vụ (`ThanhPhan`), tồn kho và ngưỡng cảnh báo | F04–F07, F13, F19 |
| | `ProductImage` | Ảnh phụ của trang chi tiết | F05 |
| | `Banner` | Slider trang chủ, tự hiện/ẩn theo ngày | F19 |
| Báo giá | `SurchargeRule` | Phụ thu theo cân nặng, độ dài lông; phụ thu theo loài | F07, F13 |
| Thú cưng | `Pet` | Hồ sơ bé | F03 |
| | `BreedCareCycle` | Chu kỳ chăm sóc tham khảo theo giống | F22 |
| Groomer | `Groomer`, `GroomerService`, `WorkShift`, `GroomerDayOff` | Groomer, dịch vụ làm được, ca tuần, ngày nghỉ | F08, F14 |
| Đơn hàng | `Order` | Mã đơn, trạng thái, phương thức thanh toán, các khoản tiền, voucher, giao hàng, trạng thái giao, hạn giữ chỗ, cách xếp các bé (`CachXep`) | F10, F12, F15, F17 |
| | `OrderItem` | Dòng sản phẩm, đơn giá lúc mua | F10 |
| | `Appointment` | Lịch hẹn, mỗi cặp (bé, dịch vụ) một dòng: groomer, giờ bắt đầu/kết thúc, thông tin bé lúc đặt, giá, giá điều chỉnh, trạng thái | F08, F10, F15 |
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
| `CachXep` (`Orders.CachXep`) | CungLuc = 1, NoiTiep = 2 (mặc định, gồm cả đơn cũ) |
| `ThanhPhanDichVu` (`Products.ThanhPhan`, cờ bit) | KhongCo = 0, Tam = 1, CatTia = 2, Tai = 4, Mong = 8; dịch vụ combo cộng nhiều cờ |

## 3. Nguyên tắc thiết kế

1. **Lưu giá tại thời điểm đặt:** `OrderItem.UnitPrice`, `Appointment.Price` và thông tin bé lúc đặt không đổi khi giá hay hồ sơ bé thay đổi sau đó.
2. **Quy tắc giá là dữ liệu:** `Product.SurchargeMultiplier` (0, 1, 2) và bảng `SurchargeRule` thay cho bảng phụ thu viết cứng trong `price-calculator.js`.
3. **Ràng buộc duy nhất:** SKU, mã đơn, mã voucher, mã giao dịch VNPay; mỗi khách một đánh giá cho mỗi mặt hàng trong mỗi đơn; mỗi lịch hẹn một phiếu kết quả; mỗi khách một dòng yêu thích, một dòng đã xem cho mỗi mặt hàng.
4. **Không xóa dây chuyền:** mọi khóa ngoại giữa bảng nghiệp vụ là `Restrict`. "Xóa" sản phẩm, groomer, hồ sơ bé là đặt `IsActive = false`.
5. **Chỉ mục kiểm tra trùng lịch:** `Appointment (GroomerId, StartAt, EndAt)`.
6. **Giữ chỗ trong một giao dịch:** khóa dòng tài khoản và các groomer liên quan (`UPDLOCK`), kiểm tra lại giờ trống rồi mới ghi cả lần hẹn.

## 4. Dữ liệu mẫu (`Data/Seed/`)

| Tệp | Nội dung | Nguồn |
|---|---|---|
| `products.json` | 15 mặt hàng (7 dịch vụ, 8 sản phẩm), nhóm và danh mục, tồn kho, 2 sản phẩm khuyến mãi, thành phần của 7 dịch vụ | `frontend/js/data/products.js`; tồn kho và giá khuyến mãi là số liệu mẫu |
| `groomers.json` | 3 groomer, dịch vụ làm được, ca tuần, nghỉ trưa | `frontend/js/data/groomers.js` (thông tin mẫu) |
| `surcharges.json` | 8 mức phụ thu cân nặng/lông, phụ thu mèo 50.000 đ | `SURCHARGE_TABLE` trong `price-calculator.js` |
| `shipping-zones.json` | Nội thành 20.000 đ, ngoại thành 35.000 đ | [[nhóm chốt mức phí]] |
| `breed-care.json` | Poodle | Ví dụ trong F22; giống khác bổ sung kèm nguồn |
| `vouchers.json` | PAWCARE10, KHACHMOI | Mã thử nghiệm |
| `banners.json` | 2 banner | Ảnh có sẵn trong `wwwroot/images/pages` |

Kiểm tra sau khi nạp (truy vấn đếm dòng): Products 15, Categories 9, ProductImages 4, Groomers 3, GroomerServices 18, WorkShifts 18, SurchargeRules 9, ShippingZones 2, BreedCareCycles 1, Vouchers 2, Banners 2.

## 5. Dự kiến – chờ đối chiếu migration

> Đối chiếu tên cột sau khi Bước 3, 4, 5 gộp vào main.

Các dữ liệu dưới đây cần cho chức năng đã chốt nhưng chưa có trong Model và migration hiện tại. Tên bảng, tên cột và kiểu dữ liệu sẽ ghi sau khi có migration.

| Nhóm chức năng | Dữ liệu cần lưu hoặc cần xem xét | Yêu cầu |
|---|---|---|
| Lỡ hẹn, cọc, hoàn cọc | Số lần không đến của tài khoản; tiền cọc, số đã trả và tiền hoàn của đơn; thời điểm tự nhả và việc Admin hoàn tác "Không đến" trong 24 giờ | F12, F24 |
| Danh sách chờ tại quầy | Khách và bé đang chờ | F15 |
| Xác thực email khi đăng ký | Mã OTP, thời hạn, số lần nhập sai, số lần gửi | F01 |
| Lấy tại tiệm | Cách nhận hàng, hạn giữ hàng, trạng thái Chờ lấy / Đã lấy, trạng thái Chờ hoàn | F10, F15, F17 |
| Trang nội dung, trợ lý | Chưa xác định có cần lưu trong CSDL hay không | F25, F26 |
