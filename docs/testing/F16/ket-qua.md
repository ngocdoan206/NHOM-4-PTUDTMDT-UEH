# Kết quả kiểm thử F16 Voucher và F17 Phí giao hàng

- Ngày chạy: 02:07:07 9/12/2026
- Môi trường: http://localhost:5211 (LocalDB), Playwright Chromium, viewport 1366×768, ảnh fullPage
- Script: `tests/e2e/f16-f17.js`
- Tài khoản: khách A–D tự đăng ký (test-f16-a…d@pawcare.test); Admin đọc từ user-secrets qua biến môi trường
- CSDL: chỉ dùng sqlcmd trên LocalDB để đọc UsedCount, chuyển đơn sang Hoàn tất (bước 10), đặt HoldExpiresAt về quá khứ (bước 13)
- Ảnh có dải nền vàng: số liệu đọc từ CSDL do script chèn vào trang trước khi chụp (không phải giao diện thật)
- Tổng: **18/18 bước đạt**

## F16 Voucher

| Bước | Thao tác | Kết quả mong đợi | Kết quả | Ảnh |
|---|---|---|---|---|
| F16-01 | Khách A, giỏ "Thức ăn hạt cho chó" × 3, áp PAWCARE10, khu vực Ngoại thành | Giảm 38.700 ₫, tổng 383.300 ₫ | **Đạt**: "Áp mã PAWCARE10: giảm 38.700 ₫."; giảm −38.700 ₫, phí giao 35.000 ₫, tổng 383.300 ₫ | [F16-01-ap-ma-dat-hang-dat.png](F16-01-ap-ma-dat-hang-dat.png) |
| F16-02 | Khách A đặt hàng COD với PAWCARE10 | Đặt thành công; đơn lưu giảm 38.700 ₫, tổng 383.300 ₫; UsedCount PAWCARE10 tăng 1 | **Đạt**: Đơn PC261209146403, Discount 38700, Total 383300; UsedCount 0 → 1 | [F16-02-dat-cod-tang-luot-dat.png](F16-02-dat-cod-tang-luot-dat.png) |
| F16-03 | Khách A tạo đơn mới, áp lại PAWCARE10 | Báo hết lượt của khách, giảm 0 ₫ | **Đạt**: "Bạn đã dùng hết lượt của mã giảm giá này."; giảm 0 ₫ | [F16-03-khach-het-luot-loi.png](F16-03-khach-het-luot-loi.png) |
| F16-04 | Khách A áp mã ABC123 | Báo mã không tồn tại | **Đạt**: "Mã giảm giá không tồn tại."; giảm 0 ₫ | [F16-04-ma-khong-ton-tai-loi.png](F16-04-ma-khong-ton-tai-loi.png) |
| F16-05 | Khách B, giỏ "Pate cho mèo" × 1 (25.000 ₫), áp PAWCARE10 | Báo chưa đạt giá trị tối thiểu 200.000 ₫ | **Đạt**: "Đơn chưa đạt giá trị tối thiểu 200.000 ₫ để dùng mã."; giảm 0 ₫ | [F16-05-chua-du-toi-thieu-loi.png](F16-05-chua-du-toi-thieu-loi.png) |
| F16-06 | Admin tạo mã " tet2027 " rồi tạo lại "TET2027" | Lần 1 tạo được TET2027 (viết hoa); lần 2 báo mã đã tồn tại | **Đạt**: Lần 1: "Đã tạo mã TET2027."; lần 2: "Mã TET2027 đã tồn tại."; số dòng TET2027 trong CSDL: 1 | [F16-06-admin-tao-ma-trung-loi.png](F16-06-admin-tao-ma-trung-loi.png) |
| F16-07 | Admin tắt TET2027; khách B áp TET2027 | Báo mã đã bị tắt | **Đạt**: "Mã giảm giá đã bị tắt."; giảm 0 ₫ | [F16-07-ma-da-tat-loi.png](F16-07-ma-da-tat-loi.png) |
| F16-08 | Admin tạo HETHAN có ngày kết thúc hôm qua; khách B áp HETHAN | Báo mã đã hết hạn | **Đạt**: Admin: "Đã tạo mã HETHAN."; khách: "Mã giảm giá đã hết hạn." | [F16-08-ma-het-han-loi.png](F16-08-ma-het-han-loi.png) |
| F16-09 | Admin tạo MOTLUOT (tổng 1 lượt); khách B đặt COD với MOTLUOT; khách C áp MOTLUOT | Khách B đặt thành công; khách C bị báo mã đã hết lượt dùng | **Đạt**: Admin: "Đã tạo mã MOTLUOT."; B áp: "Áp mã MOTLUOT: giảm 10.000 ₫.", đặt thành công; UsedCount MOTLUOT 1; C: "Mã giảm giá đã hết lượt dùng." | [F16-09-het-tong-luot-loi.png](F16-09-het-tong-luot-loi.png) |
| F16-10 | Chuyển đơn COD của khách A sang Hoàn tất (Status = 6); khách A áp KHACHMOI | Báo mã chỉ dành cho khách mới | **Đạt**: "Mã giảm giá chỉ dành cho khách mới (chưa có đơn hoàn tất)."; giảm 0 ₫ | [F16-10-khong-phai-khach-moi-loi.png](F16-10-khong-phai-khach-moi-loi.png) |
| F16-11 | Khách D đặt lịch "Combo Tắm sấy + Cắt tỉa" (280.000 ₫), trang giữ chỗ áp PAWCARE10 | Tạm tính 280.000 ₫, Giảm giá −28.000 ₫ (mã PAWCARE10), Phí giao 0 ₫, Tổng 252.000 ₫ | **Đạt**: Đơn #2078: GroomerLinh Ngày10/12/2026 Giờ08:00 – 10:00 BéMochi Dịch vụ 08:00 – 10:00: Combo Tắm sấy + Cắt tỉa Tạm tính280.000 ₫ Giảm giá −28.000 ₫ (mã PAWCARE10) Phí giao hàng0 ₫ (dịch vụ tại tiệm) Tổng cộng252.000 ₫; UsedCount 1 → 2 | [F16-11-ap-ma-dat-lich-dat.png](F16-11-ap-ma-dat-lich-dat.png) |
| F16-12 | Khách D bấm "Bỏ giữ chỗ" | Đơn chuyển Đã hủy; UsedCount PAWCARE10 giảm lại 1 | **Đạt**: Status 7; UsedCount 2 → 1 | [F16-12-bo-giu-cho-tra-luot-dat.png](F16-12-bo-giu-cho-tra-luot-dat.png) |
| F16-13 | Khách D giữ chỗ lại, áp PAWCARE10, đặt HoldExpiresAt về quá khứ, chờ tác vụ dọn giữ chỗ (1 phút/lần) | Đơn tự chuyển Đã hủy; UsedCount PAWCARE10 giảm lại 1 | **Đạt**: Đơn #2079: Status 7; UsedCount 2 → 1 | [F16-13-het-han-tra-luot-dat.png](F16-13-het-han-tra-luot-dat.png) |
| F16-14 | Khách C (Thức ăn hạt × 2 = 258.000 ₫), Nội thành, áp PAWCARE10, đặt VNPay, bấm "Thanh toán VNPay", chọn "Thẻ nội địa" (không nhập thẻ) | Tổng 252.200 ₫ (258.000 − 25.800 + 20.000); yêu cầu gửi VNPay có vnp_Amount = 25220000; trang VNPay sandbox hiện 252.200 VND | **Đạt**: Chạy lại riêng bước này (lần chạy đầu script chưa đọc được số tiền vì trang đầu của VNPay sandbox không hiện số tiền): Dùng lại đơn đang chờ thanh toán PC261209075924: giảm 25.800 ₫, tổng 252.200 ₫; vnp_Amount=25220000; trang VNPay hiện 252.200 VND | [F16-14-vnpay-dung-so-tien-dat.png](F16-14-vnpay-dung-so-tien-dat.png) |

