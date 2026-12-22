# Hệ thống thiết kế UI - PawCare (UI Design System)

Tài liệu này quy định các tiêu chuẩn về màu sắc, kiểu chữ, khoảng cách và các thành phần giao diện dùng chung cho toàn bộ website PawCare.

## 1. Bảng màu (Color Palette)

### 1.1. Màu cốt lõi

- **Màu chính (Primary):** `#007A6E` 
- **Màu logo (trang trí):** `#00A090`
- **Màu Hover:** `#00665C` 
- **Màu nút hành động chính:** `#C93F2A` (hover `#B23624`)
- **Màu trang trí (Accent):** `#FC7060`
- **Màu nền Web (Background):** `#F8F9FA` 
- **Màu nền Card:** `#FFFFFF` 
- **Màu Text chính (Primary Text):** `#212529` 
- **Màu Text phụ (Secondary Text):** `#5C6570`

### 1.2. Màu bổ sung cho Header

Các màu dưới đây được khai báo trong `:root` của `backend/PawCare.Web/wwwroot/css/base.css`, chủ yếu dùng cho Header và được tái sử dụng ở các thành phần giao diện khác nhằm đảm bảo tính nhất quán.
| Vai trò | Mã màu | Biến CSS | Ghi chú |
| :--- | :--- | :--- | :--- |
| Nền Header | `#E8F5F3` | `--color-header-bg` | Nền teal nhạt cho Header và một số khối giao diện phụ. |
| Đường viền | `#B8DCD7` | `--color-header-line` | Đường kẻ dưới Header, viền thẻ và các đường phân cách nội dung. |
| Cam đậm hơn Accent | `#EF6551` | `--color-accent-hover` | Dùng cho trạng thái nhấn mạnh, chẳng hạn viền thanh giữ chỗ đã hết hạn. |
| Vầng sáng focus | `#BFDEDB` | `--color-focus-ring` | Dùng cho trạng thái focus của ô tìm kiếm, biểu mẫu, nút và các thành phần tương tác. |

### 1.3. Màu dùng lại và màu tạm

- **Màu viền (`--color-border`):** dùng lại Text phụ `#5C6570`.
- **Màu nền khối phụ (`--color-surface`):** dùng lại màu nền Card `#FFFFFF`.
- **Màu khung ảnh giả (`--color-placeholder`):** `#D9D9D9`. Đây là màu **tạm** cho khung ảnh giả, sẽ xóa khi thay bằng ảnh thật.

### 1.4. Quy tắc dùng màu

- Các màu thuộc hệ thống nhận diện chung được ưu tiên khai báo dưới dạng biến CSS trong `:root` và tái sử dụng thông qua `var(--tên-biến)`. Một số màu đặc thù của từng thành phần được khai báo trực tiếp hoặc thông qua biến CSS riêng trong các tệp CSS tương ứng.
- Màu logo `#00A090` chỉ dùng trang trí, không dùng cho chữ (độ tương phản trên nền trắng thấp).
- Màu `#C93F2A` được ưu tiên sử dụng cho các nút hành động chính, nhãn Flash sale và các điểm nhấn cần thu hút sự chú ý, chẳng hạn gợi ý trong luồng đặt lịch và mốc chăm sóc tiếp theo. Màu `#B23624` được sử dụng cho trạng thái hover của nút CTA.
- Màu `#C93F2A` có độ tương phản với chữ trắng tốt hơn màu trang trí `#FC7060`, giúp cải thiện khả năng đọc nội dung trên nút hành động.
- Màu `#FC7060` chỉ dùng trang trí (nét gạch dưới tiêu đề, huy hiệu số giỏ hàng, nền đồng hồ flash sale với chữ tối), không dùng cho chữ, nút hành động chính hay vòng focus.
- **Quy tắc tương phản (bổ sung 12/2026), đo trên nền trắng:**
    - Nút hành động chính: chữ trắng trên `#C93F2A` đạt 4,97:1 (màu trang trí `#FC7060` chỉ 2,75:1 nên không dùng làm nền nút có chữ).
    - Chữ phụ, chữ gợi ý (placeholder) và ghi chú dùng `#5C6570`, đạt 5,9:1.
    - Viền ô nhập ở trang Lộ trình dày `2px`, màu `#6B7A80` (4,45:1, vượt mức 3:1 cho thành phần giao diện); khi focus đổi sang `#00665C` kèm vòng sáng `#BFDEDB`.
    - Báo lỗi từng ô dùng `#B3261E` (6,5:1), hiện dưới ô nhập, không chỉ báo bằng màu.

