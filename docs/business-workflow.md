
# Quy trình nghiệp vụ PawCare

PawCare có hai quy trình chính: đặt lịch dịch vụ grooming và mua sản phẩm. Lịch hẹn đi theo luồng đặt lịch riêng, giỏ hàng chỉ chứa sản phẩm (thức ăn, snack, phụ kiện). Cả hai loại đơn dùng chung bước đặt hàng, thanh toán và theo dõi đơn.

## Vòng đời một lịch hẹn

Lịch hẹn đi qua các bước: giữ chỗ 10 phút → đặt cọc nếu tài khoản phải cọc → xác nhận → check-in từng bé → đề nghị giá mới nếu bé khác khai báo → thực hiện → hoàn tất. Lịch có thể kết thúc sớm ở trạng thái Đã hủy hoặc Không đến.

```mermaid
stateDiagram-v2
    [*] --> ChoThanhToan: Giữ chỗ 10 phút
    ChoThanhToan --> DaXacNhan: Trả tại tiệm, hoặc VNPay / cọc thành công
    ChoThanhToan --> DaHuy: Quá 10 phút, khách bỏ giữ chỗ
    DaXacNhan --> DaCheckIn: Check-in bé đầu tiên
    DaXacNhan --> DaHuy: Khách hoặc tiệm hủy (hoàn 100 / 50 / 0%)
    DaXacNhan --> KhongDen: Mọi bé quá 15 phút chưa check-in
    KhongDen --> DaXacNhan: Admin hoàn tác trong 24 giờ
    DaCheckIn --> DangThucHien: Khách đã xác nhận giá mới (nếu có)
    DangThucHien --> SanSangDon: Đã có phiếu kết quả
    SanSangDon --> HoanTat: Khách đón bé
    HoanTat --> [*]
    DaHuy --> [*]
```

## Quy trình đặt lịch dịch vụ

Một lần hẹn gồm **1–3 bé**, mỗi bé **1–4 dịch vụ**. Khách xem giá và tham khảo Lộ trình chăm sóc mà không cần đăng nhập, nhưng muốn đặt lịch thì bắt buộc phải đăng nhập.

### Bước 1 – Chọn bé và dịch vụ

1. **Chọn bé** – Bắt buộc chọn bé từ hồ sơ. Chưa có hồ sơ thì dùng "Thêm nhanh bé" (tên, loài, cân nặng, độ dài lông); bé được lưu và chọn ngay.
2. **Chọn dịch vụ cho từng bé** – Trong một bé không được chọn trùng thành phần (Tắm, Cắt tỉa, Tai, Móng). Ví dụ đã chọn combo Tắm sấy + Vệ sinh tai + Cắt móng thì không chọn thêm Tắm sấy, Vệ sinh tai, Cắt móng, nhưng vẫn chọn được Cắt tỉa tạo kiểu. Ô bị khóa ghi rõ lý do.
3. **Xem giá tạm tính** – Máy chủ tính giá và thời lượng theo từng bé. Khi bé chọn từ 2 dịch vụ trở lên mà Trọn gói không đắt hơn, hệ thống gợi ý Trọn gói.

Khách đi từ trang Báo giá sang Đặt lịch giữ nguyên dịch vụ và thông tin bé, không phải nhập lại. Từ 12/2026 khách cũng đi từ Lộ trình chăm sóc sang Đặt lịch theo cách tương tự (xem mục Lộ trình chăm sóc).

### Bước 2 – Chọn groomer và giờ

1. **Chọn cách xếp** (khi có từ 2 bé):
   - **Nối tiếp:** một groomer làm lần lượt từng bé, không đệm giữa các bé.
   - **Cùng lúc:** mỗi bé một groomer khác nhau, các bé bắt đầu cùng giờ.
2. **Chọn groomer** – Chỉ định groomer hoặc chọn "Bất kỳ" để hệ thống tự gán, ưu tiên người ít lịch trong ngày.
3. **Chọn ngày và giờ** – Hệ thống chỉ hiển thị những giờ còn đủ thời lượng:
   - Giờ bắt đầu cách nhau 15 phút.
   - Đặt trước ít nhất 60 phút, xa nhất 30 ngày.
   - Trong khung 8:00–19:00, giao với ca làm của groomer (trừ giờ nghỉ trưa và ngày nghỉ).
   - Giữa các đơn khác nhau có 5 phút dọn dẹp.
   - Mỗi bé chỉ một lịch mỗi ngày.

