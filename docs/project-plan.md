# Project Plan – PawCare

> Website spa và grooming thú cưng tại TP.HCM: đặt lịch theo giờ trống của từng groomer, báo giá tự động, lộ trình chăm sóc theo hồ sơ bé, giỏ hàng cho sản phẩm và luồng đặt lịch riêng cho dịch vụ.

**Thời gian dự án:** 15/10 – 15/12/2026. Sản phẩm và nội dung báo cáo hoàn thành trước **10/12**; từ 11/12 đến 15/12 dành cho format, hoàn thiện báo cáo và chuẩn bị slide thuyết trình.

**Trạng thái:** Chưa bắt đầu · Đang làm · Chờ review · Hoàn thành

---

## 1. Thành viên và vai trò
 
Vai trò là vai trò chính, không giới hạn công việc. Các thành viên phối hợp, hỗ trợ nhau khi tích hợp và kiểm thử, và phải giải thích được phần việc mình phụ trách.
 
| STT | Họ tên | Phần code (cập nhật 30/11/2026) | Việc khác |
|---:|---|---|---|
| 1 | Ngọc Đoàn | Model, CSDL, dữ liệu mẫu; F01, F02; F11 VNPay, F16 Voucher, F12 Theo dõi và hủy đơn; F24, F25, F26 (bổ sung 13/12/2026) | Trưởng nhóm, điều phối, tổng hợp báo cáo |
| 2 | Hà | F03 Hồ sơ bé, F07 Báo giá, F21 Phiếu kết quả, F22 Lộ trình chăm sóc | Giao diện, responsive, hiệu ứng; slide |
| 3 | Hạnh | F04, F05, F06, F19, F18 (danh mục, chi tiết, tìm kiếm, trang chủ, đánh giá) | |
| 4 | Ngọc Phạm | F09 Giỏ hàng, F10 Đặt hàng, F17 Phí giao hàng | Format báo cáo |
| 5 | Đạt | F14 Groomer và ca làm, F08 Giờ trống, giữ chỗ, chống trùng | |
| 6 | Giao | F13 Quản lý dịch vụ, sản phẩm; F15 Quản lý đơn, lịch hẹn; F20 Dashboard | |
| 7 | Nghi | F23 Yêu thích, đã xem gần đây; triển khai Somee | Kiểm thử tích hợp, bảo mật (Chương IV) |

> Vai trò ban đầu (19/10) đã điều chỉnh ngày 30/11/2026. Tiến độ thực tế và các PR tương ứng ghi ở cuối file. Người viết mục Chương III là người code chức năng đó.
 
### Quy ước làm việc
 
- Mỗi công việc có **một người chịu trách nhiệm chính** và một GitHub Issue tương ứng.
- Thay đổi vào nhánh chính qua Pull Request, người duyệt khác người viết.
- Mọi lần dùng AI được ghi vào `AI_USAGE_LOG.md`; code do AI sinh ra phải được người phụ trách kiểm tra và hiểu trước khi tích hợp.

---
 
## 2. Các giai đoạn
 
| Giai đoạn | Thời gian | Cột mốc nghiệm thu |
|---|---|---|
| 1. Khảo sát và xác định yêu cầu | 15/10 – 20/10 | Bản bài tập hoàn chỉnh nộp thầy: đề tài, phân tích đối thủ, yêu cầu, quy trình nghiệp vụ, kế hoạch và repo công khai |
| 2. Thiết kế giao diện | 21/10 – 08/11 | Có thiết kế giao diện, thiết kế cơ sở dữ liệu và luồng xử lý chính, được cả nhóm thống nhất |
| 3. Xây dựng các chức năng frontend | 09/11 – 29/11 | Các trang chính của khách hàng và quản trị chạy được, dùng được trên desktop và mobile |
| 4. Phát triển backend và cơ sở dữ liệu | 09/11 – 29/11 | Các nghiệp vụ chính hoạt động và kết nối được với giao diện |
| 5. Tích hợp và kiểm thử | 23/11 – 06/12 | Các luồng chính chạy từ đầu đến cuối; có kết quả kiểm thử và lỗi đã xử lý |
| 6. Triển khai và hoàn thiện | 30/11 – 10/12 | Website chạy công khai, repo gọn gàng, nội dung báo cáo hoàn thành |
| Hoàn tất báo cáo và thuyết trình | 11/12 – 15/12 | Báo cáo đã format, slide và phần tập dượt sẵn sàng |
 
Giai đoạn 3 và 4 chỉ bắt đầu sau khi thiết kế giao diện, cơ sở dữ liệu và API được chốt (T14, 08/11), rồi chạy song song. Giai đoạn 5 bắt đầu khi các chức năng chính đã tích hợp được.
 
