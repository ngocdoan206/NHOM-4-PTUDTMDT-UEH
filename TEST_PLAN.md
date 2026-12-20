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

- **Unit test (xUnit):** ngày 15/12/2026: 25 test trong `backend/PawCare.Tests`; từ 12/2026: 156 phương thức kiểm thử, 240 ca, gồm kiểm thử tích hợp trên LocalDB riêng và kiểm thử Migrate. Cách chạy: [docs/TaiLieuChoNhaPhatTrien.md](docs/TaiLieuChoNhaPhatTrien.md), mục Kiểm thử.
- **Playwright:** thao tác như khách thật, đối chiếu CSDL và lưu ảnh. Gồm kịch bản F01–F02 (kết quả ở `tests/e2e/f01-f02-result.json`) và F16–F17 (`tests/e2e/f16-f17.js`); từ 12/2026 thêm kịch bản Lộ trình và Đặt lịch `tests/e2e/f4-lo-trinh-dat-lich.js`.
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
| TC01 | F01 | Đăng ký đúng thông tin | Chuyển tới trang xác thực email; nhập đúng mã thì đăng nhập; mật khẩu lưu dạng băm | Đạt ngày 14/12 (chuyển tới trang xác thực, nhập đúng mã thì đăng nhập, mật khẩu và mã OTP lưu dạng băm) | Báo cáo Chương 4, kết quả chạy 14/12 |
| TC02 | F07 | Báo giá chó 7 kg lông dài, Combo Tắm sấy + Cắt tỉa | Giá combo 280.000 ₫ + phụ thu 280.000 ₫ (140.000 × 2) = 560.000 ₫ | Đạt ngày 14/12 | Kết quả chạy 14/12 |
| TC03 | F07 | Báo giá mèo 3 kg lông ngắn, Tắm sấy | 120.000 ₫ + 0 ₫ phụ thu cân nặng + 50.000 ₫ phụ thu mèo = 170.000 ₫ | Đạt ngày 14/12 | Kết quả chạy 14/12 |
| TC04 | F08 | Chọn ngày hôm nay ở bước chọn giờ | Không hiện giờ sớm hơn 60 phút kể từ lúc này; các giờ theo bước 15 phút | Đạt ngày 14/12 (chạy lúc 00:47) | Kết quả chạy 14/12 |
| TC05 | F08, F16 | Giữ chỗ có áp mã, để quá 10 phút | Đơn chuyển Đã hủy, lượt mã được trả lại | Đạt ngày 14/12 (đơn tự hủy sau 10,5 phút, lượt mã được trả lại) | Kết quả chạy 14/12 |
| TC06 | F12, F24 | Hủy lịch còn dưới 2 giờ | Hộp xác nhận báo hoàn 0 ₫ và tính 1 lần không đến | Đạt ngày 14/12 | Kết quả chạy 14/12 |
| TC07 | F24 | Tài khoản có 3 lần không đến vào trang đặt lịch | Không giữ chỗ được, hiện thông báo gọi tiệm | Đạt ngày 14/12 | Kết quả chạy 14/12 |
| TC08 | F16 | Mã tổng 1 lượt đã được khách khác dùng | Khách sau bị báo hết lượt | Đạt ngày 14/12 (khách sau bị báo mã đã hết lượt dùng) | Kết quả chạy 14/12 |
| TC09 | F17 | Chọn khu vực Nội thành | Phí giao 20.000 ₫, tổng cập nhật ngay | Đạt ngày 14/12 (phí giao 20.000 ₫, tổng 407.000 ₫) | Kết quả chạy 14/12 |
| TC10 | F02 | Tài khoản khách gõ địa chỉ `/Admin` | Chuyển tới trang từ chối truy cập | Đạt ngày 04/12, chạy lại đạt ngày 14/12 | Báo cáo Chương 4, kết quả chạy 14/12 |
| TC11 | F12 | Khách A mở chi tiết đơn của khách B | Trang không tìm thấy (404) | Đạt ngày 14/12 (trả 404) | Kết quả chạy 14/12 |
| TC12 | F11 | Sửa `vnp_Amount` trên đường dẫn VNPay trả về | Báo giao dịch không hợp lệ, đơn không đổi | Đạt ngày 14/12 (báo sai chữ ký, đơn không đổi) | Kết quả chạy 14/12 |
| TC13 | F12 | Gửi POST hủy đơn không kèm mã chống giả mạo | Máy chủ trả 400, đơn không đổi | Đạt ngày 14/12 (trả 400, đơn không đổi) | Kết quả chạy 14/12 |
| TC14 | F01 | Nhập sai mã OTP 5 lần | Mã bị hủy; gửi lại trước 60 giây bị chặn | Đạt ngày 14/12 | Kết quả chạy 14/12 |
| TC15 | F03 | Đặt tên bé là `<script>alert(1)</script>` | Tên hiện dạng chữ, không có hộp thoại | Đạt ngày 14/12 (không có hộp thoại) | Kết quả chạy 14/12 |
| TC16 | F08 | Hai khách giữ cùng giờ, cùng groomer, cùng lúc | Một người giữ được, người kia được gợi ý 3 giờ trống kế tiếp sau giờ đã chọn | Đạt ngày 14/12, 3/3 lần chạy | Kết quả chạy 14/12 |
| TC17 | F10 | Còn 1 sản phẩm, hai khách đặt cùng lúc | Một đơn thành công, tồn kho không âm | Đạt ngày 14/12, 3/3 lần chạy | Kết quả chạy 14/12 |
| TC18 | F16 | Mã còn 1 lượt, hai khách đặt cùng lúc | Chỉ một đơn được giảm, số lượt không vượt giới hạn | Đạt ngày 14/12, 3/3 lần chạy | Kết quả chạy 14/12 |
| TC19 | F02 | Nhập sai mật khẩu 5 lần liên tiếp | Tài khoản bị tạm khóa 15 phút, kể cả khi sau đó nhập đúng | Đạt ngày 14/12 (lần sai thứ 5 báo tạm khóa; nhập đúng khi đang khóa vẫn bị chặn) | Kết quả chạy 14/12 |