Ngày hết chỗ thì hệ thống gợi ý tối đa 3 giờ gần nhất. Nếu không đủ groomer làm cùng lúc, hệ thống báo để khách tự chuyển sang Nối tiếp hoặc chọn ngày khác.

### Bước 3 – Xác nhận và thanh toán

1. **Giữ chỗ** – Khách bấm "Giữ chỗ 10 phút"; máy chủ kiểm tra lại rồi giữ giờ. Nếu hai khách cùng giữ một giờ thì chỉ một người giữ được, người còn lại được báo và gợi ý 3 giờ trống kế tiếp sau giờ đã chọn.
2. **Xem lại lịch hẹn** – Bé, dịch vụ, groomer, giờ hẹn, chi tiết giá. Khách có thể áp mã giảm giá, đổi giờ hoặc bỏ giữ chỗ.
3. **Đồng ý chính sách lịch hẹn** – Khách xác nhận bé không đang mang thai, không đang điều trị bệnh, không mới phẫu thuật, và thông tin cân nặng, độ dài lông đã khai đúng.
4. **Chọn cách thanh toán** – Không phải cọc thì chọn trả tại tiệm (lịch được xác nhận ngay) hoặc VNPay. Phải cọc thì bắt buộc trả cọc qua VNPay, phần còn lại trả tại tiệm. Thanh toán VNPay thành công trong 10 phút thì lịch được xác nhận; quá 10 phút thì chỗ được nhả và đơn bị hủy.

Thanh toán VNPay thất bại hoặc bị hủy khi còn giữ chỗ thì khách được đưa về trang giữ chỗ để thanh toán lại hoặc đổi cách trả.

Đặt xong, khách có thể "Đặt tiếp cho bé còn lại" cho cùng ngày nếu chưa vượt số lần hẹn được phép.

```mermaid
flowchart TD
    A[Đăng nhập] --> B[Chọn 1–3 bé từ hồ sơ]
    B --> C[Chọn 1–4 dịch vụ cho mỗi bé]
    C --> D[Xem giá và thời lượng]
    D --> E{Từ 2 bé?}
    E -->|Có| F[Chọn Cùng lúc hoặc Nối tiếp]
    E -->|Không| G[Chọn groomer, ngày, giờ]
    F --> G
    G --> H[Giữ chỗ 10 phút]
    H -->|Giờ vừa bị người khác giữ| G
    H --> I[Xem lại, đồng ý chính sách lịch hẹn]
    I --> J{Phải đặt cọc?}
    J -->|Có| K["Cọc qua VNPay, còn lại trả tại tiệm"]
    J -->|Không| L[Trả tại tiệm hoặc VNPay]
    K --> M["Đơn: Đã xác nhận"]
    L --> M
    H -.->|Quá 10 phút chưa xác nhận| N["Đơn: Đã hủy, mở lại giờ"]
```

## Cách tính giá dịch vụ

Giá một dịch vụ cho một bé = **giá gốc + phụ thu cân nặng/lông × hệ số dịch vụ**. Mèo cộng thêm **50.000 đ** cho mỗi dịch vụ có hệ số lớn hơn 0. Dịch vụ có thể có giá khuyến mãi do Admin đặt; khi đó giá gốc là giá khuyến mãi. Mọi phép tính làm ở máy chủ.

| Dịch vụ | Giá gốc | Hệ số | Thời lượng | Thành phần |
| --- | --- | --- | --- | --- |
| Tắm sấy | 120.000 đ | 1 | 60 phút | Tắm |
| Cắt tỉa tạo kiểu | 200.000 đ | 1 | 60 phút | Cắt tỉa |
| Vệ sinh tai | 40.000 đ | 0 | 15 phút | Tai |
| Cắt móng | 40.000 đ | 0 | 15 phút | Móng |
| Combo Tắm sấy + Vệ sinh tai + Cắt móng | 170.000 đ | 1 | 90 phút | Tắm, Tai, Móng |
| Combo Tắm sấy + Cắt tỉa | 280.000 đ | 2 | 120 phút | Tắm, Cắt tỉa |
| Trọn gói | 350.000 đ | 2 | 150 phút | Tắm, Cắt tỉa, Tai, Móng |

| Cân nặng | Phụ thu lông ngắn | Phụ thu lông dài |
| --- | --- | --- |
| Dưới 5 kg | 0 đ | 60.000 đ |
| 5 đến dưới 10 kg | 60.000 đ | 140.000 đ |
| 10 đến dưới 20 kg | 140.000 đ | 240.000 đ |
| Từ 20 kg | 240.000 đ | 380.000 đ |

