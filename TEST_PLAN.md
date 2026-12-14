# Kế hoạch kiểm thử PawCare

## 1. Phạm vi

Kiểm thử 26 chức năng F01–F26 theo tiêu chí nghiệm thu trong [docs/requirements.md](docs/requirements.md). Không kiểm thử tải lớn và không kiểm thử giao dịch tiền thật.

## 2. Ưu tiên theo rủi ro

| Mức | Phần | Vì sao |
|---|---|---|
| Cao | Tính giá, phụ thu, tiền cọc, tiền hoàn | Sai thì khách trả sai tiền |
| Cao | Giữ chỗ và chống trùng lịch | Hai khách cùng một giờ thì một người mất lượt đã đặt |
| Cao | Tồn kho | Bán quá số lượng thì không giao được hàng |
| Cao | Mã giảm giá | Dùng quá lượt làm tiệm mất doanh thu |
| Cao | Thanh toán VNPay | Kết quả trả về đi qua trình duyệt nên có thể bị sửa |
| Trung bình | Tài khoản, phân quyền, dữ liệu cá nhân | Lộ đơn và hồ sơ của người khác |
| Thấp | Trang nội dung, trang trí, hiệu ứng | Lỗi không làm sai tiền hay dữ liệu |

Các phần ở mức Cao được kiểm bằng cả ba lớp nếu có thể, kèm đối chiếu CSDL.

## 3. Môi trường

- Máy phát triển: `http://localhost:5211`, SQL Server LocalDB, Chrome hoặc Chromium.
- Thanh toán: VNPay sandbox.
- Bản triển khai: http://pawcarenhom04.somee.com, chỉ chạy thử các luồng chính.

Cách chạy unit test và Playwright ghi ở [tài liệu cho nhà phát triển](docs/TaiLieuChoNhaPhatTrien.md).

## 4. Các lớp kiểm thử

- **Unit test (xUnit):** 25 test trong `backend/PawCare.Tests`.
- **Playwright:** thao tác như khách thật, đối chiếu CSDL và lưu ảnh. Gồm kịch bản F01–F02 (kết quả ở `tests/e2e/f01-f02-result.json`) và F16–F17 (`tests/e2e/f16-f17.js`).
- **Thủ công:** làm theo test case cho các chức năng còn lại, xem thêm ở khổ màn hình 320, 375, 768 và 1280 px.

Ngoài ba lớp trên có hai nhóm kiểm thử riêng:

- **Tấn công:** giả mạo yêu cầu (CSRF), chèn mã script, truy cập trang quản trị, xem dữ liệu người khác, sửa kết quả thanh toán, dò mã OTP.
- **Tranh chấp đồng thời:** hai khách cùng giữ một giờ, cùng mua món hàng cuối, cùng dùng lượt mã cuối.

## 5. Tiêu chí đạt và tiêu chí dừng

**Đạt** khi mọi test case ở mức Cao đạt, không còn lỗi làm sai tiền, trùng lịch hoặc lộ dữ liệu, `dotnet build` không lỗi và unit test đạt hết. Lỗi nhỏ về giao diện được ghi vào danh sách hạn chế.

**Dừng** kiểm thử để sửa trước khi chạy tiếp khi web không khởi động được, migration lỗi, hoặc một luồng chính (đăng nhập, đặt lịch, đặt hàng) không đi hết được.

## 6. Test case

### 6.1. Test case tiêu biểu

"Đạt" ghi kèm ngày chạy. Test case chạy trước ngày 12/12 cần chạy lại sau các thay đổi của đợt hoàn thiện.