### 1.5. Nhãn (Badge)

Nhãn bo tròn hoàn toàn (`999px`), cao tối thiểu `24px`, chữ đậm `12px`, không xuống dòng.

| Nhãn | Nền | Chữ |
| :--- | :--- | :--- |
| Flash sale | `#C93F2A` | Trắng |
| Bán chạy, Sắp hết | `#FFF1E3` | `#8A4100` |
| Dịch vụ | `#E8F5F3` | `#00665C` |
| Combo | `#FFF0ED` | `#A3341F` |

## 2. Kiểu chữ (Typography)

Dự án sử dụng phông chữ **Nunito**.

| Phân loại | Kích thước | Trọng lượng (Weight) | Ghi chú |
| :--- | :--- | :--- | :--- |
| **H1 (Tiêu đề trang)** | `32px` (2rem) | Bold (700) | |
| **H2 (Tiêu đề phần)** | `24px` (1.5rem) | Bold (700) | |
| **H3 (Tiêu đề card/sản phẩm)** | `20px` (1.25rem)| SemiBold (600) | |
| **Body (Nội dung thường)** | `16px` (1rem) | Regular (400) | |
| **Small (Chữ nhỏ/ghi chú)** | `14px` (0.875rem)| Regular (400) |  |

- Font chữ dự phòng: `system-ui`, `sans-serif`.
- Chiều cao dòng (line-height): `1.5` đối với nội dung
  thường và `1.25` đối với các tiêu đề H1, H2, H3.
- Trên điện thoại (`max-width: 599px`), tiêu đề H1 giảm
  xuống `28px` và H2 giảm xuống `20px` để phù hợp với
  không gian hiển thị.
- Các thành phần đặc thù như tiêu đề Hero trang chủ
  có thể sử dụng kích thước chữ riêng.

### 2.1. Ngắt dòng

- Các tiêu đề H1, H2, H3 và tiêu đề thành phần tại
  những khu vực được áp dụng sử dụng `text-wrap: balance`
  để cân đối nội dung giữa các dòng.
- Đoạn văn và mục danh sách tại các khu vực phù hợp
  sử dụng `text-wrap: pretty` để hạn chế dòng cuối
  chỉ còn một từ.
- Số tiền, nhãn và thông tin thời gian sử dụng
  `white-space: nowrap` tại các thành phần cần giữ
  nội dung trên cùng một dòng.
- Tên bé trong thẻ chọn của luồng đặt lịch được
  hiển thị trên một dòng và rút gọn bằng dấu ba chấm
  nếu vượt quá chiều rộng cho phép.
- Tên mặt hàng, tên bé tại trang hồ sơ và các nội dung
  dài được phép ngắt dòng thông qua `overflow-wrap`
  để tránh tràn khỏi vùng chứa.

## 3. Khoảng cách (Spacing)

- **8px:** Khoảng cách nhỏ (giữa các dòng chữ liền kề).
- **16px:** Khoảng cách tiêu chuẩn (padding trong thẻ card, nút bấm).
- **24px:** Khoảng cách trung bình (giữa các section nhỏ).
- **32px, 48px & 64px:** Khoảng cách lớn (giữa các section chính của trang).

Bố cục ưu tiên hệ thống khoảng cách theo lưới **8px**,
sử dụng các biến CSS `--space-1`, `--space-2`,
`--space-3`, `--space-4`, `--space-6` và `--space-8`.
Một số thành phần đặc thù có thể điều chỉnh khoảng
cách để phù hợp với nội dung và khả năng tương tác.

## 4. Logo dự án

- **Logo vuông (Dùng cho Header):**
  ![Logo vuông](../backend/PawCare.Web/wwwroot/images/logo/logo-icon.png)
- **Logo đầy đủ (Dùng cho Footer/Giới thiệu):**
  ![Logo đầy đủ](../backend/PawCare.Web/wwwroot/images/logo/logo-full.png)
- **Favicon:** Sử dụng `favicon.ico` và ảnh
  `images/favicon/favicon-32.png`. Biểu tượng dành cho
  thiết bị Apple sử dụng `images/favicon/apple-touch-icon.png`.