Số liệu trong hai bảng là dữ liệu mẫu ban đầu; Admin đổi giá dịch vụ thì hệ thống tính theo giá mới.

## Quy trình cọc, hủy và lỡ hẹn

### Đặt cọc theo số lần không đến

| Số lần không đến | Số lần hẹn chưa diễn ra được giữ | Đặt cọc |
| --- | --- | --- |
| 0 | 2 | Không |
| 1 | 2 | Có |
| 2 | 1 | Có |
| Từ 3 | Chỉ đặt tại quầy | – |

Tiền cọc bằng **20% giá trước voucher** (tổng giá dịch vụ PricingService trả về, đã gồm khuyến mãi dịch vụ nếu có), không làm tròn. Cọc trả qua VNPay, phần còn lại trả tại tiệm.

Số lần không đến tính cộng dồn, không tự đặt lại; chỉ giảm khi Admin hoàn tác.

### Hủy lịch

Mức hoàn tính trên số khách đã trả (tiền cọc hoặc toàn bộ đơn).

| Thời điểm hủy | Hoàn lại |
| --- | --- |
| Từ 24 giờ trước giờ hẹn | 100% |
| Từ 2 đến dưới 24 giờ | 50% |
| Dưới 2 giờ | Không hoàn, tính thêm 1 lần không đến |
| Tiệm hủy (bất kỳ lúc nào) | 100% |

Tiền hoàn do Admin chuyển thủ công, đơn chuyển từ "Chờ hoàn" sang "Đã hoàn". Khách chỉ hủy được khi đơn còn Chờ thanh toán hoặc Đã xác nhận.

### Lỡ hẹn

Quá giờ hẹn 15 phút mà bé chưa check-in, hệ thống chuyển lịch của bé đó sang Không đến và nhả khung giờ. Chỉ khi không bé nào đến, cả lần hẹn mới tính 1 lần không đến và không hoàn tiền đã trả, như hủy dưới 2 giờ. Lịch tạo tại quầy không bị xử lý tự động. Admin hoàn tác được trong 24 giờ; nếu giờ cũ đã có lịch khác thì Admin chọn giờ mới. Khách đến tiệm khi chưa có giờ trống, kể cả khách đến muộn, được ghi vào danh sách chờ tại quầy.

```mermaid
flowchart TD
    A["Lịch: Đã xác nhận"] --> B{Có hủy trước giờ hẹn?}
    B -->|Tiệm hủy| C["Hoàn 100% số đã trả"]
    B -->|Khách hủy từ 24 giờ| C
    B -->|Khách hủy từ 2 đến dưới 24 giờ| D["Hoàn 50% số đã trả"]
    B -->|Khách hủy dưới 2 giờ| E[Không hoàn, +1 lần không đến]
    B -->|Không hủy| F{Check-in trong 15 phút sau giờ hẹn?}
    F -->|Có| G["Lịch: Đã check-in"]
    F -->|Không| H["Tự nhả chỗ: Không đến, không hoàn, +1 lần không đến"]
    H -->|Admin hoàn tác trong 24 giờ| A
```

## Quy trình mua sản phẩm

1. **Thêm vào giỏ** – Thẻ sản phẩm luôn có nút "Thêm vào giỏ"; thêm giỏ không tải lại trang. Sản phẩm tồn kho chạm ngưỡng cảnh báo riêng của nó hiện "Sắp hết · còn X"; hàng flash sale có đồng hồ đếm ngược.
2. **Thanh toán một trang** – Khách chưa đăng nhập thì đăng nhập bằng hộp nổi ngay trên trang.
3. **Chọn cách nhận hàng:**
   - **Giao tận nơi:** phí theo khu vực nội thành hoặc ngoại thành TP.HCM; thanh toán COD hoặc VNPay.
   - **Lấy tại tiệm:** miễn phí giao, tiệm giữ hàng 3 ngày; trả khi lấy hàng hoặc qua VNPay.
4. **Đặt hàng** – Máy chủ tính lại tổng tiền (gồm mã giảm giá) và trừ kho. Với VNPay, hàng được giữ 10 phút; quá hạn chưa thanh toán thì đơn bị hủy và trả hàng về kho.
5. **Theo dõi đơn** – Khách vào "Đơn của tôi"; mỗi khách chỉ xem được đơn của chính mình. Đơn chưa giao thì hủy được; hủy thì trả hàng về kho và trả lại lượt mã giảm giá.

