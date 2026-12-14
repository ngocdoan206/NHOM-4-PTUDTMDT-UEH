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

Các màu dưới đây chỉ dùng cho Header, được khai báo trong `:root` của `css/style.css`.

| Vai trò | Mã màu | Biến CSS | Ghi chú |
| :--- | :--- | :--- | :--- |
| Nền Header | `#E8F5F3` | `--color-header-bg` | Teal rất nhạt, tách Header khỏi nền web. |
| Đường kẻ dưới Header | `#B8DCD7` | `--color-header-line` | Chỉ trang trí, đường kẻ mảnh 1px. |
| Cam đậm hơn Accent | `#EF6551` | `--color-accent-hover` | Viền thanh giữ chỗ đã hết hạn; nút "Đặt lịch" trên Header dùng màu Chính. |
| Vầng sáng focus ô tìm kiếm | `#BFDEDB` | `--color-focus-ring` | Dùng kèm viền `#00665C` khi focus. |

### 1.3. Màu dùng lại và màu tạm

- **Màu viền (`--color-border`):** dùng lại Text phụ `#5C6570`.
- **Màu nền khối phụ (`--color-surface`):** dùng lại màu nền Card `#FFFFFF`.
- **Màu khung ảnh giả (`--color-placeholder`):** `#D9D9D9`. Đây là màu **tạm** cho khung ảnh giả, sẽ xóa khi thay bằng ảnh thật.

### 1.4. Quy tắc dùng màu

- Mọi mã màu chỉ được khai báo trong `:root`. Phần còn lại của CSS dùng `var(--tên-biến)`.
- Màu logo `#00A090` chỉ dùng trang trí, không dùng cho chữ (độ tương phản trên nền trắng thấp).
- Màu `#C93F2A` chỉ dùng cho nút hành động chính, các điểm nhấn gắn với nút đó và nhãn Flash sale. Màu này thay `#FC7060` ở nút vì chữ trắng trên `#C93F2A` đạt tương phản 4,97:1, còn trên `#FC7060` chỉ đạt 2,75:1.
- Màu `#FC7060` chỉ dùng trang trí (nét gạch dưới tiêu đề, huy hiệu số giỏ hàng, nền đồng hồ flash sale với chữ tối), không dùng cho chữ, nút hành động chính hay vòng focus.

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

### 2.1. Ngắt dòng

- Tiêu đề H1, H2, H3 cân dòng (`text-wrap: balance`).
- Đoạn văn và mục danh sách tránh để một từ lẻ ở dòng cuối (`text-wrap: pretty`).
- Số tiền, nhãn, giờ hẹn và tên bé không xuống dòng (`white-space: nowrap`).
- Tên mặt hàng dài thì xuống dòng, không tràn khỏi thẻ.

## 3. Khoảng cách (Spacing)

- **8px:** Khoảng cách nhỏ (giữa các dòng chữ liền kề).
- **16px:** Khoảng cách tiêu chuẩn (padding trong thẻ card, nút bấm).
- **24px:** Khoảng cách trung bình (giữa các section nhỏ).
- **32px, 48px & 64px:** Khoảng cách lớn (giữa các section chính của trang).

Bố cục theo lưới **8px**: khoảng cách giữa các khối và nút là bội số của 8.

## 4. Logo dự án

- **Logo vuông (Dùng cho Header/Favicon):** 
  ![Logo vuông](../backend/PawCare.Web/wwwroot/images/logo/logo-icon.png)
- **Logo đầy đủ (Dùng cho Footer/Giới thiệu):**
  ![Logo đầy đủ](../backend/PawCare.Web/wwwroot/images/logo/logo-full.png)

## 5. Các mốc hiển thị (Responsive Breakpoints)

- **Mobile (điện thoại):** kiểm thử ở `390px`; áp dụng khi `max-width: 599px`
- **Tablet (máy tính bảng):** kiểm thử ở `768px`; áp dụng khi `max-width: 1023px`
- **Desktop (máy tính):** kiểm thử ở `1366px`; là bố cục mặc định
- **Tablet (Máy tính bảng):** `768px` 
- **Desktop (Máy tính bàn/Laptop):** `1366px`

## 6. Quy ước đặt tên & Thành phần dùng chung

- **Thành phần dùng chung:**
  - **Nút bấm (Buttons):** Bo góc `border-radius: 8px`, cao `40px` (`48px` ở thanh dưới cùng trên điện thoại), cách nhau `8px`. Có hiệu ứng chuyển màu mượt (`0.2s`). Các nút cùng hàng rộng bằng nhau; trên điện thoại xếp dọc, rộng 100%.