---
 
## 2A. Kế hoạch giai đoạn backend (điều chỉnh ngày 30/11/2026)

Các bảng Giai đoạn 3 đến 6 bên dưới là kế hoạch ban đầu, giữ lại để đối chiếu. Thay đổi được ghi trong Change Log (Phụ lục 9 báo cáo).

| Thời gian | Việc | Người làm | Đầu ra |
|---|---|---|---|
| 30/11 – 01/12 | Model, CSDL, dữ liệu mẫu, bổ sung theo Quy định V2 | Ngọc Đoàn | PR `feat/nen-tang-models` |
| 01/12 – 03/12 | Thử nghiệm chống trùng lịch (giao dịch + UPDLOCK) | Đạt | Kết quả thử với hai yêu cầu đồng thời |
| 02/12 | Deploy bản đầu lên Somee | Nghi, Ngọc Đoàn | Link Somee chạy được |
| 02/12 – 06/12 | Đợt 1: F01–F15 | Theo bảng mục 1 | Mỗi chức năng một PR |
| 06/12 – 08/12 | Đợt 2: F16–F21, F23; F22 | Theo bảng mục 1 | Mỗi chức năng một PR |
| 07/12 – 09/12 | Kiểm thử tích hợp, bảo mật; sửa lỗi | Nghi (điều phối), cả nhóm | Bảng test case, danh sách lỗi đã sửa |
| 08/12 | Đóng băng mã nguồn | Cả nhóm | Chỉ sửa lỗi, không thêm chức năng |
| 10/12 | Xong nội dung báo cáo | Cả nhóm | Chương I–V, phụ lục |
| 11/12 – 13/12 | Format, kiểm tra link, nộp LMS | Ngọc Phạm (phối hợp Giao) | Báo cáo nộp LMS |
| 13/12 – 15/12 | Slide, tập dượt, chuẩn bị sửa code trực tiếp | Hà, cả nhóm | Slide, kịch bản demo |

## 3. Công việc
 
### Giai đoạn 1: Khảo sát và xác định yêu cầu
 
| Mã | Công việc | Người phụ trách | Kết quả cần đạt | Thời hạn | Trạng thái |
|---|---|---|---|---|---|
| T01 | Lựa chọn đề tài, viết README | Ngọc Đoàn | README.md | 12h 19/10 | Hoàn thành |
| T02 | Phân tích 3 website | Nghi | docs/competitor-analysis.md | 12h 19/10 | Hoàn thành |
| T03 | Dùng AI phân tích yêu cầu | Ngọc Phạm | AI_USAGE_LOG.md (Lần 1) | 12h 19/10 | Hoàn thành |
| T04 | Dùng AI phản biện | Hà | AI_USAGE_LOG.md (Lần 2) | 12h 19/10 | Hoàn thành |
| T05 | Vai trò người dùng và chức năng | Giao | REQUIREMENTS.md | 23h 19/10 | Hoàn thành |
| T06 | Quy trình nghiệp vụ | Đạt | docs/business-workflow.md | 23h 19/10 | Hoàn thành |
| T07 | Phân công vai trò và công việc | Hạnh | PROJECT_PLAN.md | 23h 19/10 | Hoàn thành |
| T08 | Repo Public và Issues | Ngọc Đoàn | AGENTS.md, danh sách Issues | 23h 19/10 | Hoàn thành |
| T09 | Review chéo tài liệu giai đoạn 1 và hoàn chỉnh bản nộp thầy | Cả nhóm (Ngọc Đoàn điều phối) | Bản bài tập hoàn chỉnh, thống nhất phạm vi bản đầu | 20/10 | Hoàn thành |
 
### Giai đoạn 2: Thiết kế giao diện
 
| Mã | Công việc | Người phụ trách | Kết quả cần đạt | Thời hạn | Trạng thái |
|---|---|---|---|---|---|
| T10 | Thiết kế giao diện khách hàng và quản trị | Hà (phối hợp Hạnh, Giao) | Bản thiết kế giao diện cho mobile và desktop | 08/11 | Hoàn thành |
| T11 | Thiết kế cơ sở dữ liệu | Ngọc Phạm | Sơ đồ ERD và mô tả dữ liệu | 08/11 | Hoàn thành |
| T12 | Đặc tả nghiệp vụ, luồng xử lý và API chính | Ngọc Đoàn | Sơ đồ luồng và tài liệu API | 08/11 | Hoàn thành |
| T13 | Chốt công nghệ và dựng môi trường chạy chung | Nghi | Mọi thành viên chạy được dự án trên máy mình, có hướng dẫn trong README | 01/11 | Hoàn thành |
| T14 | Review chéo thiết kế và chốt bản thiết kế đầu tiên | Cả nhóm | Thiết kế được thống nhất | 08/11 | Hoàn thành |
 