```mermaid
flowchart TD
    A[Thêm sản phẩm vào giỏ] --> B[Trang thanh toán]
    B --> C{Đã đăng nhập?}
    C -->|Chưa| D[Đăng nhập bằng hộp nổi]
    C -->|Rồi| E{Cách nhận hàng}
    D --> E
    E -->|Giao tận nơi| F[COD hoặc VNPay]
    E -->|Lấy tại tiệm| G[Miễn phí giao, giữ 3 ngày]
    F --> H["Chờ lấy hàng → Đang giao → Đã giao"]
    G --> I["Trả khi lấy hàng hoặc VNPay"]
    I --> J{Lấy trong 3 ngày?}
    J -->|Có| K["Chờ lấy → Đã lấy"]
    J -->|Không| L["Quá hạn lấy: Admin được hủy, trả hàng về kho"]
    L -->|Đã trả VNPay| M["Chờ hoàn, hoàn thủ công"]
```

## Hồ sơ bé (bổ sung 12/2026)

- Mỗi tài khoản có tối đa **10 bé** đang dùng và tối đa **5 bé được tạo trong 1 phút** (tính cả bé đã xóa, để chặn vòng tạo rồi xóa). Giới hạn áp dụng cho cả trang Hồ sơ bé và "Thêm nhanh bé" ở trang Đặt lịch.
- Bắt buộc: tên (tối đa 50 ký tự), loài, cân nặng từ 1 đến 70 kg, độ dài lông. Giống, tuổi và lưu ý (tối đa 500 ký tự) không bắt buộc; riêng trang Lộ trình bắt buộc chọn giống.
- Tuổi lưu theo năm và tháng (hoặc "chưa rõ tuổi") thay cho ngày sinh và tự tăng theo thời gian: tuổi hiện tại bằng tuổi lúc ghi cộng số tháng tròn đã trôi qua kể từ ngày ghi.
- "Xóa" hồ sơ là ẩn; lịch sử lịch hẹn cũ được giữ.

## Lộ trình chăm sóc (bổ sung 12/2026)

Trang Lộ trình (`/LoTrinh`) cho khách, không cần đăng nhập, biết khi nào nên tắm và cắt tỉa trong 90 ngày tới kèm giá từng mốc. Chu kỳ chỉ là mức **tham khảo** do nhóm chọn, không phải tiêu chuẩn thú y.

- **Đầu vào:** loài, độ dài lông, cân nặng (1 đến 70 kg), **giống (bắt buộc)** và ngày làm đẹp gần nhất (không được ở tương lai). Giống ngoài danh sách thì chọn "Giống khác / giống lai" rồi chọn nhóm lông. Khách đã đăng nhập có thể lấy thông tin từ hồ sơ bé.
- **Chu kỳ theo nhóm lông** (ghi cả hai mốc; ví dụ Poodle thuộc nhóm lông xoăn):

| Nhóm lông | Bản ngày 15/12/2026: tắm / cắt tỉa | Từ 19/12/2026: tắm / cắt tỉa |
|---|---|---|
| Chó lông ngắn mượt | 28 ngày / không đặt mốc | 28 ngày / không đặt mốc |
| Chó lông xoăn | 14 ngày / 28 ngày | 28 ngày / 42 ngày |
| Chó lông dài | 14 ngày / 42 ngày | 28 ngày / 42 ngày |
| Chó lông kép | 28 ngày / không đặt mốc | 35 ngày / không đặt mốc |
| Mèo lông ngắn | 42 ngày / không đặt mốc | 42 ngày / không đặt mốc |
| Mèo lông dài | 28 ngày / 56 ngày | 35 ngày / 56 ngày |

- **Kết quả:** bản đồ 3 chặng, mỗi chặng 30 ngày, có mốc "Hôm nay" và "Việc tiếp theo", khối chi phí dự kiến và mục "Nguồn tham khảo" (AKC, VCA Animal Hospitals, Cats Protection, đọc ngày 19/12/2026).
- **Nối sang Đặt lịch:** nút "Đặt lịch ngày này" (mốc kế tiếp) và "Đặt lịch cho bé ..." (khối chi phí) mở trang Đặt lịch với dịch vụ và ngày của mốc. Nếu lấy từ hồ sơ bé thì bé được chọn sẵn (máy chủ kiểm tra bé thuộc tài khoản); nếu nhập tay thì bước 1 mở sẵn "Thêm nhanh bé" đã điền loài, giống, cân nặng, độ dài lông.

## Thành viên thân thiết (bổ sung 12/2026)