## 5. Các mốc hiển thị (Responsive Breakpoints)

Giao diện khách hàng được xây dựng theo phương pháp Desktop-first,
với ba kích thước kiểm thử tham chiếu:

| Thiết bị | Kích thước kiểm thử | Breakpoint tham chiếu |
| :--- | :--- | :--- |
| Mobile | `390px` | `max-width: 599px` |
| Tablet | `768px` | `max-width: 1023px` |
| Desktop | `1366px` | Bố cục mặc định |

Một số thành phần sử dụng breakpoint riêng:

- Header: thu gọn điều hướng từ `1279px` trở xuống.
- Luồng đặt lịch: điều chỉnh bố cục từ `991px` trở xuống.
- Giỏ hàng: điều chỉnh tại `768px` và `575.98px`.
- Các thành phần trên màn hình nhỏ: sử dụng thêm các
  breakpoint phù hợp để hạn chế tràn ngang và tối ưu thao tác.

Giao diện quản trị sử dụng hệ breakpoint riêng trong
`admin-shell.css` và các tệp CSS liên quan.

Các kích thước kiểm thử là mốc tham chiếu, không phải
chiều rộng cố định của giao diện.

## 6. Quy ước đặt tên & Thành phần dùng chung

- **Thành phần dùng chung:**
  - **Nút bấm (Buttons):** Bo góc `8px`, chiều cao tối thiểu `40px`, khoảng cách giữa các nút trong nhóm là `8px`. Các nút kích thước lớn (`.btn-large`, `.btn-lg`) trong giao diện khách hàng có chiều cao tối thiểu `48px`. Nút dùng chung có hiệu ứng chuyển màu trong `0.2s`. Nhóm nút trong luồng đặt lịch (`.bk-row`) được bố trí cân đối và chuyển sang bố cục dọc, rộng `100%` từ `599px` trở xuống. Các nhóm nút khác được điều chỉnh theo đặc điểm của từng thành phần.

