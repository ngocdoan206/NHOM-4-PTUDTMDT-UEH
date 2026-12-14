# Khảo sát website tương tự – PawCare

> Cập nhật ngày 14/12/2026. Bản khảo sát ngày 30/11/2026 thay cho bản ngày 19/10/2026 (Pet Mart, Dog Paradise, Groomit). Bản cũ chọn website theo cảm nhận của nhóm; bản này chọn mẫu bằng công cụ kiểm chứng lại được, theo góp ý của giảng viên. Nội dung đầy đủ, ảnh chụp và phân tích chi tiết nằm ở mục 2.1 của báo cáo.

## 1. Cách chọn mẫu

| Bước | Công cụ | Thiết lập | Kết quả |
|---|---|---|---|
| 1 | SimilarWeb – Website rankings (bản giới hạn) | Ngành Pet Food and Supplies, Việt Nam, tháng 10/2026 | Trong 5 website hiển thị tên, chỉ petmart.vn thuộc lĩnh vực thú cưng (các website còn lại bị phân loại sai ngành) |
| 2 | SimilarWeb – Similar sites | petmart.vn, tháng 8–10/2026 | paddy.vn, tropicpet.vn, lolipet.net, 2vet.vn, helipet.vn |
| 3 | Google, chế độ ẩn danh | Từ khóa "spa grooming thú cưng TP.HCM" | cunsieupham.com, fagopet.vn, petmart.vn |
| 4 | Google, chế độ ẩn danh | Từ khóa "pet grooming" | petpro.com.vn, petsaigon.vn |
| 5 | [Cần Ngọc xác nhận: tìm thấy puchi.pet qua kênh và từ khóa nào, ngày nào] | | puchi.pet |

Giới hạn: số liệu SimilarWeb là ước tính; bản giới hạn chỉ hiện tên 5 website đầu và chỉ lọc được phạm vi toàn cầu ở bước 2.

Ở bước 1, petmart.vn đứng thứ tư ngành với khoảng 3,16% lưu lượng. Ở bước 2, SimilarWeb trả về 25 website; bảng trên ghi năm website tương đồng nhất.

## 2. Sàng lọc

Sau khi loại các website không có dịch vụ lẫn sản phẩm cho thú cưng, mẫu còn sáu website. Nhóm sàng lọc theo bốn tiêu chí: có dịch vụ spa, grooming; có bán hàng trực tuyến; có đặt lịch trực tuyến; công khai giá dịch vụ trước khi đặt.

| Website | Spa, grooming | Bán hàng trực tuyến | Đặt lịch | Giá trước khi đặt |
|---|---|---|---|---|
| Pet Mart (petmart.vn) | Đa dạng, có khách sạn và đưa đón | Có, niêm yết giá | Chỉ qua hotline, tin nhắn | Công khai theo cân nặng |
| TropicPet (tropicpet.vn) | Có, gắn với bệnh viện thú y | Trưng bày, đa số để giá "Liên hệ" | Biểu mẫu trên web, hotline | Chỉ giá khởi điểm |
| 2Vet (2vet.vn) | Có, gắn với thú y | Chưa bán lẻ trực tuyến | Biểu mẫu trên web, Zalo, hotline | Không công khai |
| Junie Spa (cunsieupham.com) | Có | Có giỏ hàng | Biểu mẫu trên web, hotline | Công khai theo cân nặng |
| PetSaigon (petsaigon.vn) | Có, 4 gói combo | Có, niêm yết giá | Biểu mẫu trên web, hotline | Công khai theo cân nặng |
| PuchiPet (puchi.pet) | Có | Trưng bày, giá tham khảo | Đặt hẹn trực tuyến theo khung giờ | Không công khai |

Ảnh các website được chụp ngày 11/12/2026; PuchiPet và PetSaigon được mở lại kiểm tra ngày 14/12/2026. Nhóm chỉ quan sát giao diện, không gửi lịch hẹn hay đơn hàng thật cho tiệm.

## 3. Ba website phân tích sâu và lý do chọn

| Website | Lý do chọn |
|---|---|
| Junie Spa (cunsieupham.com) | Có cả form đặt lịch, bảng giá theo cân nặng và giỏ hàng; đại diện mô hình website WooCommerce phổ biến của tiệm nhỏ |
| PetSaigon (petsaigon.vn) | Phần thương mại điện tử đầy đủ nhất trong mẫu: tìm kiếm gợi ý, bộ lọc nhiều thuộc tính, giỏ hàng, thanh toán một trang |
| PuchiPet (puchi.pet) | Duy nhất trong mẫu cho khách tự chọn khung giờ còn trống, gần nhất với chức năng đặt lịch của PawCare |