"Kết quả chạy 14/12" và "Báo cáo Chương 4" là hồ sơ của báo cáo đồ án, không nằm trong repo.

### 6.2. Kịch bản tự động và ảnh minh chứng

| Mã | Chức năng | Tình huống | Kết quả mong đợi | Kết quả | Nơi lưu kết quả |
|---|---|---|---|---|---|
| E2E-01 đến E2E-08 | F01, F02 | Đăng ký để trống, sai định dạng, đúng, email trùng; đăng nhập sai, khách, Admin; đăng xuất | Đúng thông báo và đúng quyền theo quy tắc tại ngày chạy | 8/8 đạt ngày 04/12; quy tắc mật khẩu và đăng ký đã đổi sau đó | [f01-f02-result.json](tests/e2e/f01-f02-result.json) |
| F01-01 đến F01-07 | F01 | Ảnh chụp các trường hợp nhập form đăng ký và bảng tài khoản | Báo lỗi đúng ô; mật khẩu lưu dạng băm | Có ảnh minh chứng | [docs/testing/F01/](docs/testing/F01/) |
| F16-01 đến F16-14 | F16, F11 | Áp mã, hết lượt, hết hạn, trả lượt, số tiền gửi VNPay | Giảm đúng tiền, từ chối đúng lý do | Đạt ngày 09/12 | [ket-qua.md](docs/testing/F16/ket-qua.md) |
| F17-01 đến F17-04 | F17 | Nội thành, ngoại thành, lịch hẹn, đơn COD | Phí 20.000 ₫, 35.000 ₫, 0 ₫; trạng thái chờ lấy hàng | Đạt ngày 09/12 | [ket-qua.md](docs/testing/F16/ket-qua.md) |

### 6.3. Kết quả kiểm thử thủ công các chức năng còn lại

Ngày chạy: 14/12/2026. Người chạy: nhóm. Môi trường: localhost, SQL Server LocalDB (cơ sở dữ liệu demo), Chromium, VNPay sandbox. Tiêu chí lấy từ [requirements.md](docs/requirements.md). Ảnh minh chứng nằm trong thư mục minh chứng của nhóm, không đưa vào repo.