| Class | Dùng cho | Nền / viền / chữ | Hover |
| :--- | :--- | :--- | :--- |
| `.btn-cta` | Hành động chính, mỗi màn một nút ("Giữ chỗ 10 phút", "Xác nhận đặt lịch") | Nền `#C93F2A`, chữ Trắng | Nền `#B23624` |
| `.btn-primary` | Hành động chuyển bước, lưu | Nền `#007A6E`, chữ Trắng | Nền `#00665C` |
| `.btn-soft` | Hành động phụ trợ (thêm nhanh, đặt tiếp) | Nền `#E8F5F3`, chữ `#00665C` | Nền `#D3ECE8` |
| `.btn-outline` | Hành động phụ | Nền Trắng, viền và chữ `#007A6E` | Nền `#00665C`, chữ Trắng |
| `.btn-ghost` | Quay lại, hủy thao tác | Nền trong suốt, chữ `#007A6E` | Nền `#E8F5F3`, chữ `#00665C` |
| `.btn-danger-outline` | Bỏ, hủy lịch | Nền Trắng, viền và chữ `#B3261E` | Nền `#B3261E`, chữ Trắng |

  - **Thẻ (Cards):** Nền Trắng, bo góc `12px`.
  - **Header:** nền `#E8F5F3`, đường kẻ dưới `1px` màu `#B8DCD7`. Logo bên trái; tiếp theo là menu (Trang chủ, Dịch vụ & Sản phẩm, Lộ trình chăm sóc, Báo giá, Giới thiệu, Hỏi đáp), nút tìm kiếm, nút Đặt lịch, giỏ hàng và khu tài khoản. Từ `1279px` trở xuống, menu và ô tìm kiếm gom vào nút ☰.
    - **Menu:** chữ `#212529`. Hover: chữ `#00665C`, nền trắng, viền `#00665C`. Trang hiện tại (`aria-current`): chữ `#007A6E`, nền trắng, viền `#007A6E`.
    - **Ô tìm kiếm:** nền trắng, viền `1px` `#5C6570`, bo tròn hoàn toàn (`999px`), icon kính lúp bên trái. Hover: viền `#007A6E`. Focus: viền `#00665C` kèm vầng sáng `#BFDEDB`. Nhãn "Tìm kiếm" chỉ dành cho trình đọc màn hình.
    - **Giỏ hàng:** ô vuông `40px`, nền trắng, viền `1px` `#5C6570`, bo góc `8px`, icon giỏ hàng màu Chính `#007A6E`.
  - **Footer (chân trang):** 4 cột và một hàng dưới.
    - Cột 1: logo, giới thiệu, địa chỉ, hotline, giờ mở cửa.
    - Cột 2: Dịch vụ.
    - Cột 3: Mua sắm.
    - Cột 4: Hỗ trợ.
    - Hàng dưới: liên kết các trang chính sách (Đặt lịch, hủy và cọc · Đổi trả · Vận chuyển và lấy tại tiệm · Thanh toán · Bảo mật thông tin · Điều khoản sử dụng · Quy định tiếp nhận thú cưng) và dòng bản quyền.
  - **Biểu tượng (Icons):** dùng SVG inline theo phong cách outline của thư viện Lucide, kích thước `20px`, `stroke-width="2"`, màu kế thừa qua `currentColor`. Không dùng file ảnh hoặc emoji làm icon giao diện.
  - **Liên kết và focus:** liên kết chữ màu Chính `#007A6E`, hover `#00665C`. Focus bàn phím (`:focus-visible`): vòng viền `3px` màu `#00665C`, cách `2px`.
- **Quy ước viết code giao diện:**
  - Tên class viết theo kiểu `kebab-case` (VD: `product-card`, `btn-primary`).
  - Tên file hình ảnh/logo viết chữ thường, không dấu, cách nhau bằng gạch ngang.

## 7. Hiệu ứng và trang trí

| Hiệu ứng | Mục đích |
|---|---|
| Banner trang chủ tự chuyển, có nút tạm dừng | Giới thiệu nhiều ưu đãi trong một khung mà khách vẫn kiểm soát được |
| Nội dung hiện dần khi cuộn (`.scroll-reveal`) | Dẫn mắt theo từng khối nội dung |
| Thanh bước đặt lịch làm nổi bước hiện tại | Khách biết đang ở bước nào, còn bao nhiêu bước |
| Thẻ, nút, ảnh đổi trạng thái khi rê chuột hoặc focus | Cho biết phần tử bấm được |
| Đồng hồ đếm ngược flash sale và giữ chỗ | Cho biết thời gian còn lại, do máy chủ cung cấp mốc |
| Nút phát video nhấp nháy ở trang Giới thiệu | Gợi ý bấm xem video |
| Ngăn kéo bộ lọc, toast "đã thêm vào giỏ" | Phản hồi thao tác mà không tải lại trang |
| Mép gợn sóng giữa các khối và ở chân trang | Phân tách khối nội dung mềm mại, đồng bộ nhận diện |

Mọi chuyển động đều tắt hoặc giảm khi người dùng bật `prefers-reduced-motion`.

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
- Chọn cách thanh toán, ô đồng ý chính sách lịch hẹn, nút `.btn-cta` "Xác nhận đặt lịch".
- Cột phải: tổng tiền, mã giảm giá, nút `.btn-danger-outline` "Bỏ giữ chỗ".

### Màn hoàn tất

- Báo đặt lịch thành công, nút "Xem lịch hẹn" và "Đặt tiếp cho bé còn lại".