Pet Mart bị loại vì không có đặt lịch trực tuyến; TropicPet và 2Vet thiên về thú y và chưa bán lẻ trực tuyến. Trang của ba website được chọn: [Junie Spa](https://cunsieupham.com/), [PetSaigon](https://petsaigon.vn/), [PuchiPet](https://puchi.pet/).

## 4. Khoảng trống PawCare giải quyết

| Điểm còn thiếu ở các website khảo sát | PawCare | Mã yêu cầu |
|---|---|---|
| Đặt lịch qua form xong vẫn phải chờ tiệm gọi xác nhận (Junie Spa, PetSaigon) | Chọn giờ còn trống, giữ chỗ 10 phút, xác nhận trên hệ thống | F08, F10 |
| Cả ba website phân tích sâu đều chưa cho chọn groomer | Chọn groomer cụ thể hoặc "Bất kỳ" | F08, F14 |
| Bảng giá tĩnh, khách tự tra; PuchiPet không công khai giá | Báo giá tự động theo loài, cân nặng, độ dài lông | F07 |
| Junie Spa không có bộ lọc; PuchiPet không có tìm kiếm | Tìm kiếm và ít nhất 5 bộ lọc kết hợp | F06 |
| Junie Spa chỉ có COD, chưa có voucher, chưa tính phí ship | VNPay sandbox, trả tại tiệm, COD; voucher; phí giao theo khu vực | F11, F16, F17 |
| Junie Spa còn banner cũ, sản phẩm hết hàng ở trang chủ | Banner tự ẩn theo ngày; thanh tồn kho, nhãn "Sắp hết hàng" | F19, F05 |

## 5. Điểm học hỏi

| Điểm học hỏi | Học từ | Áp dụng ở PawCare | Mã yêu cầu |
|---|---|---|---|
| Tách dịch vụ và cửa hàng ngay trên menu; công khai quy trình cùng bảng giá theo cân nặng | Junie Spa | Lối vào Dịch vụ và Sản phẩm riêng; trang chi tiết dịch vụ có quy trình và giá từ | F04, F05 |
| Nút đặt lịch nổi bật trên thanh điều hướng | PuchiPet | Nút "Đặt lịch" trên phần đầu mọi trang | F08 |
| Công khai bảng giá dịch vụ theo cân nặng | Junie Spa, PetSaigon | Báo giá tự động theo loài, cân nặng, độ dài lông | F07 |
| Hiển thị khung giờ trống để khách tự chọn | PuchiPet | Chọn groomer, xem giờ trống, giữ chỗ 10 phút | F08, F14 |
| Tìm kiếm gợi ý, không dấu; bộ lọc nhiều tiêu chí | Junie Spa, PetSaigon | Tìm kiếm không phân biệt dấu, lọc kết hợp nhiều tiêu chí và sắp xếp | F06 |
| Trang chi tiết có đánh giá và sản phẩm tương tự | PetSaigon | Đánh giá sao sau khi hoàn tất đơn, gợi ý mục liên quan | F05, F18 |
| Giỏ hàng tự tính tiền, thanh toán một trang | PetSaigon, Junie Spa | Mã giảm giá, phí giao tự tính, thanh toán VNPay, khi nhận hàng hoặc tại tiệm | F09, F10, F16, F17 |

## 6. Mẫu tham khảo giai đoạn hoàn thiện

Khi các chức năng chính đã chạy, nhóm tham khảo thêm những website sau để chỉnh giao diện. Đây là mẫu cho từng thành phần, không thuộc mẫu khảo sát ở mục 1.

| Website | Học được gì | Áp dụng ở trang nào của PawCare | Ngày truy cập |
|---|---|---|---|
| [Tiki](https://tiki.vn/) | Thẻ flash sale có đồng hồ đếm ngược và thanh tiến độ | Trang chủ, thẻ sản phẩm | 12/12/2026 |
| [Paddy](https://paddy.vn/) | Nút thêm vào giỏ sẵn trên thẻ, thông báo nổi, đăng nhập dạng cửa sổ nổi, chân trang bốn cột | Thẻ sản phẩm ở mọi trang, chân trang | 12/12/2026 |
| [Pet Mart](https://www.petmart.vn/) | Thẻ sản phẩm và cách báo số lượng còn lại | Thẻ sản phẩm sắp hết hàng | 12/12/2026 |
| [The Bark Shoppe](https://thebarkshoppe.com/) | Thanh toán một trang: thông tin bên trái, tóm tắt đơn bên phải | Trang đặt hàng | 12/12/2026 |
| [Go Hollywood Grooming](https://gohollywoodgrooming.com/) | Một nút hành động chính ở phần mở đầu, thẻ đánh giá, mép phân cách giữa các khối | Trang chủ | 12/12/2026 |
| [MoeGo](https://www.moego.pet/) | Lịch theo cột nhân viên, kéo thả; trang tổng quan; menu quản trị theo nhóm việc | Lịch hẹn, Tổng quan và menu Admin | 12/12/2026 |
| [Fresha](https://www.fresha.com/) | Lịch trong ngày chia cột theo nhân viên | Lịch hẹn của Admin | 12/12/2026 |
| [Groomit](https://www.groomit.me/) | Hỏi đặc điểm thú cưng trước khi hiện giá | Báo giá, bước 1 đặt lịch | 14/12/2026 |
| Ruff to Radiant | Phần mở đầu và nét gạch chân vẽ tay | Trang chủ | 12/12/2026 |

[Cần Ngọc xác nhận: địa chỉ trang chủ của Ruff to Radiant]

## 7. Hạn chế của khảo sát

Khảo sát dựa trên quan sát giao diện công khai tại thời điểm khảo sát. Nhóm không thực hiện giao dịch thật nên chưa kiểm chứng được phần xử lý sau khi gửi form (thời gian tiệm phản hồi, cách xếp lịch nội bộ). Mẫu khảo sát gồm sáu website chọn qua SimilarWeb và Google, không đại diện cho toàn bộ thị trường.
