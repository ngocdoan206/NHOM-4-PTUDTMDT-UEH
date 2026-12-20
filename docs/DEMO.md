# Dữ liệu demo PawCare

Cập nhật: 19/12/2026. Hướng dẫn chạy kiểm thử trên dữ liệu này: [KIEM_THU.md](KIEM_THU.md).

Chỉ chạy khi môi trường là Development hoặc cấu hình `Seed:Demo:Enabled = true`. Production mặc định không chạy (kể cả seed đánh giá mẫu cũ).

## Cấu hình cần đặt (không ghi giá trị vào repo)

| Khóa | Dùng để |
|---|---|
| `Seed:DemoCustomerPassword` | Mật khẩu chung của các tài khoản demo `@pawcare.test` |
| `Seed:Demo:Enabled` | Đặt `true` nếu muốn chạy demo ngoài Development |

Đặt bằng `dotnet user-secrets set "Seed:DemoCustomerPassword" "<mật khẩu>"` trong thư mục `backend/PawCare.Web`. Chạy `dotnet ef database update` rồi khởi động ứng dụng để seed chạy. Chạy lại nhiều lần không tạo trùng (nhận biết bằng email đuôi `@pawcare.test` và mã đơn `DEMO-...`).

## Tài khoản

| Email | Vai trò | Có gì |
|---|---|---|
| khachmoi@pawcare.test | Khách mới | Chưa có bé, chưa có điểm |
| khachbac@pawcare.test | Khách hạng Bạc | 3 bé: Mochi (Poodle), Miu (mèo lông ngắn, 4 kg), Bơ (Corgi). Ba đơn hàng đã giao, một đơn hàng đang giao. Lịch đã hoàn thành, lịch đã hủy, lịch sắp tới (5 ngày nữa). Điểm dùng được và điểm đang chờ 7 ngày. Một voucher đổi từ điểm, chưa dùng |
| khachvang@pawcare.test | Khách hạng Vàng | 2 bé: Đậu (Shih Tzu), Xám (mèo lông dài). Ba đơn hàng đã giao, một đơn đã hoàn trả để thấy điểm bị thu hồi. Có mã quà hạng Vàng |
| khachdemo@pawcare.vn | Khách đánh giá mẫu | Chỉ tạo khi có `Seed:DemoCustomerPassword`; giữ 5 đánh giá mẫu hiển thị ở trang chủ, gắn với các đơn mã `DEMO-DANHGIA` |

Tài khoản quản trị không nằm trong dữ liệu demo và không được ghi trong tài liệu; người triển khai tự tạo và giữ bí mật.

Điểm và hạng do `LoyaltyService` tính (hằng số trong `LoyaltyRules`), số tiền các đơn suy ra từ ngưỡng hạng. Ngày của lịch sử tính lùi từ hôm nay. Các đơn `DEMO-...` không tính vào doanh thu của Dashboard.

## Kịch bản

| Kịch bản | Bấm vào đâu, thấy gì |
|---|---|
| Nhập tay rồi thêm nhanh bé | Đăng nhập khachmoi. Vào Lộ trình, chọn Chó, giống "Giống khác / giống lai", chọn Nhóm lông, nhập cân nặng 6,5. Bấm "Xem lộ trình", bấm "Đặt lịch ngày này". Bước 1 mở sẵn "Thêm nhanh bé" đã điền loài, giống, cân nặng, lông. Nhập tên bé rồi lưu: bé được chọn ngay, dịch vụ và ngày chọn sẵn |
| Lấy Miu từ hồ sơ | Đăng nhập khachbac. Vào Lộ trình, "Lấy từ hồ sơ bé", chọn Miu, "Xem lộ trình". Bấm "Đặt lịch ngày này": Bước 1 đã chọn sẵn Miu và đúng dịch vụ, giá khớp với mốc |
| Chưa đăng nhập | Ở Lộ trình bấm "Đặt lịch ngày này". Sau khi đăng nhập quay lại đúng bước Đặt lịch với dữ liệu còn nguyên |
| Đặt lịch có voucher rồi hủy | Đăng nhập khachbac, đặt lịch cho Mochi, ở bước xác nhận nhập mã voucher của khách (trang Thành viên). Xác nhận trả tại tiệm, rồi Đơn của tôi, "Hủy đơn": lượt voucher được trả lại |
| Điểm bị thu hồi | Đăng nhập khachvang, vào Thành viên: điểm đã bị thu hồi một phần theo đơn hoàn trả, hạng Vàng vẫn giữ |
| Điểm chờ và dùng được | Đăng nhập khachbac, vào Thành viên: có điểm đang chờ 7 ngày (đơn 3 ngày trước) và điểm dùng được |
| Bé có giống ngoài danh sách | Hồ sơ bé có giống không có trong danh sách thì "Lấy từ hồ sơ bé" để trống ô Giống kèm lời nhắc "Chọn giống để xem lộ trình" |

Kịch bản trên đã được chạy tự động bằng Playwright, kết quả ở `docs/testing/f4-lo-trinh-dat-lich-ket-qua.json` (script: `tests/e2e/f4-lo-trinh-dat-lich.js`).