| Class | Dùng cho | Nền / viền / chữ | Hover |
| :--- | :--- | :--- | :--- |
| `.btn-cta` | Hành động chính, mỗi màn một nút ("Giữ chỗ 10 phút", "Xác nhận đặt lịch") | Nền `#C93F2A`, chữ Trắng | Nền `#B23624` |
| `.btn-primary` | Hành động chuyển bước, lưu | Nền `#007A6E`, chữ Trắng | Nền `#00665C` |
| `.btn-soft` | Hành động phụ trợ (thêm nhanh, đặt tiếp) | Nền `#E8F5F3`, chữ `#00665C` | Nền `#D3ECE8` |
| `.btn-outline` | Hành động phụ | Nền Trắng, viền và chữ `#007A6E` | Nền `#00665C`, chữ Trắng |
| `.btn-ghost` | Quay lại, hủy thao tác | Nền trong suốt, chữ `#007A6E` | Nền `#E8F5F3`, chữ `#00665C` |
| `.btn-danger-outline` | Bỏ, hủy lịch | Nền Trắng, viền và chữ `#B3261E` | Nền `#B3261E`, chữ Trắng |

  - **Thẻ (Cards):** Nền Trắng, bo góc `12px`.
  - **Header:** Nền `#E8F5F3`, đường kẻ dưới `1px` màu `#B8DCD7`. Logo bên trái; tiếp theo là menu (Trang chủ, Dịch vụ & Sản phẩm, Giới thiệu, Lộ trình chăm sóc, Báo giá, Hỏi đáp), nút tìm kiếm, nút Đặt lịch, giỏ hàng và khu tài khoản. Từ `1280px` trở lên, menu nằm trên cùng hàng Header và ô tìm kiếm được mở bằng nút kính lúp. Từ `1279px` trở xuống, menu và ô tìm kiếm được thu vào nút hamburger. Trên điện thoại (`max-width: 599px`), các mục tài khoản cũng được đưa vào menu để duy trì bố cục Header một hàng.
    - **Menu:** chữ `#212529`. Hover: chữ `#00665C`, nền trắng, viền `#00665C`. Trang hiện tại (`aria-current`): chữ `#007A6E`, nền trắng, viền `#007A6E`.
    - **Ô tìm kiếm:** nền trắng, viền `1px` `#5C6570`, bo tròn hoàn toàn (`999px`), icon kính lúp bên trái. Hover: viền `#007A6E`. Focus: viền `#00665C` kèm vầng sáng `#BFDEDB`. Nhãn "Tìm kiếm" chỉ dành cho trình đọc màn hình. Hỗ trợ gợi ý dịch vụ, sản phẩm khi người dùng nhập từ khóa.
    - **Giỏ hàng:** ô vuông `40px`, nền trắng, viền `1px` `#5C6570`, bo góc `8px`, icon giỏ hàng màu Chính `#007A6E`.
  - **Footer (chân trang):** nền `#E8F5F3`, mép gợn sóng; nội dung trải theo đúng chiều rộng `.container` của trang (cùng khung với phần thân), 4 cột `2fr + 3 × 1fr`, khoảng cách cột `32px`.
    - Cột 1: logo, giới thiệu, địa chỉ, số điện thoại (khóa `Site:Phone`), email, giờ mở cửa (từ `BookingRules`).
    - Cột 2–4: Dịch vụ, Mua sắm, Hỗ trợ (mục "Dành cho nhân viên" chỉ Admin thấy). Dưới `768px` ba nhóm này gập bằng `details`.
    - Hình cún và mèo vẽ tự do nằm trên mép sóng; điện thoại hiện đủ cả hai (rộng `128px`, không cắt, không tràn ngang). Trang chủ trong dịp Giáng sinh đội mũ Noel cho cả hai hình.
    - Hàng dưới: đường kẻ mảnh `#B8DCD7`, dòng "© 2026 PawCare – Đồ án học phần sinh viên UEH" căn giữa. Khoảng cách dọc theo bội số `8px` (`--space-1`, `--space-2`); đệm đáy phụ thuộc `Site:SomeeAds`. Liên kết các trang chính sách nằm ở mục Hỗ trợ > Chính sách, không còn hàng riêng.
  - **Biểu tượng (Icons):** Ưu tiên sử dụng SVG theo phong cách outline, với `stroke-width="2"` và màu kế thừa qua `currentColor`. Header sử dụng SVG inline, chủ yếu có kích thước `20px`. Các thành phần nghiệp vụ sử dụng thêm bộ biểu tượng Tabler Icons (giấy phép MIT) thông qua `_Icon.cshtml`, với kích thước hiển thị `18px` (`.ti`) hoặc `32px` (`.ti-32`). Kích thước biểu tượng được điều chỉnh phù hợp với từng thành phần.
  - **Liên kết và focus:** Liên kết sử dụng màu Chính `#007A6E`, hover `#00665C`. Focus bàn phím (`:focus-visible`) sử dụng vòng viền thường là `3px`, cách `2px`, với màu `#00665C` hoặc `--color-focus-ring` (`#BFDEDB`) tùy thành phần. Các ô nhập và lựa chọn trong biểu mẫu có thể sử dụng thêm viền hoặc hiệu ứng box-shadow màu teal để thể hiện trạng thái focus.
- **Quy ước viết code giao diện:**
  - Tên class viết theo kiểu `kebab-case` (VD: `product-card`, `btn-primary`).
  - Tên file hình ảnh/logo viết chữ thường, không dấu, cách nhau bằng gạch ngang.

## 7. Hiệu ứng và trang trí

| Hiệu ứng / Thành phần | Mục đích |
|---|---|
| Banner trang chủ tự chuyển, có nút chuyển và tạm dừng | Giới thiệu nhiều ưu đãi trong một khung mà khách vẫn kiểm soát được |
| Nội dung hiện dần khi cuộn (`.scroll-reveal`) | Dẫn mắt theo từng khối nội dung; sử dụng IntersectionObserver và chỉ chạy hiệu ứng một lần |
| Thanh bước đặt lịch (`.booking-stepper`) | Làm nổi bật bước hiện tại và các bước đã hoàn thành |
| Hiệu ứng hover và focus của nút, thẻ, hình ảnh | Phản hồi trạng thái tương tác của người dùng |
| Đồng hồ đếm ngược Flash sale và giữ chỗ | Hiển thị thời gian còn lại |
| Nút phát video tại trang Giới thiệu | Gợi ý khách xem video |
| Ngăn kéo bộ lọc và toast thêm vào giỏ hàng | Hỗ trợ tương tác và phản hồi thao tác |
| Dải tiêu đề có hình minh họa và hoa văn dấu chân (`.page-hero`) | Tạo nhận diện thống nhất giữa các trang |
| Nét cọ dưới tiêu đề (`.u-brush`) | Nhấn mạnh nội dung theo màu Accent |
| Hình minh họa tại trạng thái trống (`.pc-trong`) | Hướng dẫn khách thực hiện thao tác tiếp theo |
| Nền họa tiết dấu chân (`.tt-nen-chan`) | Tăng tính nhận diện thương hiệu |
| Hình cún ló đầu (`.tt-lo-dau`) | Tạo điểm nhấn trang trí cho khu vực đặt lịch |
| Mép gợn sóng giữa các khối và chân trang (`.tt-song`) | Phân tách nội dung mềm mại, đồng bộ nhận diện |
| Sao lấp lánh (`.lap-lanh`) và vệt sáng quét (`.anh-bong`) | Một hệ lấp lánh nhẹ dùng đồng đều, xem mục 10 |
| Chủ đề Giáng sinh (`noel.css`) | Tự bật 21/12/2026 đến hết 05/01/2027, xem mục 10 |