| Mã | Chức năng | Tiêu chí đã kiểm | Kết quả thực tế | Đạt/Không đạt | Ảnh minh chứng |
|---|---|---|---|---|---|
| F04 | Xem danh sách dịch vụ & sản phẩm | Tách Dịch vụ/Sản phẩm; ảnh, tên, giá, đánh giá; giá giảm, giá gạch, % giảm; nút Thêm vào giỏ; nhãn sắp hết | Có đủ hai phần; mức giảm 14%, 12%, 19% kèm giá gạch; 8 thẻ sản phẩm đều có nút Thêm vào giỏ; hiện "Sắp hết · còn 8/3/4" | Đạt | F04-danh-sach.jpg |
| F05 | Xem chi tiết dịch vụ & sản phẩm | Mô tả, ảnh; chọn số lượng hoặc Đặt lịch ngay; báo sắp hết; sản phẩm liên quan | Đủ các mục; ô số lượng giới hạn theo tồn kho; dịch vụ có bảng phụ thu tham chiếu; trang chi tiết ghi "Sắp hết hàng · 3 sản phẩm"; quy trình và thành phần còn là câu "chưa được cấu hình" | Đạt | F05-chi-tiet-san-pham.jpg, F05-chi-tiet-sap-het.jpg, F05-chi-tiet-dich-vu.jpg |
| F06 | Tìm kiếm & lọc | Đúng từ khóa; tự lọc; ít nhất 5 bộ lọc, kết hợp được; gợi ý từ 2 ký tự, tối đa 6 mục, gõ không dấu | "thuc an" và "thức ăn" cùng ra 2 kết quả; "xyzabc" ra 0; kết hợp loại, loài, danh mục, giá ra 1; dịch vụ từ 4 sao ra 5; danh sách tự lọc; gợi ý chạy đúng | Đạt | F06-loc-san-pham-meo.jpg, F06-loc-dich-vu-4-sao.jpg |
| F09 | Quản lý giỏ hàng | Thêm không tải lại trang; xem, sửa (1–99), xóa; giá đang áp dụng, tạm tính do máy chủ; gợi ý bổ sung | Đúng; nhập 100 cho món còn 56 thì về 56; máy chủ kiểm tra 1–99 và tồn kho; giá khuyến mãi được áp; gợi ý không trùng món trong giỏ | Đạt | F09-gio-hang-goi-y.jpg |
| F13 | Quản lý dịch vụ & sản phẩm | Thêm, sửa, xóa, ẩn/hiện; tải ảnh; quy tắc giá dịch vụ | Thêm sản phẩm kèm ảnh, sửa, ẩn/hiện, xóa có hỏi xác nhận đều chạy; dịch vụ đặt được giá cố định hoặc theo cân nặng, hệ số | Đạt | F13-them-san-pham.jpg, F13-gia-dich-vu.jpg |
| F14 | Quản lý groomer & lịch làm việc | Thêm groomer, ca làm, ngày nghỉ; không trùng ca; ca làm là đầu vào khi đặt lịch | Mỗi thứ chỉ nhập được một ca nên không trùng ca; chặn ngày nghỉ đang có lịch và ca dưới 1 giờ; thêm ngày nghỉ được; giờ trống khi đặt lịch theo ca | Đạt | F14-chan-ngay-nghi-co-lich.jpg, F14-chan-ca-duoi-1-gio.jpg |
| F15 | Quản lý đơn & lịch hẹn | Lọc trạng thái, ngày; lịch ngày/tuần, kéo thả không trùng; đúng trình tự trạng thái; tự Không đến và hoàn tác; đơn lấy tại tiệm, quá hạn; điều chỉnh giá; tại quầy; danh sách chờ | Các thao tác đúng; kéo trùng giờ bị trả về kèm lý do; quá 15 phút tự Không đến, hoàn tác được (*); quá hạn lấy có nhãn, hủy thì tồn kho 14 lên 15 (*); hoàn cọc ghi "Đã hoàn tiền" | Đạt | F15-lich-tuan.jpg, F15-keo-trung-bi-tra.jpg, F15-tu-dong-khong-den.jpg, F15-hoan-tac-khong-den.jpg, F15-qua-han-lay.jpg |
| F18 | Đánh giá dịch vụ & sản phẩm | Chỉ người đã mua/dùng được đánh giá; hiện điểm trung bình | Người có đơn hoàn tất đánh giá được, không đánh giá lại lần hai; người chưa mua không có form; trang chi tiết hiện 4,0 | Đạt | F18-danh-gia.jpg |
| F19 | Trang chủ | Banner, flash sale đếm ngược, các khối; tải dưới 2 giây; điều hướng nhanh | Đủ banner, đồng hồ, các khối, liên kết nhanh; trên localhost tải xong sau khoảng 0,7 giây | Đạt | F19-trang-chu.jpg |
| F20 | Xem Dashboard | Số liệu, biểu đồ Chart.js, việc cần xử lý; lọc Ngày/Tuần/Tháng | Số liệu và biểu đồ đổi theo Ngày, Tuần, Tháng | Đạt | F20-dashboard.jpg, F20-dashboard-thang.jpg |
| F21 | Phiếu kết quả grooming | Phiếu gắn với lịch hẹn; khách xem trong lịch sử làm đẹp | Lưu được phiếu cho lịch; khách thấy ở lịch sử của bé. Buổi nhiều dịch vụ chỉ lập phiếu ở dịch vụ cuối | Đạt | F21-phieu-ket-qua.jpg, F21-lich-su-lam-dep-Mun.jpg |
| F22 | Lộ trình chăm sóc | Chu kỳ theo loài/giống; mốc kế tiếp, lộ trình 90 ngày, chi phí theo tháng; giá như trang Báo giá | Poodle 7 kg: tắm 14 ngày, cắt tỉa 28 ngày; 90 ngày 2.460.000 đ, chia theo tháng; khách chưa đăng nhập dùng được | Đạt | F22-lo-trinh-poodle.jpg |
| F23 | Yêu thích và đã xem | Thả/bỏ tim đổi ngay; danh sách riêng từng khách; đã xem tối đa 8 | Tim đổi không tải lại trang; bỏ thích giữ được sau khi tải lại; mỗi tài khoản một danh sách; đã xem dừng ở 8 | Đạt | F23-yeu-thich-da-xem.jpg, F23-bo-yeu-thich.jpg |
| F25 | Trang nội dung | Mở không cần đăng nhập; chân trang dẫn tới chính sách và câu hỏi thường gặp | Câu hỏi thường gặp và 7 trang chính sách mở được; chân trang 4 cột có liên kết; trang Giới thiệu có phần groomer | Đạt | F25-hoi-dap.jpg, F25-chinh-sach.jpg, F25-chan-trang.jpg, F25-gioi-thieu-groomer.jpg |
| F26 | Trợ lý PawCare | Giá, giờ trống như máy chủ; chỉ trả lời đơn của mình; 30 yêu cầu mỗi phút | Báo giá 180.000 đ khớp trang Báo giá; có giờ trống gần nhất; khách chưa đăng nhập được mời đăng nhập; yêu cầu thứ 31 nhận mã 429 | Đạt | F26-tro-ly-bao-gia-gio-trong.jpg, F26-tro-ly-don-cua-toi.jpg, F26-gioi-han-30-yeu-cau.jpg |