- **Tích điểm:** 1.000 ₫ tiền hàng sau giảm (không gồm phí giao) được 1 điểm, nhân hệ số hạng: Thành viên ×1,0; Bạc (chi tiêu 12 tháng từ 5 triệu ₫) ×1,2; Vàng (từ 10 triệu ₫) ×1,5. Điểm cộng khi đơn Hoàn tất, **chờ 7 ngày** (bằng thời hạn đổi trả) mới dùng được và hết hạn sau 12 tháng.
- **Đổi voucher:** 1 điểm = 100 ₫; mỗi lần đổi 100 đến 5.000 điểm (bội của 100); voucher hiệu lực 30 ngày, đơn tối thiểu bằng 5 lần giá trị mã; tối đa 3 mã chưa dùng và 5 lần đổi mỗi tháng. Voucher hết hạn mà chưa dùng thì không hoàn lại điểm. Hạng Vàng có quà mỗi năm hạng (giảm 10% tối đa 150.000 ₫, đơn từ 200.000 ₫).
- **Hoàn trả:** khi hoàn tiền, Admin thu hồi điểm theo số tiền trả lại; thiếu điểm thì ghi điểm nợ và trừ vào lần cộng sau. Admin điều chỉnh tay tối đa ±5.000 điểm mỗi lần và 10.000 điểm trong 24 giờ, bắt buộc có lý do từ 10 ký tự.

## Đăng nhập

Sai mật khẩu 5 lần liên tiếp thì tài khoản bị khóa 15 phút.

## Quy trình phía tiệm

Khách đến trực tiếp chưa đặt lịch thì Admin tạo lịch nhanh tại quầy để giữ đúng giờ trống, hoặc ghi vào danh sách chờ. Admin đổi giờ hoặc groomer của một lịch bằng cách kéo thả trên lịch. Khi khách đưa bé đến, Admin check-in từng bé (không check-in trước ngày hẹn) và đánh giá tình trạng thực tế; nếu khác khai báo ban đầu, Admin đề nghị giá mới kèm lý do. Khách bấm "Đồng ý giá mới" hoặc "Giữ giá cũ" trong trang đơn, hoặc Admin ghi nhận khách đã đồng ý tại quầy; còn đề nghị chưa được trả lời thì chưa bắt đầu thực hiện. Groomer thực hiện dịch vụ. Sau khi xong, Admin lập phiếu kết quả gồm các mục da, lông, tai, móng, răng kèm ghi chú và lưu vào hồ sơ bé, rồi báo khách đến đón.

## Trạng thái đơn theo từng mốc

Đơn dịch vụ di chuyển qua các trạng thái theo đúng trình tự: **Chờ thanh toán → Đã xác nhận → Đã check-in → Đang thực hiện → Sẵn sàng đón → Hoàn tất**. Ngoài luồng chính này còn hai trạng thái ngoại lệ là **Đã hủy** và **Không đến**.

| Trạng thái | Thời điểm xảy ra | Ai cập nhật |
| --- | --- | --- |
| Chờ thanh toán | Đang giữ chỗ 10 phút, chưa xác nhận hoặc chưa thanh toán xong | Hệ thống |
| Đã xác nhận | Thanh toán VNPay hoặc đặt cọc thành công, hoặc khách chọn trả tại tiệm (lịch không phải cọc, đơn lấy tại tiệm) hay COD | Hệ thống |
| Đã check-in | Khách đã đưa bé đầu tiên đến tiệm | Admin |
| Đang thực hiện | Groomer đang thực hiện dịch vụ | Admin |
| Sẵn sàng đón | Dịch vụ hoàn tất, chờ khách đến đón | Admin |
| Hoàn tất | Khách đã nhận lại bé, hoặc đã nhận hàng | Admin |
| Đã hủy | Hủy trước khi check-in, hết 10 phút giữ chỗ mà chưa thanh toán, hoặc đơn quá hạn lấy bị Admin hủy | Khách, Admin hoặc Hệ thống |
| Không đến | Mọi bé quá giờ hẹn 15 phút chưa check-in | Hệ thống hoặc Admin |

## Đơn sản phẩm: trạng thái nhận hàng

- **Giao tận nơi:** Chờ lấy hàng → Đang giao → Đã giao (hoặc Giao thất bại), do Admin cập nhật.
- **Lấy tại tiệm:** Chờ lấy → Đã lấy, do Admin cập nhật. Quá 3 ngày chưa lấy, Admin thấy nhãn "Quá hạn lấy" và được hủy đơn, trả hàng về kho; đơn đã trả VNPay thì ghi "Chờ hoàn" và hoàn thủ công.

Đơn chỉ có dịch vụ thì phí giao bằng 0.