### 7.1. Triển khai kỹ thuật

- `effects.css`: định dạng hiệu ứng, thanh bước đặt lịch và điều chỉnh responsive.
- `effects.js`: xử lý Scroll Reveal bằng IntersectionObserver, hỗ trợ điều hướng bằng bàn phím và chế độ giảm chuyển động.
- `trang-tri.css`: định dạng họa tiết dấu chân, hình cún ló đầu và mép sóng chân trang.
- `decor.css`: dải tiêu đề, nét cọ, biểu tượng và thành phần trang trí dùng chung.

Hiệu ứng Scroll Reveal sử dụng thời gian chuyển động `0.55s`, với khoảng dịch chuyển `24px` trên desktop và `12px` trên điện thoại.

Các hiệu ứng chuyển động chính hỗ trợ `prefers-reduced-motion` nhằm hạn chế chuyển động không cần thiết. Nội dung Scroll Reveal vẫn được hiển thị khi người dùng yêu cầu giảm chuyển động hoặc trình duyệt không hỗ trợ IntersectionObserver.

## 8. Màn hình đặt lịch

Đặt lịch gồm 3 bước thao tác và màn hoàn tất. Thanh tiến trình hiển thị: **Bé và dịch vụ → Groomer và giờ → Xác nhận → Hoàn tất**.

**Bố cục:** máy tính chia hai cột, cột phải rộng `336px` chứa thông tin và giá; từ `991px` trở xuống còn một cột và có thanh dưới cùng ghi tổng tiền, groomer, giờ và nút chính.

### Bước 1 – Bé và dịch vụ

- Danh sách thẻ bé để chọn (tối đa 3), nút "Thêm nhanh bé" mở ô nhập tên, cân nặng, loài, độ dài lông.
- Danh sách dịch vụ cho từng bé (tối đa 4); dịch vụ trùng thành phần bị làm mờ và ghi lý do.
- Gợi ý Trọn gói khi không đắt hơn các dịch vụ đang chọn.
- Khối "Giá tạm tính" theo từng bé và nút `.btn-primary` "Chọn groomer và giờ".

### Bước 2 – Groomer và giờ

- Cách xếp: Nối tiếp hoặc Cùng lúc (khi có từ 2 bé).
- Thẻ groomer (ảnh, chuyên môn) và lựa chọn "Bất kỳ".
- Dải 7 ngày, ngày hết chỗ ghi rõ; giờ bắt đầu chia buổi Sáng, Chiều, Tối.
- Không còn giờ thì hiện thông báo và các giờ gần nhất còn trống.
- Nút `.btn-cta` "Giữ chỗ 10 phút"; nút `.btn-ghost` "Sửa bé và dịch vụ".

### Bước 3 – Xác nhận và thanh toán

- Dải đếm ngược giữ chỗ dính dưới Header.
- Thẻ xác nhận: ngày giờ, số bé, cách xếp, chi tiết giá từng bé, nút `.btn-outline` "Đổi giờ".
- Chọn cách thanh toán, xác nhận đồng ý chính sách lịch hẹn. Nút `.btn-cta` hiển thị "Xác nhận đặt lịch" đối với lịch không yêu cầu cọc hoặc "Thanh toán cọc" kèm số tiền tương ứng đối với lịch yêu cầu đặt cọc.
- Cột phải: tổng tiền, mã giảm giá, nút `.btn-danger-outline` "Bỏ giữ chỗ".