| Mã | Chức năng | Tình huống | Kết quả mong đợi | Kết quả | Nơi lưu kết quả |
|---|---|---|---|---|---|
| TC01 | F01 | Đăng ký đúng thông tin | Chuyển tới trang xác thực email; nhập đúng mã thì đăng nhập; mật khẩu lưu dạng băm | Đạt ngày 04/12, trước khi có bước OTP; cần chạy lại | Báo cáo Chương 4 |
| TC02 | F07 | Báo giá chó 7 kg lông dài, Combo Tắm sấy + Cắt tỉa | Giá combo 280.000 ₫ + phụ thu 280.000 ₫ (140.000 × 2) = 560.000 ₫ | Đạt ngày 14/12 | Kết quả chạy 14/12 |
| TC03 | F07 | Báo giá mèo 3 kg lông ngắn, Tắm sấy | 120.000 ₫ + 0 ₫ phụ thu cân nặng + 50.000 ₫ phụ thu mèo = 170.000 ₫ | Đạt ngày 14/12 | Kết quả chạy 14/12 |
| TC04 | F08 | Chọn ngày hôm nay ở bước chọn giờ | Không hiện giờ sớm hơn 60 phút kể từ lúc này; các giờ theo bước 15 phút | Đạt ngày 14/12 (chạy lúc 00:47) | Kết quả chạy 14/12 |
| TC05 | F08, F16 | Giữ chỗ có áp mã, để quá 10 phút | Đơn chuyển Đã hủy, lượt mã được trả lại | Đạt ngày 09/12 | [F16-13](docs/testing/F16/ket-qua.md) |
| TC06 | F12, F24 | Hủy lịch còn dưới 2 giờ | Hộp xác nhận báo hoàn 0 ₫ và tính 1 lần không đến | Đạt ngày 14/12 | Kết quả chạy 14/12 |
| TC07 | F24 | Tài khoản có 3 lần không đến vào trang đặt lịch | Không giữ chỗ được, hiện thông báo gọi tiệm | Đạt ngày 14/12 | Kết quả chạy 14/12 |
| TC08 | F16 | Mã tổng 1 lượt đã được khách khác dùng | Khách sau bị báo hết lượt | Đạt ngày 09/12 | [F16-09](docs/testing/F16/ket-qua.md) |
| TC09 | F17 | Chọn khu vực Nội thành | Phí giao 20.000 ₫, tổng cập nhật ngay | Đạt ngày 09/12 | [F17-01](docs/testing/F16/ket-qua.md) |
| TC10 | F02 | Tài khoản khách gõ địa chỉ `/Admin` | Chuyển tới trang từ chối truy cập | Đạt ngày 04/12, chạy lại đạt ngày 14/12 | Báo cáo Chương 4, kết quả chạy 14/12 |
| TC11 | F12 | Khách A mở chi tiết đơn của khách B | Trang không tìm thấy (404) | Đạt ngày 14/12 (trả 404) | Kết quả chạy 14/12 |
| TC12 | F11 | Sửa `vnp_Amount` trên đường dẫn VNPay trả về | Báo giao dịch không hợp lệ, đơn không đổi | Đạt ngày 14/12 (báo sai chữ ký, đơn không đổi) | Kết quả chạy 14/12 |
| TC13 | F12 | Gửi POST hủy đơn không kèm mã chống giả mạo | Máy chủ trả 400, đơn không đổi | Đạt ngày 14/12 (trả 400, đơn không đổi) | Kết quả chạy 14/12 |
| TC14 | F01 | Nhập sai mã OTP 5 lần | Mã bị hủy; gửi lại trước 60 giây bị chặn | Đạt ngày 14/12 | Kết quả chạy 14/12 |
| TC15 | F03 | Đặt tên bé là `<script>alert(1)</script>` | Tên hiện dạng chữ, không có hộp thoại | Đạt ngày 14/12 (không có hộp thoại) | Kết quả chạy 14/12 |
| TC16 | F08 | Hai khách giữ cùng giờ, cùng groomer, cùng lúc | Một người giữ được, người kia được gợi ý 3 giờ trống kế tiếp sau giờ đã chọn | Đạt ngày 14/12, 3/3 lần chạy | Kết quả chạy 14/12 |
| TC17 | F10 | Còn 1 sản phẩm, hai khách đặt cùng lúc | Một đơn thành công, tồn kho không âm | Đạt ngày 14/12, 3/3 lần chạy | Kết quả chạy 14/12 |
| TC18 | F16 | Mã còn 1 lượt, hai khách đặt cùng lúc | Chỉ một đơn được giảm, số lượt không vượt giới hạn | Đạt ngày 14/12, 3/3 lần chạy | Kết quả chạy 14/12 |
| TC19 | F02 | Nhập sai mật khẩu 5 lần liên tiếp | Tài khoản bị tạm khóa 15 phút, kể cả khi sau đó nhập đúng | Chưa chạy | — |

"Kết quả chạy 14/12" và "Báo cáo Chương 4" là hồ sơ của báo cáo đồ án, không nằm trong repo.

### 6.2. Kịch bản tự động và ảnh minh chứng

| Mã | Chức năng | Tình huống | Kết quả mong đợi | Kết quả | Nơi lưu kết quả |
|---|---|---|---|---|---|
| E2E-01 đến E2E-08 | F01, F02 | Đăng ký để trống, sai định dạng, đúng, email trùng; đăng nhập sai, khách, Admin; đăng xuất | Đúng thông báo và đúng quyền theo quy tắc tại ngày chạy | 8/8 đạt ngày 04/12; quy tắc mật khẩu và đăng ký đã đổi sau đó | [f01-f02-result.json](tests/e2e/f01-f02-result.json) |
| F01-01 đến F01-07 | F01 | Ảnh chụp các trường hợp nhập form đăng ký và bảng tài khoản | Báo lỗi đúng ô; mật khẩu lưu dạng băm | Có ảnh minh chứng | [docs/testing/F01/](docs/testing/F01/) |
| F16-01 đến F16-14 | F16, F11 | Áp mã, hết lượt, hết hạn, trả lượt, số tiền gửi VNPay | Giảm đúng tiền, từ chối đúng lý do | Đạt ngày 09/12 | [ket-qua.md](docs/testing/F16/ket-qua.md) |
| F17-01 đến F17-04 | F17 | Nội thành, ngoại thành, lịch hẹn, đơn COD | Phí 20.000 ₫, 35.000 ₫, 0 ₫; trạng thái chờ lấy hàng | Đạt ngày 09/12 | [ket-qua.md](docs/testing/F16/ket-qua.md) |

### 6.3. Chức năng chưa có test case ghi lại

F04, F05, F06, F09, F13, F14, F15, F18, F19, F20, F21, F22, F23, F25 và F26 được kiểm thử thủ công theo tiêu chí nghiệm thu, repo chưa lưu kết quả. [Cần Nghi xác nhận: bổ sung bảng kết quả kiểm thử thủ công cho các chức năng này]