### Giai đoạn 3: Xây dựng các chức năng frontend
 
| Mã | Công việc | Người phụ trách | Kết quả cần đạt | Thời hạn | Trạng thái |
|---|---|---|---|---|---|
| T15 | Bố cục chung và trang chủ | Hà | Các trang chạy được, nhất quán về giao diện | 15/11 | Hoàn thành |
| T16 | Giao diện đặt lịch theo groomer và khung giờ trống | Hà | Khách hàng đặt lịch được trên giao diện | 29/11 | Hoàn thành |
| T17 | Giao diện danh mục, chi tiết sản phẩm, giỏ hàng, checkout và đơn hàng | Hạnh | Khách hàng thao tác mua hàng được trên giao diện | 29/11 | Hoàn thành |
| T18 | Giao diện quản trị và thống kê | Giao | Các màn hình quản trị chạy được | 29/11 | Hoàn thành |
| T19 | Hiệu ứng tương tác và kiểm tra responsive | Hà (phối hợp Hạnh) | Giao diện dùng được trên ít nhất 2 kích thước màn hình | 29/11 | Hoàn thành |
 
### Giai đoạn 4: Phát triển backend và cơ sở dữ liệu
 
| Mã | Công việc | Người phụ trách | Kết quả cần đạt | Thời hạn | Trạng thái |
|---|---|---|---|---|---|
| T20 | Đăng nhập, đăng ký và phân quyền | Nghi | Người dùng được phân quyền đúng | 15/11 | Hoàn thành |
| T21 | Nghiệp vụ lịch trống, kiểm tra xung đột và giữ chỗ | Ngọc Phạm | Đặt lịch hoạt động, không trùng lịch | 29/11 | Hoàn thành |
| T22 | Giỏ hàng chung, checkout, đơn hàng và thanh toán VNPay thử nghiệm | Đạt | Giỏ hàng, đơn hàng và thanh toán thử nghiệm hoạt động | 29/11 | Hoàn thành |
| T23 | Voucher và phí vận chuyển | Ngọc Đoàn | Các chức năng hoạt động và tính đúng tổng tiền | 29/11 | Hoàn thành |
| T24 | Nghiệp vụ quản trị, thống kê, phiếu kết quả và quản lý review | Giao | Quản trị viên quản lý và xem được thống kê | 29/11 | Hoàn thành |
| T25 | Tính năng sáng tạo (Innovation): Lộ trình chăm sóc | Hạnh | Tính năng chạy được với dữ liệu thật, không chỉ là mockup | 29/11 | Hoàn thành |
 
### Giai đoạn 5: Tích hợp và kiểm thử
 
| Mã | Công việc | Người phụ trách | Kết quả cần đạt | Thời hạn | Trạng thái |
|---|---|---|---|---|---|
| T26 | Tích hợp frontend và backend các luồng chính | Nghi (điều phối) | Các luồng chính chạy từ đầu đến cuối | 03/12 | Hoàn thành |
| T27 | Lập test case và kiểm thử chức năng | Nghi | Bảng test case và kết quả kiểm thử | 06/12 | Đang làm |
| T28 | Kiểm thử chéo giữa các thành viên | Cả nhóm | Lỗi được ghi lại thành Issue | 06/12 | Hoàn thành |
| T29 | Kiểm tra bảo mật cơ bản | Nghi | Danh sách rủi ro, biện pháp và minh chứng | 06/12 | Hoàn thành |
| T30 | Sửa lỗi | Từng người phụ trách phần của mình | Không còn lỗi nghiêm trọng | 06/12 | Đang làm |
 
### Giai đoạn 6: Triển khai và hoàn thiện
 
| Mã | Công việc | Người phụ trách | Kết quả cần đạt | Thời hạn | Trạng thái |
|---|---|---|---|---|---|
| T31 | Triển khai website demo | Nghi | Website truy cập được công khai | 08/12 | Hoàn thành |
| T32 | Hoàn thiện repo: README, dữ liệu demo, lịch sử commit | Ngọc Đoàn | Người ngoài chạy được theo hướng dẫn | 10/12 | Đang làm |
| T33 | Hoàn thiện nội dung báo cáo các chương | Từng người theo phần mình phụ trách | Nội dung các chương hoàn chỉnh | 10/12 | Đang làm |
| T34 | Tổng hợp nhật ký AI và bảng đánh giá mức độ tham gia | Ngọc Đoàn | Bảng đóng góp chi tiết, đối chiếu với lịch sử commit và Issue | 10/12 | Đang làm |
 
### Hoàn tất báo cáo và thuyết trình (11/12 – 15/12)
 