### Màn hoàn tất

- Báo đặt lịch thành công, nút "Xem lịch hẹn" và "Đặt tiếp cho bé còn lại".

## 9. Thành phần bổ sung (22/12/2026)

Chỉ dùng màu, bo góc và nút CTA có sẵn ở các mục trên; không thêm màu mới.

- **Dải chào (Trang chủ):** thẻ nền trắng, viền mảnh, viền trái `4px` màu chính; hình tròn `44px` nền `#E8F5F3` có icon dấu chân, hai dòng chữ, nút CTA và nút đóng. Điện thoại xếp dọc, nút rộng hết khung. Chỉ hiện khi bé còn tối đa 7 ngày là đến hạn hoặc đã quá hạn.
- **Khối điểm (Giỏ hàng, Thanh toán):** partial dùng chung `_TomTatDiem`; số điểm lớn trên nền `#E8F5F3`, dòng nhỏ hạng và hệ số, thanh tiến độ lên hạng chỉ cho hạng Thành viên. Phí giao là một dòng: hạng Bạc/Vàng thấy giá gốc gạch ngang và chữ "Miễn phí" màu chính.
- **Thẻ đổi điểm (Thành viên):** nền trắng, viền `#B8DCD7`, vòng tròn màu chính có dấu tích, mã trong khung nét đứt, nút "Chép mã"; lỗi dùng màu cảnh báo `#FFF1E3`/`#6B3A00`.
- **Trang chủ (cập nhật ở mục 10):** thứ tự khối Hero, PawCare trong vài con số, Cam kết, Dịch vụ nổi bật (dải chào ở đầu khối), Quy trình 4 bước, Flash sale và bán chạy, Thành viên thân thiết, Khách hàng nói gì, Về PawCare, Hỏi đáp. Khối số liệu chỉ hiện khi đủ ngưỡng (`ThongKeTrangChu`). Trên điện thoại Trang chủ không có thanh dính ở đáy; nút "Đặt lịch ngay" nằm ở hero và các khối nội dung, nút Trợ lý theo `Site:SomeeAds` (88 px hoặc 20 px).
- **Chuyển động:** bong bóng hero, vòng sáng nút CTA, ảnh hero trôi (tối đa `24px`), đếm số `1,4 s`, thẻ nghiêng (tối đa `4°`, chỉ khi có chuột) đều tắt khi `prefers-reduced-motion: reduce`.

## 10. Hoàn thiện giao diện (22/12/2026, đợt 3)