(*) Tình huống quá giờ được dựng bằng cách sửa mốc giờ trong CSDL demo, không chờ thời gian thật.

### 6.4. Kết quả chạy lại sau ngày nộp báo cáo

Các bảng 6.1–6.3 là kết quả ngày 14/12/2026 và giữ nguyên làm lịch sử. Phần này ghi kết quả chạy sau đó.

| Ngày chạy | Phạm vi | Kết quả |
|---|---|---|
| 20/12/2026 | `dotnet build backend/PawCare.slnx --no-incremental` | 0 lỗi, 16 cảnh báo |
| 20/12/2026 | `dotnet test backend/PawCare.slnx` (xUnit, môi trường LocalDB) | Đạt 216/216, không ca bị bỏ qua |
| 19/12/2026 | Kịch bản Playwright `tests/e2e/f4-lo-trinh-dat-lich.js` (Lộ trình và Đặt lịch) | 32 bước đều đạt; kết quả ở `docs/testing/f4-lo-trinh-dat-lich-ket-qua.json` |
| 20/12/2026 (sau rà soát web) | `dotnet build backend/PawCare.slnx --no-incremental` | 0 lỗi, 4 cảnh báo (đều là NU1902 của gói Identity, chưa nâng gói) |
| 20/12/2026 (khách demo) | `dotnet test backend/PawCare.slnx` | Đạt 240/240 ca (156 phương thức), thêm 12 ca: mã giảm giá demo, khachdemo đủ bé/điểm/voucher, cờ `Seed:KhachDemo:Enabled` (chỉ nạp phần khachdemo, không tạo tài khoản, chạy lại không nhân đôi, hạng Bạc giữ sau khi tính lại) |
| 20/12/2026 (sau rà soát web) | `dotnet test backend/PawCare.slnx` | Đạt 228/228 ca (144 phương thức), thêm 12 ca: SEO, một thẻ h1 ở trang tài khoản, đặt bé song song |
| 20/12/2026 | axe-core (WCAG 2 A và AA) trên 20 trang công khai, khổ 1280 và 390 px, có sản phẩm đang flash sale | 0 lỗi, gồm 0 lỗi tương phản (trước khi đổi màu nhãn Flash sale: 1 lỗi ở `/Products`) |
| 20/12/2026 | Kịch bản Playwright `tests/e2e/f4-lo-trinh-dat-lich.js` trên CSDL LocalDB tạm, kèm axe | 32/32 bước đạt |

Thay đổi so với kết quả cũ:

- **F22 (Lộ trình chăm sóc):** dòng F22 ở bảng 6.3 ("Poodle 7 kg: tắm 14 ngày, cắt tỉa 28 ngày; 90 ngày 2.460.000 đ") là kết quả ngày 14/12/2026. Từ 19/12/2026 chu kỳ tính theo nhóm lông: Poodle thuộc nhóm lông xoăn, tắm 28 ngày, cắt tỉa 42 ngày, nên chi phí 90 ngày phải tính lại.
- **Phạm vi mới:** Thành viên thân thiết (điểm, hạng, đổi voucher, thu hồi điểm), tuổi của bé, giới hạn 10 bé mỗi tài khoản, đặt lịch từ Lộ trình.