| Mã | Công việc | Người phụ trách | Kết quả cần đạt | Thời hạn | Trạng thái |
|---|---|---|---|---|---|
| T35 | Format và finalize báo cáo | Ngọc Phạm (phối hợp Giao) | Báo cáo hoàn chỉnh theo chuẩn môn học | 13/12 | Đang làm |
| T36 | Chuẩn bị slide thuyết trình | Hà (phối hợp cả nhóm) | Bộ slide hoàn chỉnh | 14/12 | Đang làm |
| T37 | Tập dượt bảo vệ | Cả nhóm | Mỗi thành viên giải thích được phần mình phụ trách | 15/12 | Chưa bắt đầu |
| T38 | Triển khai bản cập nhật 14/12 lên Somee, kiểm thử trên điện thoại | Hà | Bản mới chạy trên Somee, đã thử trên điện thoại | 14/12 | Đang làm |
 
---
 
## 4. Rủi ro
 
| Rủi ro | Phương án xử lý |
|---|---|
| Đặt lịch bị trùng khi nhiều người đặt cùng lúc | Thiết kế cơ chế giữ chỗ ngay từ giai đoạn thiết kế, kiểm thử với hai phiên đặt cùng giờ |
| Tích hợp thanh toán thử nghiệm gặp lỗi hoặc cần địa chỉ công khai để nhận kết quả | Triển khai bản thử nghiệm công khai sớm, ghi log và kiểm tra kết quả thanh toán |
| Công việc dồn vào một vài thành viên | Mỗi phần có người review, thành viên khác hỗ trợ khi tích hợp và kiểm thử |
| Khối lượng QA, bảo mật và triển khai dồn vào cuối kỳ | Kiểm thử chéo giữa các thành viên, mỗi người tự kiểm thử phần mình trước khi tích hợp |
| Frontend và backend lệch nhau, xung đột khi gộp code | Thống nhất tài liệu API trước, Pull Request nhỏ, review bắt buộc |
| Mở rộng phạm vi quá sức | Làm chức năng cốt lõi trước, bổ sung chỉ khi đã chạy ổn; ghi nhận mọi thay đổi phạm vi |
| Lộ khóa bí mật hoặc mật khẩu lên GitHub | Dùng file cấu hình riêng không đưa lên repo, kiểm tra repo trước khi nộp |
| Dùng AI nhưng không hiểu code | Ghi nhật ký AI, review chéo, tập dượt giải thích phần mình phụ trách |
| Đóng góp không đều hoặc khó chứng minh | Mỗi việc là một Issue có tên người phụ trách, cập nhật trạng thái hằng tuần |
| Trễ tiến độ do trùng lịch các môn khác | Hoàn thành sản phẩm trước 10/12 để còn thời gian hoàn thiện; họp tuần để phát hiện trễ sớm |
| Báo cáo dồn vào cuối kỳ, thiếu hình ảnh trước/sau | Mỗi người ghi chú và chụp ảnh ngay khi hoàn thành phần việc |

---

## 5. Tiến độ thực tế (30/11 – 15/12)

Ngày là ngày PR được gộp vào `main` theo lịch sử Git. Người thực hiện thực tế của từng PR xem trong lịch sử Git; một số chức năng đã đổi người so với bảng ở mục 1.

| Ngày | Việc | PR | Trạng thái |
|---|---|---|---|
| 30/11 | Model, CSDL và dữ liệu mẫu | #85 | Hoàn thành |
| 06/12 | Thêm SQL Server cho Codespaces; ghi yêu cầu giao việc F01–F23 | #122, #123 | Hoàn thành |
| 07/12 | F11 thanh toán VNPay | #124 | Hoàn thành |
| 08/12 | Chuyển giao diện sang MVC; F01, F02, F03, F08, F21 | #114, #116–#119, #121, #137, #138 | Hoàn thành |
| 09/12 | F04–F07, F12–F16, F18–F20, F22; sửa giao diện chung và giới hạn cân nặng | #115, #131, #132, #140–#148 | Hoàn thành |
| 12/12 | Hiệu ứng, responsive, F23; video giới thiệu, giao diện quản trị; tính giá theo phụ thu; đặt lịch nhiều bé | #134, #139, #153–#162 | Hoàn thành |
| 13/12 | Cọc và lỡ hẹn, OTP email, mua hàng, trang nội dung, Trợ lý PawCare, trang chủ mới | #163–#169 | Hoàn thành |
| 13/12 | Gợi ý mã giảm giá, triển khai Somee, tối ưu tải trang | #170–#173 | Hoàn thành |
| 14/12 – 15/12 | Tài liệu repo, báo cáo, slide và tập dượt | | Đang làm |
