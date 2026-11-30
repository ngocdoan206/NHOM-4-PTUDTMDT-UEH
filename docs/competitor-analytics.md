# Khảo sát website tương tự – PawCare

> Cập nhật ngày 30/11/2026, thay cho bản khảo sát ngày 19/10/2026 (Pet Mart, Dog Paradise, Groomit). Bản cũ chọn website theo cảm nhận của nhóm; bản này chọn mẫu bằng công cụ kiểm chứng lại được, theo góp ý của giảng viên. Nội dung đầy đủ, ảnh chụp và phân tích chi tiết nằm ở mục 2.1 của báo cáo.

## 1. Cách chọn mẫu

| Bước | Công cụ | Thiết lập | Kết quả |
|---|---|---|---|
| 1 | SimilarWeb – Website rankings (bản giới hạn) | Ngành Pet Food and Supplies, Việt Nam, tháng 10/2026 | Trong 5 website hiển thị tên, chỉ petmart.vn thuộc lĩnh vực thú cưng (các website còn lại bị phân loại sai ngành) |
| 2 | SimilarWeb – Similar sites | petmart.vn, tháng 8–10/2026 | paddy.vn, tropicpet.vn, lolipet.net, 2vet.vn, helipet.vn |
| 3 | Google, chế độ ẩn danh | Từ khóa "spa grooming thú cưng TP.HCM" | cunsieupham.com, fagopet.vn, petmart.vn |
| 4 | Google, chế độ ẩn danh | Từ khóa "pet grooming" | petpro.com.vn, petsaigon.vn |
| 5 | [[ghi nguồn tìm thấy puchi.pet: từ khóa, kênh, ngày]] | | puchi.pet |

Giới hạn: số liệu SimilarWeb là ước tính; bản giới hạn chỉ hiện tên 5 website đầu và chỉ lọc được phạm vi toàn cầu ở bước 2.

Ảnh chụp từng bước: `docs/screenshots/khao-sat/`.

## 2. Sàng lọc

Điều kiện giữ lại: có dịch vụ spa/grooming, có bán sản phẩm trực tuyến, phục vụ khách tại TP.HCM. Sau sàng lọc còn 6 website.

| Website | Spa / grooming | Bán hàng trực tuyến | Đặt lịch | Giá trước khi đặt |
|---|---|---|---|---|
| Pet Mart (petmart.vn) | Có, nhiều dịch vụ | Có, niêm yết giá | Nhắn tin hoặc gọi hotline | Bảng giá theo dịch vụ và cân nặng |
| TropicPet (tropicpet.vn) | Có, kèm thú y | Trưng bày, đa số "Liên hệ" | Form online, hotline, fanpage | Chỉ giá khởi điểm |
| 2Vet (2vet.vn) | Có, kèm thú y | Chủ yếu bán tại cơ sở | Form online, Messenger, Zalo, hotline | Không công khai bảng giá chi tiết |
| Junie Spa (cunsieupham.com) | Có | Có giỏ hàng | Form online, chờ nhân viên gọi xác nhận | Bảng giá theo dịch vụ và cân nặng |
| PetSaigon (petsaigon.vn) | Có | Có, niêm yết giá | Form ở cuối trang, chờ gọi xác nhận | Bảng giá theo dịch vụ và cân nặng |
| PuchiPet (puchi.pet) | Có | Có, niêm yết giá tham khảo | Đặt lịch online, chọn khung giờ còn trống | Không công khai bảng giá dịch vụ |

Ngày khảo sát: [[dd/mm/2026]]. Nhóm chỉ quan sát giao diện, không gửi lịch hẹn hay đơn hàng thật cho tiệm.

## 3. Ba website phân tích sâu và lý do chọn

| Website | Lý do chọn |
|---|---|
| Junie Spa (cunsieupham.com) | Có cả form đặt lịch, bảng giá theo cân nặng và giỏ hàng; đại diện mô hình website WooCommerce phổ biến của tiệm nhỏ |
| PetSaigon (petsaigon.vn) | Phần thương mại điện tử đầy đủ nhất trong mẫu: tìm kiếm gợi ý, bộ lọc nhiều thuộc tính, giỏ hàng, thanh toán một trang |
| PuchiPet (puchi.pet) | Duy nhất trong mẫu cho khách tự chọn khung giờ còn trống, gần nhất với chức năng đặt lịch của PawCare |

Loại Pet Mart vì đặt lịch hoàn toàn qua hotline; loại TropicPet và 2Vet vì thiên về thú y và chưa bán hàng trực tuyến đầy đủ.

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

| Học từ | Điểm học hỏi | Áp dụng ở PawCare | Mã yêu cầu |
|---|---|---|---|
| Junie Spa | Tách Spa & Grooming và Cửa hàng ngay trên menu chính; trang dịch vụ có quy trình và bảng giá | Menu tách Dịch vụ / Sản phẩm; trang chi tiết dịch vụ có mô tả quy trình và giá từ | F04, F05 |
| Junie Spa, PetSaigon | Ô tìm kiếm ở đầu trang, gợi ý tức thì, tìm được tiếng Việt không dấu | Ô tìm kiếm trên header, chuẩn hóa không dấu | F06 |
| PetSaigon | Bộ lọc nhiều thuộc tính kết hợp sắp xếp; trang chi tiết có đánh giá và sản phẩm tương tự | Bộ lọc loại, danh mục, loài, khoảng giá, điểm đánh giá; khối sản phẩm mua cùng; đánh giá 1–5 sao | F05, F06, F18 |
| PetSaigon | Nhãn % giảm giá trên thẻ sản phẩm; thanh toán một trang | Nhãn % giảm, giá gạch ngang; trang đặt hàng một trang | F04, F10 |
| PuchiPet | Đưa "Đặt hẹn" lên đầu menu; cho khách tự chọn khung giờ còn trống | Nút "Đặt lịch" nổi bật trên header; lưới giờ trống theo groomer | F08 |

## 6. Hạn chế của khảo sát

Khảo sát dựa trên quan sát giao diện công khai tại thời điểm khảo sát. Nhóm không thực hiện giao dịch thật nên chưa kiểm chứng được phần xử lý sau khi gửi form (thời gian tiệm phản hồi, cách xếp lịch nội bộ). Mẫu gồm 6 website chọn qua SimilarWeb và Google, không đại diện cho toàn bộ thị trường.