- **Hero:** tiêu đề ngắt dòng cố định "Chăm sóc thú cưng," / "an tâm từng khoảnh khắc" (`text-wrap: balance`); gạch nền san hô `var(--color-accent)` dưới "an tâm" vẽ từ trái trong `0,7 s`; các dòng chỉ fade-up nhẹ lần lượt. Nút "Đặt lịch ngay" dùng `btn btn-cta` kèm icon chân thú vẫy, vệt sáng quét `4 s` một lần, vòng sáng lan (`scale(1,06; 1,35)` để không tràn ngang ở điện thoại); tất cả dừng khi hover hoặc focus.
- **Hệ lấp lánh dùng chung** (`css/lap-lanh.css`, nạp ở layout khách; Admin không nạp): partial `_LapLanh` đặt 2–4 ngôi sao 4 cánh (`.lap-lanh > .ll`) ở góc khối, nhấp nháy mờ–hiện `3,6 s` lệch pha qua `--d`; màu `#7FD1C5` trên nền sáng, `#CFF3EC` trên nền xanh đậm, độ mờ tối đa `.7`. Quy tắc: sao chỉ ở mép và góc (khối có chữ sát mép như tiêu đề trang, đầu khối và chân trang chỉ dùng dải mép trên/dưới), `pointer-events: none`, tối đa 4 sao mỗi khối và 12 sao trong một màn hình, không dùng JavaScript. `.anh-bong` là vệt sáng quét chéo một lần (`0,9 s`) khi rê chuột hoặc focus bàn phím. Dưới `prefers-reduced-motion: reduce` sao đứng yên (mờ `.45`), vệt sáng tắt. Đã áp: tiêu đề trang (`_PageHero`: Dịch vụ, Cửa hàng, Giỏ, Thanh toán, Lộ trình, Đặt lịch hoàn tất), khối số liệu, đầu khối Dịch vụ nổi bật, khung điểm ở Giỏ/Thanh toán, banner Thành viên, chân trang; `.anh-bong` ở thẻ sản phẩm và thẻ Cam kết.
- **PawCare trong vài con số** (nền `#00443D → #00665C`, tiêu đề "PawCare trong vài con số"): các ô gồm số dịch vụ đang bán, số groomer đang hoạt động, số giống có dữ liệu lộ trình (lấy từ `CareBreeds`, hiện 36 giống; bảng `BreedCareCycles` chỉ có 1 dòng nên không dùng), điểm đánh giá trung bình (chỉ khi từ **5** lượt) và số bé đã chăm (chỉ khi từ **30**, không tính lịch mẫu `DEMO-`). Khối chỉ hiện khi có từ **3** ô đạt, nếu không thì ẩn cả khối. Số có sẵn trong HTML, JavaScript chỉ đếm lên `1,4 s` khi cuộn tới (reduced-motion: hiện thẳng).
- **Cam kết của PawCare** (nền `#F4FAF9`, liền ngay dưới khối số liệu): 4 thẻ lấy số từ `BookingRules` (hoàn cọc `FullRefundHours`, giữ chỗ `HoldMinutes`) và `LoyaltyRules` (điểm, đổi điểm); số lớn gradient `#006F63 → #008577`, hover nâng nhẹ kèm vệt sáng. Không có khối đối tác hay khách hàng tiêu biểu.
- **Thẻ hạng** (`css/the-hang.css`, `js/the-hang.js`, ở Trang chủ và trang Thành viên): Thành viên teal `#006F63 → #00766A` (chữ trắng; điểm cuối chỉnh từ `#00A090` vì trắng trên `#00A090` chỉ đạt 3,3:1, và còn phải chịu thêm vệt sáng `6%` đi qua), Bạc kim loại `#EEF1F3 → #B7C0C6 → #F6F8F9 → #A9B3BA` (chữ `#1F2A30`), Vàng kim loại `#F8E7A8 → #D2A63A → #FCF2CB → #C4932A` (chữ `#3A2A05`; màu vàng chỉ dùng cho hạng Vàng). Vệt sáng quét `5 s`, nghiêng tối đa `10°` theo con trỏ (chỉ `pointer: fine`), huy hiệu hạng; hạng hiện tại có nhãn "Hạng của bạn". Dữ liệu lấy từ `LoyaltyRules.CacHang`.
- **Chân trang:** xem mục 6 (rộng theo container, 4 cột, bản quyền căn giữa, mobile đủ cún và mèo).
- **Quảng cáo Somee** (khóa `Site:SomeeAds`): class `has-host-ads` (mặc định) hoặc `no-host-ads` trên `<body>`. Có quảng cáo: nút Trợ lý cách đáy ≥ `88px`, chân trang đệm `72px`. Không quảng cáo: nút Trợ lý cách đáy ≥ `20px`, chân trang đệm `24px` (điện thoại vẫn `72px` để nút tròn không che dòng bản quyền). Không ẩn quảng cáo bằng CSS hay JavaScript.
- **Chủ đề Giáng sinh** (`Services/ChuDeGiangSinh.cs`, `css/noel.css`): tự bật từ **21/12/2026** đến hết **05/01/2027**. Gồm nơ đỏ ở nhãn Flash sale, mũ Noel trên linh vật ở Hồ sơ bé và trên hình cún, mèo ở chân trang Trang chủ, 6 bông tuyết ở hero (chỉ máy tính bảng trở lên). Trang Lộ trình không đội mũ.
- **Tương phản:** `tests/e2e/tuong-phan.js` kiểm 43 cặp màu (trang chủ, chân trang, Thành viên, Giỏ) từ computed style, tính cặp xấu nhất trên nền gradient; chữ thường ≥ 4,5:1, chữ lớn và biểu tượng ≥ 3:1, tất cả đạt (thấp nhất: nút CTA 4,97; thẻ Thành viên 4,93; thẻ Vàng 4,99; liên kết chân trang 4,69; số gradient Cam kết 4,54 trên ngưỡng 3).
- **Chừa chỗ cho hiệu ứng sau này:** CSS mới đặt trong file riêng và dùng tiền tố `pc-`.