## F17 Phí giao hàng

| Bước | Thao tác | Kết quả mong đợi | Kết quả | Ảnh |
|---|---|---|---|---|
| F17-01 | Khách A ở trang Đặt hàng chọn khu vực Nội thành | Phí giao 20.000 ₫, tổng 407.000 ₫ (387.000 + 20.000) | **Đạt**: Phí giao 20.000 ₫, tổng 407.000 ₫ | [F17-01-noi-thanh-20000-dat.png](../F17/F17-01-noi-thanh-20000-dat.png) |
| F17-02 | Khách A đổi sang khu vực Ngoại thành | Phí giao 35.000 ₫, tổng 422.000 ₫ (387.000 + 35.000) | **Đạt**: Phí giao 35.000 ₫, tổng 422.000 ₫ | [F17-02-ngoai-thanh-35000-dat.png](../F17/F17-02-ngoai-thanh-35000-dat.png) |
| F17-04 | Khách A mở chi tiết đơn COD vừa đặt | Trạng thái giao "Chờ lấy hàng", phí giao 35.000 ₫ | **Đạt**: Có "Chờ lấy hàng", phí giao 35.000 ₫ | [F17-04-cod-cho-lay-hang-dat.png](../F17/F17-04-cod-cho-lay-hang-dat.png) |
| F17-03 | Trang giữ chỗ lịch hẹn của khách D | Phí giao hàng 0 ₫ (dịch vụ tại tiệm) | **Đạt**: Hiện "Phí giao hàng 0 ₫ (dịch vụ tại tiệm)" | [F17-03-lich-hen-phi-giao-0-dat.png](../F17/F17-03-lich-hen-phi-giao-0-dat.png) |
