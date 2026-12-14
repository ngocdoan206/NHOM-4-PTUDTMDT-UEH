# KẾT QUẢ KIỂM THỬ WEBSITE PAWCARE TRÊN SOMEE – 14/12/2026

## 1. Thông tin kiểm thử

- **Người kiểm thử:** Nguyễn Thanh Hà.
- **Ngày kiểm thử:** 14/12/2026.
- **Môi trường:** Website triển khai trên Somee.
- **URL:** http://pawcarenhom04.somee.com/
- **Thiết bị:** Điện thoại di động.
- **Tài khoản kiểm thử:** `khachdemo@pawcare.vn`.
- **Phạm vi:** Giỏ hàng trên điện thoại, gợi ý tìm kiếm và cơ chế khóa tài khoản khi đăng nhập sai nhiều lần.
- **Phương pháp:** Kiểm thử thủ công trên môi trường triển khai thực tế.

## 2. Kết quả kiểm thử chi tiết

### 2.1. Giỏ hàng trên điện thoại

| Mã TC | Nội dung kiểm thử | Kết quả kỳ vọng | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|
| CART-01 | Thêm hai sản phẩm khác nhau vào giỏ hàng | Sản phẩm được thêm đúng tên, hình ảnh và giá | Sản phẩm hiển thị đúng trong giỏ hàng | PASS |
| CART-02 | Tăng số lượng sản phẩm | Số lượng, thành tiền và tổng tiền được cập nhật | Cập nhật chính xác | PASS |
| CART-03 | Giảm số lượng sản phẩm | Thành tiền và tổng tiền giảm tương ứng | Cập nhật chính xác | PASS |
| CART-04 | Xóa sản phẩm khỏi giỏ hàng | Sản phẩm được loại bỏ, tổng tiền được tính lại | Hoạt động đúng | PASS |
| CART-05 | Kiểm tra bố cục giỏ hàng trên điện thoại | Không tràn ngang, không chồng lấn nội dung, các nút dễ thao tác | Giao diện hiển thị phù hợp với màn hình điện thoại | PASS |

**Nhận xét:** Các thao tác cơ bản trên giỏ hàng hoạt động ổn định. Giao diện trên điện thoại đáp ứng yêu cầu hiển thị và tương tác.

### 2.2. Gợi ý tìm kiếm

| Mã TC | Nội dung kiểm thử | Kết quả kỳ vọng | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|
| SEARCH-01 | Nhập từ khóa gồm một ký tự | Chưa hiển thị danh sách gợi ý | Hoạt động đúng theo điều kiện kích hoạt | PASS |
| SEARCH-02 | Nhập từ khóa từ hai ký tự | Hiển thị gợi ý nếu có dữ liệu phù hợp | Danh sách gợi ý xuất hiện | PASS |
| SEARCH-03 | Tìm kiếm bằng từ khóa không dấu | Trả về dịch vụ, sản phẩm có dấu tương ứng | Hiển thị kết quả phù hợp | PASS |
| SEARCH-04 | Kiểm tra số lượng gợi ý | Hiển thị tối đa 6 kết quả | Không vượt quá giới hạn quy định | PASS |
| SEARCH-05 | Chọn một kết quả gợi ý | Điều hướng đến nội dung tương ứng | Điều hướng chính xác | PASS |
| SEARCH-06 | Kiểm tra danh sách gợi ý trên điện thoại | Không tràn ngang hoặc che khuất nội dung cần thiết | Giao diện hiển thị phù hợp | PASS |

**Nhận xét:** Chức năng gợi ý tìm kiếm hỗ trợ người dùng tra cứu dịch vụ và sản phẩm nhanh chóng, bao gồm tìm kiếm bằng tiếng Việt không dấu. Giao diện danh sách gợi ý phù hợp với thiết bị di động.

### 2.3. Khóa tài khoản khi đăng nhập sai

| Mã TC | Nội dung kiểm thử | Kết quả kỳ vọng | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|
| LOCK-01 | Đăng nhập bằng thông tin hợp lệ | Đăng nhập thành công | Đăng nhập thành công | PASS |
| LOCK-02 | Nhập sai mật khẩu 4 lần liên tiếp | Hệ thống từ chối đăng nhập nhưng chưa khóa tài khoản | Hoạt động đúng | PASS |
| LOCK-03 | Nhập sai mật khẩu lần thứ 5 | Tài khoản bị khóa tạm thời trong 15 phút | Tài khoản demo bị khóa trong 15 phút | PASS |
| LOCK-04 | Nhập đúng mật khẩu trong thời gian bị khóa | Hệ thống vẫn từ chối đăng nhập | Tài khoản vẫn bị khóa | PASS |
| LOCK-05 | Đăng nhập đúng sau khi hết thời gian khóa | Tài khoản được mở khóa và đăng nhập bình thường | Đăng nhập thành công trở lại | PASS |

**Nhận xét:** Cơ chế khóa tài khoản tạm thời hoạt động theo quy định 5 lần đăng nhập sai liên tiếp và thời gian khóa 15 phút, góp phần hạn chế hành vi dò tìm mật khẩu.

## 3. Tổng hợp kết quả

| Nhóm chức năng | Tổng số test case | PASS | FAIL |
|---|---:|---:|---:|
| Giỏ hàng trên điện thoại | 5 | 5 | 0 |
| Gợi ý tìm kiếm | 6 | 6 | 0 |
| Khóa tài khoản | 5 | 5 | 0 |
| **Tổng cộng** | **16** | **16** | **0** |

- **Tỷ lệ đạt:** 100%.
- **Lỗi phát sinh trong phạm vi kiểm thử:** Không ghi nhận.

## 4. Kết luận

Ba nhóm chức năng được giao kiểm thử trên môi trường Somee đáp ứng các tiêu chí kiểm tra. Giỏ hàng và gợi ý tìm kiếm hoạt động phù hợp trên điện thoại; cơ chế khóa tài khoản sau 5 lần nhập sai mật khẩu thực hiện đúng quy định bảo mật của hệ thống.

Kết quả kiểm thử chỉ phản ánh các kịch bản và phạm vi được nêu trong tài liệu này tại thời điểm ngày 14/12/2026, không đại diện cho toàn bộ chức năng của website.

Chức năng gửi OTP qua email, thanh toán VNPay và giao diện quản trị không thuộc phạm vi kiểm thử lần này.