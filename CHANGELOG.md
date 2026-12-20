# Lịch sử thay đổi

Ghi theo kiểu [Keep a Changelog](https://keepachangelog.com/vi/1.1.0/). Ngày lấy theo lịch sử Git; số sau dấu `#` là số Pull Request.

## Điểm nhóm bổ sung so với kế hoạch ban đầu

| Bổ sung | Vấn đề | Lý do |
|---|---|---|
| Xác thực email bằng OTP | Tài khoản rác | Mã được lưu dạng băm và giới hạn số lần gửi |
| Giữ chỗ 10 phút và khóa dòng | Hai khách cùng chọn một giờ | 66,7% người khảo sát phải nhắn tin chờ biết giờ trống, nên giờ đã hiện trên web phải đặt được |
| Đặt cọc chỉ áp với khách từng không đến | Khách giữ giờ rồi không đến | Chỉ 29,4% người khảo sát muốn trả trực tuyến khi đặt lịch, nên không buộc mọi khách đặt cọc |
| Đặt 1–3 bé, cùng lúc hoặc nối tiếp | Mỗi lần chỉ đặt được cho một bé | 13,7% người khảo sát nuôi cả chó và mèo |
| Chặn chọn trùng phần dịch vụ | Chọn cả combo lẫn dịch vụ lẻ nằm trong combo | Tránh tính tiền hai lần |
| Lấy tại tiệm, giữ hàng 3 ngày | Khách muốn xem hàng trước khi nhận | 62,7% người khảo sát lo hàng giả |
| Gợi ý mã giảm giá kèm lý do | Khách không biết mã nào dùng được | Mỗi mã không dùng được đều ghi rõ lý do |
| Khách xác nhận giá mới sau check-in | Giá thực tế khác giá đã báo | Khách đồng ý thì mới áp giá mới |
| Trợ lý theo kịch bản, không dùng AI | Khách có câu hỏi lặp lại | Không tốn phí API và chỉ trả lời từ dữ liệu thật của hệ thống |
| Màu nút #C93F2A | Chữ trắng trên nút cam khó đọc | Độ tương phản 4,97:1, so với 2,75:1 của màu #FC7060 |
| Tự áp migration và giảm dung lượng tải | Không cập nhật được CSDL Somee từ máy; trang chủ tải nặng | Ứng dụng tự cập nhật CSDL khi khởi động; trang chủ giảm từ 3.374 KB còn 593 KB |

## 20/12/2026: khách demo chính và mã giảm giá demo

### Thêm

- Mã giảm giá công khai cho demo cục bộ (`DEMO10`, `DEMO50K`, `DEMODON500`, `DEMOHETHAN`, `DEMOHETLUOT`), hạn tính từ ngày chạy; chỉ nạp ở Development hoặc khi `Seed:Demo:Enabled = true`.
- `khachdemo@pawcare.vn` được bổ sung 2 bé, hạng Bạc, điểm dùng được và điểm chờ, một lần thu hồi, một voucher đổi sẵn, đơn hàng đã giao, lịch đã hoàn thành và lịch sắp tới. Hạng Bạc nhờ một bút toán Cộng có tiền tính điểm đúng ngưỡng (hạng tính theo chi tiêu 12 tháng, không theo điểm), nên không tụt khi tính lại.
- Cờ `Seed:KhachDemo:Enabled` (mặc định tắt, không có trong `appsettings*.json`): ở môi trường thật chỉ bổ sung bé, điểm, hạng Bạc, voucher đổi sẵn cho `khachdemo@pawcare.vn` nếu tài khoản đã có; không tạo tài khoản, không nạp đơn, lịch hay mã công khai.
- 12 ca test mới (tổng 240 ca, đạt hết).

## 20/12/2026: rà soát web, SEO và dọn tài liệu

### Thêm

- SEO cơ bản: `meta description` mặc định ở layout và mô tả riêng cho Trang chủ, Dịch vụ & Sản phẩm, Lộ trình, Báo giá, Giới thiệu, Hỏi đáp, chi tiết sản phẩm (đặt bằng `ViewData["Description"]`); thẻ `og:title`, `og:description`, `og:type`, `og:url` và `canonical`.
- Địa chỉ gốc đọc từ khóa cấu hình `Site:BaseUrl` (giá trị cho máy phát triển ở `appsettings.Development.json`), không dùng header Host; thiếu khóa thì bỏ `canonical` và `og:url`.
- `/robots.txt` và `/sitemap.xml` do ứng dụng sinh; sitemap chỉ có trang công khai và dịch vụ, sản phẩm đang bán, thiếu `Site:BaseUrl` thì trả 404.
- `meta robots noindex` cho trang riêng tư: tài khoản, giỏ, thanh toán, đơn, đặt lịch, hồ sơ bé, thành viên, quản trị.
- 12 ca test mới (SEO, một thẻ h1, đặt bé song song); `TestApp` hỗ trợ `PAWCARE_TEST_CHUOI_KET_NOI`.

### Sửa

- Trang Đăng nhập, Đăng ký và Xác thực email có đúng một thẻ h1, giữ nguyên cỡ chữ.
- Nhãn Flash sale (chữ trắng trên `#FC7060`, 2,75:1) đổi sang `#C93F2A` (4,97:1); axe không còn lỗi tương phản ở các trang công khai.
- Giới hạn 10 bé khóa theo dòng người dùng nên các yêu cầu song song không vượt giới hạn.
- Xác nhận đặt lịch trả tại tiệm cập nhật có điều kiện (còn chờ thanh toán và còn hạn giữ chỗ).
- Development không còn sập khi còn migration chưa áp: bỏ qua nạp dữ liệu mẫu và ghi cảnh báo.
- `Stores.MaxLengthForKeys = 128` đặt rõ trong `Program.cs`; bỏ cảnh báo CS8632, CS9113, CS0105; chính tả "tùy" thống nhất.

### Xóa

- Bốn tài liệu phụ (rà soát web, bản tổng hợp cập nhật, dữ liệu demo, kiểm thử); nội dung còn dùng được chuyển sang `docs/TaiLieuChoNhaPhatTrien.md` (mục Dữ liệu demo cục bộ, Kiểm thử, Hạn chế đã biết).

## Cập nhật sau 16/12/2026

Báo cáo nộp ngày 15/12/2026 là bản tham chiếu; mục này chỉ bổ sung.

### Thêm

- Lộ trình chăm sóc tính chu kỳ theo 6 nhóm lông, có mục "Nguồn tham khảo", bản đồ 3 chặng; nút "Đặt lịch ngày này" nối sang Đặt lịch với "Thêm nhanh bé" điền sẵn.
- Giới hạn 10 bé mỗi tài khoản và 5 bé tạo trong 1 phút.
- Dữ liệu demo `@pawcare.test`, chỉ chạy ở Development hoặc khi `Seed:Demo:Enabled = true`.
- Kiểm thử tích hợp trên LocalDB riêng, kiểm thử Migrate, kịch bản Playwright `f4`.

### Sửa

- Giống là bắt buộc ở trang Lộ trình; chu kỳ không còn lấy từ bảng cũ chỉ có một giống.

### Bảo mật

- Dữ liệu demo cũ không còn chạy ở production theo mặc định.
- `.devcontainer/docker-compose.yml` đọc mật khẩu SQL Server dev từ biến môi trường `MSSQL_SA_PASSWORD` (có giá trị mặc định dành riêng cho dev); tài liệu không còn ghi tài khoản quản trị.

### Tài liệu

- Đưa nội dung cập nhật vào đúng mục của các tài liệu thiết kế, bỏ mục "Cập nhật sau 16/12/2026" ở cuối từng file.
- Viết lại `docs/HuongDanSuDung.md` (A3, A5, A12; thêm A14 Thành viên thân thiết, B10 Quản lý điểm thành viên) kèm ảnh mới trong `docs/images/hdsd`.
- Thêm skill `skills/lam-web-thuong-mai-dien-tu/SKILL.md`.

### Xóa

- `docs/giao-viec/`, `backend/db/` (script SQL chạy một lần, ứng dụng tự áp dụng migration) và 13 ảnh `.webp` ở `docs/images/` không còn được tài liệu nào dùng.

## [Chưa phát hành]

### Thêm

- Gợi ý khi gõ ở ô tìm kiếm đầu trang: tối đa 6 mục, từ 2 ký tự, tìm được khi không dấu.

### Thay đổi

- Trang Thành viên thiết kế lại: banner theo hạng, thanh tiến độ có chú chó, đổi điểm bằng nút −/+, thanh kéo và vé xem trước (xác nhận ngay trên trang), voucher có nút chép mã, lịch sử 6 dòng kèm "Xem tất cả". Tệp `thanh-vien.css` chỉ nạp ở trang này.
- Trang Lộ trình chăm sóc thiết kế lại: bản đồ 3 chặng 30 ngày có đường đi, linh vật đi theo cuộn trang, thẻ mốc kế tiếp có nút "Đặt lịch ngày này"; màn hình hẹp hiện danh sách dọc. Công thức lộ trình không đổi. Khách đã đăng nhập chọn nhanh thông tin từ hồ sơ bé.
- Hồ sơ bé: nhập tuổi theo năm và tháng (hoặc "chưa rõ tuổi") thay cho ngày sinh; tuổi tự tăng theo thời gian. Thẻ bé có nút "Đặt lịch cho bé", "Xem lộ trình", form có thẻ xem trước. Có migration `PetTuoiThayNgaySinh` đổi ngày sinh cũ thành tuổi.

### Bảo mật

- Điểm thành viên: quà hạng Vàng chỉ tặng sau thời gian chờ đổi trả; thu hồi điểm theo số tiền hoàn một phần và không trừ điểm nợ hai lần; điều chỉnh tay của admin giới hạn theo lần và theo 24 giờ, bắt buộc có lý do, không tự chỉnh cho mình. Trang chi tiết đơn của admin có khung "Điểm thành viên" để thu hồi điểm.
- Khóa tài khoản 15 phút sau 5 lần đăng nhập sai liên tiếp.

### Sửa

- Lỗi giỏ hàng trên màn hình điện thoại.

## [1.0.0] – 13/12/2026

Bản triển khai trên Somee.

### Thêm

- Gợi ý mã giảm giá khi thanh toán và trạng thái "Hết lượt". (#170)
- Video giới thiệu phát qua YouTube. (#172)

### Thay đổi

- Ứng dụng tự áp migration khi khởi động ở môi trường Production. (#171)
- Nén ảnh và phản hồi, tải lười ảnh và video; đẩy nút Trợ lý và thanh đặt lịch lên trên quảng cáo Somee. (#172)
- Bật lại quảng cáo Somee bằng cách không nén HTML. (#173)

### Sửa

- Thông báo bị lặp, email ở chân trang, chuyển hướng trang Privacy; dọn mã không dùng. (#170)
- Ô nhập mã OTP gõ bị lặp số. (#173)

## [0.9.0] – 12/12 đến 13/12/2026

Bổ sung và hoàn thiện sau bản MVC đầu tiên.

### Thêm

- Hiệu ứng, responsive và trang trí giao diện. (#139)
- Danh sách yêu thích và đã xem gần đây. (#134)
- Video giới thiệu có chương ở trang Giới thiệu, favicon PawCare, ảnh groomer. (#154, #155, #159)
- Đặt lịch cho 1–3 bé, cùng lúc hoặc nối tiếp; chặn chọn trùng phần dịch vụ; chuyển báo giá sang đặt lịch không phải nhập lại. (#162)
- Đặt cọc 20% theo số lần lỡ hẹn, hoàn 100% hoặc 50% khi hủy, tự nhả lịch sau 15 phút, lịch Admin kéo thả, danh sách chờ tại quầy. (#165)
- Xác thực email bằng mã OTP khi đăng ký. (#164)
- Thẻ sản phẩm mới, flash sale, thêm giỏ không tải lại trang, bộ lọc tự động, thanh toán một trang, lấy tại tiệm. (#163)
- Trang Hỏi đáp, 7 trang chính sách, groomer ở trang Giới thiệu, chân trang mới. (#166)
- Trợ lý PawCare trả lời theo kịch bản. (#167)
- Trang chủ mới, trang trí toàn website, khách xác nhận giá mới. (#168)

### Thay đổi

- Giới hạn cân nặng thống nhất 1–70 kg. (#153)
- Giao diện quản trị và trang đăng nhập Admin. (#157, #161)
- Đặt lịch và lịch tại quầy dùng chung cách tính giá theo phụ thu; phụ thu cho mèo cố định 50.000 ₫ mỗi dịch vụ có phụ thu. (#160)
- Thống nhất định dạng số điện thoại, quy tắc mật khẩu và thông báo biểu mẫu bằng tiếng Việt. (#160)
- Lộ trình chăm sóc hiện dạng dòng thời gian, đánh giá dạng thẻ, dùng chung danh sách giống. (#169)
- Gia hạn các đợt flash sale mẫu. (#168)

### Sửa

- Lỗi hiển thị ở trang sản phẩm. (#156)
- Thiếu khóa VNPay thì ẩn lựa chọn VNPay thay vì làm sập trang. (#158)
- Tràn khung ở màn hình 375 px và 320 px. (#166, #168)
- Bộ lọc danh mục rỗng, chọn lại cách thanh toán sau khi hủy VNPay, ghi nhận kết quả VNPay đến muộn, liên kết gợi ý sản phẩm. (#169)

## [0.5.0] – 08/12 đến 09/12/2026

Chuyển từ frontend tĩnh sang ASP.NET Core MVC với các chức năng F01–F23. Phần nền (model, CSDL, VNPay) được chuẩn bị từ 27/11 đến 07/12.

### Thêm

- Khung dự án, Codespaces kèm SQL Server, model và dữ liệu mẫu. (#82, #83, #84, #85, #122)
- Thanh toán VNPay (F11). (#124)
- Đăng ký, đăng nhập, hồ sơ bé, giữ chỗ, phiếu kết quả (F01–F03, F08, F21). (#114, #119, #121, #117, #118)
- Danh sách, chi tiết, tìm kiếm và lọc (F04–F06). (#115)
- Giỏ hàng, đặt hàng, theo dõi và hủy đơn, lộ trình chăm sóc (F09, F10, F12, F22). (#131, #132)
- Mã giảm giá và phí giao hàng (F16, F17). (#144)
- Báo giá, quản lý dịch vụ, sản phẩm, groomer, đơn hàng và Dashboard (F07, F13–F15, F20). (#145)
- Trang chủ động và đánh giá (F19, F18). (#146, #147)

### Thay đổi

- Chuyển giao diện frontend sang Razor View. (#116)
- Đầu trang một hàng với menu tài khoản thả xuống. (#148)

### Sửa

- Khối lặp trong `Program.cs`, giờ Việt Nam ở VNPay, nạp Bootstrap, hiển thị số lượng giỏ hàng, giới hạn cân nặng. (#137, #138, #140–#143)

## [0.1.0] – 10/11/2026

Bản frontend tĩnh (HTML, CSS, JavaScript), đăng trên GitHub Pages.

### Thêm

- Trang chủ, danh sách, chi tiết, giới thiệu.
- Tìm kiếm, lọc, giỏ hàng lưu bằng `localStorage`, tính giá dịch vụ.
- Luồng đặt lịch mô phỏng, trang nhân viên, trạng thái mở cửa. (#79)

