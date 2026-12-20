# Requirements
## 1. Mục tiêu dự án
### Mục tiêu kinh doanh
- Số hóa quy trình vận hành dịch vụ spa/grooming và bán lẻ phụ kiện thú cưng của tiệm tại TP.HCM.
- Giải quyết vấn đề đặt lịch trùng giờ, quản lý tải phục vụ của Groomer theo từng khung giờ thực tế.
- Tăng giá trị đơn hàng thông qua cửa hàng trực tuyến đi kèm dịch vụ: gợi ý sản phẩm bổ sung trong giỏ hàng, sản phẩm mua cùng, khuyến mãi và voucher.
### Giá trị mang lại cho khách hàng
- Báo giá dịch vụ tự động dựa trên đặc điểm thể trạng của thú cưng (loài, cân nặng, độ dài lông), giúp giảm nỗi lo phát sinh phụ phí tại quầy.
- Đặt một lần hẹn cho nhiều bé, xem giờ trống của từng groomer; cơ chế giữ chỗ 10 phút giúp đảm bảo lịch hẹn.
- Cung cấp lộ trình chăm sóc định kỳ cá nhân hóa theo từng hồ sơ thú cưng, giúp người nuôi dự trù chi phí và thời gian làm đẹp cho bé.
## 2. Phạm vi dự án
### Trong phạm vi
- Xây dựng ứng dụng web thương mại điện tử theo kiến trúc ASP.NET Core MVC.
- Quản lý thông tin và hồ sơ sức khỏe cơ bản của thú cưng (Pet Profile).
- Đặt lịch dịch vụ theo giờ trống của Groomer cho 1–3 bé trong một lần hẹn, kèm cơ chế giữ chỗ tạm thời 10 phút.
- Công cụ tính toán báo giá tự động theo thông số thú cưng.
- Giỏ hàng chứa sản phẩm; lịch hẹn đi theo luồng đặt lịch riêng. Cả hai dùng chung quy trình đặt hàng, thanh toán và theo dõi đơn.
- Tích hợp cổng thanh toán trực tuyến giả lập (VNPay Sandbox) và phương thức COD / thanh toán tại quầy.
- Quản trị dành cho Admin: quản lý dịch vụ, sản phẩm, groomer và ca làm việc, đơn và lịch hẹn, voucher, Dashboard thống kê.
- Chính sách lỡ hẹn, đặt cọc và hoàn cọc; danh sách chờ tại quầy.
- Mua hàng giao tận nơi hoặc lấy tại tiệm.
- Trang nội dung: câu hỏi thường gặp, chính sách.
- Trợ lý PawCare trả lời theo kịch bản dựng sẵn (không dùng AI).
- Điểm sáng tạo: Lộ trình chăm sóc cá nhân hóa (F22).
### Ngoài phạm vi
- Ứng dụng di động (Mobile App Android/iOS) – chỉ triển khai Web Responsive.
- Tự động hoàn tiền qua cổng VNPay API (Refund API) khi hủy đơn – Việc hoàn tiền (nếu có) được xử lý thủ công bởi Admin.
- Tích hợp trực tiếp API của các đơn vị vận chuyển bên thứ 3 (GHTK, GHN, AhaMove) – Phí giao hàng được tính theo bảng phí định sẵn của cửa hàng.
- Các dịch vụ khám chữa bệnh thú y chuyên sâu, tiêm phòng hoặc lưu trú dài ngày.
- Hỗ trợ đa ngôn ngữ (chỉ phát triển giao diện Tiếng Việt).
- Xác nhận lịch hẹn qua email.
- Trợ lý trò chuyện dùng trí tuệ nhân tạo.
## 3. Người dùng
| Vai trò | Nhiệm vụ chính | Quyền hạn dự kiến |
| :--- | :--- | :--- |
| Khách chưa đăng nhập | Xem thông tin dịch vụ/sản phẩm, tìm kiếm, lọc, dùng thử tính năng Báo giá tự động, đọc câu hỏi thường gặp và chính sách. | Truy cập các trang công khai; Đăng ký tài khoản mới và Đăng nhập. |
| Chủ nuôi | Đặt lịch spa, mua sản phẩm, quản lý hồ sơ thú cưng, chọn groomer/giờ trống, thanh toán và đánh giá. | CRUD Hồ sơ bé, Giữ chỗ 10p, Tạo/Hủy đơn hàng & lịch hẹn, Đánh giá, Yêu thích, Xem Lộ trình chăm sóc. |
| Admin| Quản lý danh mục, thiết lập lịch Groomer, xử lý đơn hàng/lịch hẹn, lập phiếu kết quả và theo dõi doanh thu. | CRUD Sản phẩm/Dịch vụ/Groomer/Voucher/Banner, Cập nhật trạng thái đơn và lịch hẹn, Lập phiếu kết quả, Xem Dashboard. |

## 4. Yêu cầu chức năng
### Đợt 1 – Nền tảng đặt lịch và mua hàng

| Mã YC | Tên chức năng | Mô tả chức năng | Người sử dụng | Ưu tiên | Tiêu chí nghiệm thu |
| :---: | :--- | :--- | :---: | :---: | :--- |
| F01 | Đăng ký tài khoản | Khách hàng tạo tài khoản mới bằng Email, Mật khẩu và Họ tên, Số điện thoại. Tài khoản phải xác thực email bằng mã OTP trước khi đăng nhập. | Khách chưa đăng nhập| Cao | - Kiểm tra định dạng Email hợp lệ; số di động nhận dạng 0…, +84… hoặc 84…, lưu dạng 0….<br>- Mật khẩu từ 8 ký tự, có chữ cái và chữ số; được băm trước khi lưu.<br>- Không tiết lộ email đã tồn tại: đăng ký bằng email trùng vẫn chuyển sang trang xác thực với thông báo chung; chỉ gửi mã nếu tài khoản đó chưa xác thực.<br>- Xác thực email: mã 6 số gửi qua email, hết hạn sau 10 phút, nhập sai tối đa 5 lần, gửi lại cách nhau 60 giây và tối đa 5 lần/giờ mỗi tài khoản, mã mới làm mã cũ mất hiệu lực.<br>- Đăng nhập bằng tài khoản chưa xác thực (đúng mật khẩu) thì chuyển sang trang xác thực và gửi mã mới. Tài khoản có trước khi bật tính năng được coi là đã xác thực. |
| F02 | Đăng nhập & Đăng xuất | Cho phép người dùng đăng nhập vào hệ thống và đăng xuất an toàn. | Khách chưa đăng nhập, Chủ nuôi, Admin | Cao | - Xác thực đúng tài khoản/mật khẩu qua ASP.NET Core Identity.<br>- Điều hướng Admin về trang Quản trị, Khách về trang chủ.<br>- Xóa session/cookie khi chọn Đăng xuất.<br>- Đăng nhập sai 5 lần liên tiếp thì tạm khóa tài khoản 15 phút, kể cả khi sau đó nhập đúng mật khẩu. |
| F03 | Quản lý hồ sơ bé | Thêm, sửa, xóa, xem danh sách thú cưng của khách hàng (Tên, Loài, Giống, Cân nặng, Độ dài lông, Tuổi). Trang đặt lịch có Thêm nhanh bé (Tên, Loài, Cân nặng, Độ dài lông). | Chủ nuôi | Cao | - Cho phép tạo nhiều hồ sơ thú cưng cho 1 tài khoản.<br>- Cập nhật được các chỉ số cân nặng, lông để phục vụ tính giá tự động.<br>- Cân nặng trong khoảng 1–70 kg.<br>- Bé thêm nhanh được lưu vào hồ sơ và được chọn ngay. |
| F04 | Xem danh sách dịch vụ & sản phẩm | Hiển thị danh sách các dịch vụ grooming/spa và danh mục sản phẩm (thức ăn, phụ kiện...). | Khách chưa đăng nhập, Chủ nuôi | Cao | - Phân loại rõ ràng giữa Dịch vụ và Sản phẩm.<br>- Hiển thị hình ảnh, tên, giá niêm yết/khoảng giá và lượt đánh giá.<br>- Có khuyến mãi thì hiển thị giá giảm, giá gạch ngang và % giảm.<br>- Thẻ sản phẩm luôn có nút "Thêm vào giỏ".<br>- Tồn kho chạm ngưỡng cảnh báo của từng sản phẩm thì hiển thị "Sắp hết · còn X". |
| F05 | Xem chi tiết dịch vụ & sản phẩm | Hiển thị thông tin chi tiết: mô tả, quy trình spa, thành phần sản phẩm, bảng giá tham chiếu. | Khách chưa đăng nhập, Chủ nuôi | Cao | - Hiển thị chi tiết mô tả, hình ảnh chất lượng cao.<br>- Đối với sản phẩm: chọn số lượng. Đối với dịch vụ: có nút "Đặt lịch ngay".<br>- Sản phẩm hiển thị thanh tồn kho, báo "Sắp hết · còn X" khi tồn kho chạm ngưỡng cảnh báo của sản phẩm; có khối sản phẩm liên quan/mua cùng. |
| F06 | Tìm kiếm & Lọc | Tìm kiếm theo từ khóa tên dịch vụ/sản phẩm; Lọc theo loại (dịch vụ/sản phẩm), danh mục, khoảng giá, loài thú cưng (Chó/Mèo), điểm đánh giá. | Khách chưa đăng nhập, Chủ nuôi | Cao | - Trả về kết quả chính xác theo từ khóa.<br>- Lọc tự động ngay khi đổi bộ lọc, không lỗi trang.<br>- Có ít nhất 5 bộ lọc và kết hợp được nhiều bộ lọc cùng lúc.<br>- Ô tìm kiếm ở đầu trang gợi ý khi gõ từ 2 ký tự, tối đa 6 mục, tìm được khi không dấu. |
| F07 | Xem báo giá tự động | Hệ thống tự tính giá dịch vụ dựa trên Loài, Cân nặng và Độ dài lông từ hồ sơ bé hoặc do khách nhập. | Khách chưa đăng nhập, Chủ nuôi | Cao | - Giá = giá gốc + phụ thu cân nặng/lông × hệ số dịch vụ (dịch vụ đang được Admin đặt khuyến mãi thì giá gốc là giá khuyến mãi); mèo cộng thêm 50.000 đ cho mỗi dịch vụ có hệ số lớn hơn 0.<br>- Báo giá thay đổi tương ứng theo công thức khi đổi chỉ số cân nặng/lông.<br>- Hiển thị minh bạch các khoản chi tiết cấu thành giá.<br>- Chuyển từ Báo giá sang Đặt lịch giữ nguyên dịch vụ và thông tin bé, không phải nhập lại. |
| F08 | Đặt lịch: chọn giờ trống & Giữ chỗ | Một lần hẹn gồm 1–3 bé, mỗi bé 1–4 dịch vụ. Khách chọn bé từ hồ sơ, chọn dịch vụ, cách xếp (Cùng lúc hoặc Nối tiếp), Groomer (cụ thể hoặc "Bất kỳ"), ngày và giờ còn trống; hệ thống giữ chỗ 10 phút. | Chủ nuôi | Cao | - Bắt buộc chọn bé từ hồ sơ.<br>- Trong một bé không được chọn trùng thành phần dịch vụ (Tắm, Cắt tỉa, Tai, Móng); combo gồm nhiều thành phần.<br>- Cùng lúc: mỗi bé một groomer, bắt đầu cùng giờ. Nối tiếp: một groomer làm lần lượt, không đệm giữa các bé.<br>- Đệm 5 phút giữa các đơn khác nhau; giờ bắt đầu cách nhau 15 phút; đặt trước ít nhất 60 phút, xa nhất 30 ngày.<br>- Giờ nhận lịch 8:00–19:00, giao với ca làm của groomer.<br>- Mỗi bé chỉ một lịch mỗi ngày.<br>- Giờ đang giữ không hiển thị là trống với khách khác; hai khách cùng giữ một giờ thì chỉ một người giữ được, người kia được gợi ý 3 giờ trống kế tiếp sau giờ đã chọn; quá 10 phút chưa xác nhận thì khung giờ tự động mở lại. |
| F09 | Quản lý giỏ hàng | Giỏ hàng lưu trên máy chủ theo tài khoản, chứa sản phẩm vật lý. Lịch hẹn dịch vụ đi theo luồng đặt lịch riêng (F08 → F10). | Chủ nuôi | Cao | - Thêm vào giỏ không tải lại trang.<br>- Cho phép xem, chỉnh sửa số lượng (1–99), xóa sản phẩm khỏi giỏ.<br>- Hiển thị giá đang áp dụng (giá khuyến mãi nếu có) và tổng tiền tạm tính do máy chủ tính.<br>- Gợi ý sản phẩm bổ sung (cùng loài, chưa có trong giỏ). |
| F10 | Đặt hàng (Checkout) | Đơn sản phẩm: thanh toán trên một trang, chọn giao tận nơi hoặc lấy tại tiệm, chọn phương thức thanh toán. Lịch hẹn: xem lại lịch đang giữ chỗ, tick đồng ý chính sách lịch hẹn, chọn cách thanh toán và xác nhận. | Chủ nuôi | Cao | - Khách chưa đăng nhập được đăng nhập bằng hộp nổi ngay trên trang thanh toán.<br>- Tạo thành công Đơn hàng lưu vào DB với mã đơn duy nhất.<br>- Giờ đã bị người khác đặt hoặc hàng không đủ thì không tạo đơn và báo khách.<br>- Lấy tại tiệm: miễn phí giao, tiệm giữ hàng 3 ngày; trả khi lấy hàng hoặc qua VNPay.<br>- Chọn VNPay: đơn "Chờ thanh toán"; chọn trả tại tiệm (lịch hẹn, đơn lấy tại tiệm) hoặc COD: đơn "Đã xác nhận" ngay.<br>- Lịch hẹn phải cọc: bắt buộc trả cọc qua VNPay, phần còn lại trả tại tiệm; cọc xong đơn mới "Đã xác nhận". |
| F11 | Thanh toán trực tuyến | Tích hợp Cổng thanh toán VNPay (môi trường Sandbox), bên cạnh thanh toán COD và Trả tại tiệm. COD chỉ áp dụng cho đơn giao tận nơi. Tiền cọc lịch hẹn trả qua VNPay. | Chủ nuôi | Cao | - Điều hướng sang cổng VNPay đúng số tiền cần trả (toàn bộ đơn hoặc tiền cọc).<br>- Nhận kết quả IPN/ReturnURL: thanh toán thành công thì đơn "Đã xác nhận"; thất bại thì báo, đơn vẫn "Chờ thanh toán" và khách được chọn lại cách thanh toán cho đến hết 10 phút giữ chỗ, sau đó "Đã hủy".<br>- Chữ ký HMAC SHA512 và số tiền phải khớp; mỗi giao dịch chỉ cập nhật đơn một lần.<br>- Tiền về muộn khi đơn đã hủy được ghi nhận "Chờ hoàn". |
| F12 | Theo dõi & Hủy đơn | Khách xem lịch sử đơn hàng, trạng thái xử lý (Chờ thanh toán, Đã xác nhận, Đã check-in, Đang thực hiện, Sẵn sàng đón, Hoàn tất, Đã hủy, Không đến) và hủy lịch. | Chủ nuôi | Cao | - Hủy lịch hẹn từ 24 giờ trước giờ hẹn: hoàn 100% số đã trả (cọc hoặc toàn bộ); từ 2 đến dưới 24 giờ: hoàn 50%; dưới 2 giờ: không hoàn và tính 1 lần không đến.<br>- Tiệm hủy: hoàn 100%.<br>- Tiền hoàn do Admin chuyển thủ công.<br>- Đơn sản phẩm chỉ hủy được khi chưa giao; hủy thì trả hàng về kho.<br>- Cập nhật trạng thái và giải phóng khung giờ làm việc của Groomer. |
| F13 | Quản lý dịch vụ & sản phẩm | Màn hình Admin thực hiện thêm, sửa, xóa (CRUD), ẩn/hiện dịch vụ và sản phẩm. | Admin | Cao | - Cho phép tải ảnh đại diện sản phẩm/dịch vụ.<br>- Đặt quy tắc tính giá cơ bản cho từng loại dịch vụ. |
| F14 | Quản lý groomer & Lịch làm việc | Admin thêm thông tin Groomer, phân ca làm việc, thiết lập ngày nghỉ và khung giờ phục vụ. | Admin | Cao | - Tránh xếp trùng ca cho 1 Groomer.<br>- Lịch làm việc của Groomer làm dữ liệu đầu vào cho F08. |
| F15 | Quản lý đơn & Lịch hẹn | Admin xem danh sách tất cả lịch hẹn/đơn hàng, lọc theo trạng thái, ngày đặt, cập nhật trạng thái đơn, check-in và điều chỉnh giá nếu tình trạng thực tế của bé khác khai báo, tạo lịch nhanh tại quầy, đổi lịch bằng kéo thả, quản lý danh sách chờ tại quầy (khách đến tiệm, kể cả đến muộn, khi chưa có giờ trống). | Admin | Cao | - Giao diện trực quan xem lịch hẹn theo ngày/tuần; kéo thả để đổi giờ hoặc groomer, không tạo trùng lịch.<br>- Cập nhật trạng thái đúng trình tự: Đã xác nhận → Đã check-in → Đang thực hiện → Sẵn sàng đón → Hoàn tất (hoặc Không đến/Đã hủy).<br>- Quá giờ hẹn 15 phút chưa check-in thì hệ thống tự nhả chỗ, tính 1 lần không đến và không hoàn tiền đã trả (như hủy dưới 2 giờ); Admin hoàn tác được trong 24 giờ.<br>- Đơn lấy tại tiệm: chuyển trạng thái Chờ lấy → Đã lấy. Quá 3 ngày chưa lấy thì hiện nhãn "Quá hạn lấy"; Admin được hủy và trả hàng về kho, đơn đã trả VNPay thì ghi "Chờ hoàn" và hoàn thủ công.<br>- Điều chỉnh giá phải được khách xác nhận trước khi thực hiện; lịch tạo tại quầy không trùng lịch khác. |

---

### Đợt 2 – Hoàn thiện

| Mã YC | Tên chức năng | Mô tả chức năng | Người sử dụng | Ưu tiên | Tiêu chí nghiệm thu |
| :---: | :--- | :--- | :---: | :---: | :--- |
| F16 | Quản lý & Áp dụng Voucher | Admin tạo mã giảm giá (theo %, theo số tiền cố định, đơn tối thiểu, số lượt mỗi khách, đối tượng: tất cả hoặc khách mới); Khách áp mã tại giỏ hàng/checkout. | Admin, Chủ nuôi | Cao | - Kiểm tra điều kiện hiệu lực mã (mã tồn tại, còn hiệu lực, số lượt dùng, giá trị đơn tối thiểu, mức giảm).<br>- Tự động trừ tiền chính xác vào tổng đơn hàng.<br>- Nút "Chọn mã" liệt kê mã dùng được và mã chưa đủ điều kiện kèm lý do.<br>- Đơn hủy hoặc hết hạn giữ chỗ được trả lại lượt dùng mã. |
| F17 | Phí giao hàng & Nhận hàng | Khách chọn giao tận nơi hoặc lấy tại tiệm. Phí giao tận nơi tính tự động theo bảng phí cố định 2 khu vực (nội thành, ngoại thành TP.HCM); theo dõi trạng thái giao (Chờ lấy hàng, Đang giao, Đã giao, Giao thất bại) hoặc trạng thái lấy tại tiệm (Chờ lấy, Đã lấy). | Chủ nuôi | Cao | - Hiển thị phí ship rõ ràng trước khi thanh toán.<br>- Đơn lấy tại tiệm và đơn chỉ có Dịch vụ (đến tiệm) thì phí ship = 0 VNĐ. |
| F18 | Đánh giá dịch vụ & sản phẩm | Khách hàng đã hoàn thành đơn có thể gửi chấm điểm sao (1-5★) và để lại bình luận. | Chủ nuôi | Trung bình | - Chỉ tài khoản đã mua/sử dụng dịch vụ thành công mới được đánh giá.<br>- Tính điểm trung bình hiển thị trên trang chi tiết. |
| F19 | Trang chủ | Hiển thị giao diện trang chủ sinh động: slider banner do Admin quản lý (tự ẩn khi hết hạn), flash sale có đồng hồ đếm ngược, Dịch vụ hot, Sản phẩm bán chạy, Báo giá nhanh, Feedback. | Khách chưa đăng nhập, Chủ nuôi | Cao | - Giao diện bắt mắt, thời gian tải trang nhanh (< 2s).<br>- Điều hướng nhanh đến các trang đặt lịch và cửa hàng. |
| F20 | Xem Dashboard | Admin xem doanh thu, số đơn hàng, sản phẩm bán chạy, đơn chờ giao, số khách hàng; kèm biểu đồ doanh thu theo thời gian và các việc cần xử lý. | Admin | Cao | - Hiển thị biểu đồ trực quan sử dụng Chart.js.<br>- Lọc dữ liệu thống kê theo Ngày / Tuần / Tháng. |
| F21 | Lập phiếu kết quả grooming | Sau khi làm xong dịch vụ, Admin lập phiếu ghi nhận tình trạng của bé (da, lông, tai, móng, răng, ghi chú cho chủ). | Admin, Chủ nuôi | Trung bình | - Lưu phiếu kết quả gắn liền với mã lịch hẹn.<br>- Khách hàng xem được phiếu trong lịch sử làm đẹp của bé. |
| F23 | Yêu thích và đã xem gần đây | Khách đăng nhập lưu sản phẩm, dịch vụ vào danh sách yêu thích và xem lại các mặt hàng đã xem gần đây (Quy định V2, mục 7: sản phẩm đã xem, wishlist). | Chủ nuôi | Trung bình | - Bấm biểu tượng trái tim để thêm hoặc bỏ yêu thích, trạng thái đổi ngay.<br>- Mỗi khách chỉ thấy danh sách của mình.<br>- Khối "Đã xem gần đây" hiển thị tối đa 8 mặt hàng mới xem nhất. |

---

### Đợt 3 – Điểm sáng tạo

| Mã YC | Tên chức năng | Mô tả chức năng | Người sử dụng | Ưu tiên | Tiêu chí nghiệm thu |
| :---: | :--- | :--- | :---: | :---: | :--- |
| F22 | Xem lộ trình chăm sóc cá nhân hóa | Tự động phân tích hồ sơ bé (loài, giống, chu kỳ cắt lông/tắm) để đề xuất Lộ trình chăm sóc định kỳ và chi phí dự tính. | Khách chưa đăng nhập, Chủ nuôi | Thấp / Sáng tạo | - Gợi ý chu kỳ grooming phù hợp theo loài/giống, mang tính tham khảo (VD: Poodle cần cắt tỉa mỗi 3-4 tuần).<br>- Hiển thị mốc làm đẹp tiếp theo, lộ trình 90 ngày và chi phí dự kiến theo tháng.<br>- Giá dự kiến lấy cùng cách tính với trang Báo giá. |

### Đợt 4 – Vận hành và hỗ trợ khách

| Mã YC | Tên chức năng | Mô tả chức năng | Người sử dụng | Ưu tiên | Tiêu chí nghiệm thu |
| :---: | :--- | :--- | :---: | :---: | :--- |
| F24 | Lỡ hẹn, đặt cọc và hoàn cọc | Giới hạn số lần hẹn chưa diễn ra và yêu cầu đặt cọc theo số lần không đến của tài khoản. | Chủ nuôi, Admin | Cao | - 0 lần không đến: tối đa 2 lần hẹn, không cọc.<br>- 1 lần: tối đa 2 lần hẹn, phải cọc.<br>- 2 lần: tối đa 1 lần hẹn, phải cọc.<br>- Từ 3 lần: chỉ đặt tại quầy.<br>- Cọc 20% giá trước voucher (tổng giá dịch vụ PricingService trả về, đã gồm khuyến mãi dịch vụ nếu có), không làm tròn.<br>- Phải cọc thì bắt buộc trả cọc qua VNPay; phần còn lại trả tại tiệm.<br>- Số lần không đến tính cộng dồn, không tự đặt lại; chỉ giảm khi Admin hoàn tác. |
| F25 | Trang nội dung | Trang câu hỏi thường gặp; 7 trang chính sách (Đặt lịch, hủy và cọc · Đổi trả · Vận chuyển và lấy tại tiệm · Thanh toán · Bảo mật thông tin · Điều khoản sử dụng · Quy định tiếp nhận thú cưng); phần groomer trên trang Giới thiệu; chân trang 4 cột. | Khách chưa đăng nhập, Chủ nuôi | Trung bình | - Mở được các trang mà không cần đăng nhập.<br>- Chân trang dẫn tới các trang chính sách và câu hỏi thường gặp. |
| F26 | Trợ lý PawCare | Hộp trò chuyện trả lời theo kịch bản dựng sẵn (không dùng AI): báo giá, giờ trống, câu hỏi thường gặp và chính sách, đơn của tôi. | Khách chưa đăng nhập, Chủ nuôi | Trung bình | - Giá và giờ trống lấy từ cùng cách tính của máy chủ với trang Báo giá và Đặt lịch.<br>- Chỉ trả lời về đơn của chính tài khoản đang đăng nhập.<br>- Mỗi phiên tối đa 30 yêu cầu mỗi phút. |

### Bổ sung ngoài F01–F26 (12/2026)

Các mục dưới đây được nhóm thống nhất sau ngày nộp báo cáo (15/12/2026) và không đánh mã F27. Bảng F01–F26 ở trên giữ nguyên như bản đã nộp.

| Bổ sung | Mô tả | Người sử dụng | Tiêu chí nghiệm thu |
| :--- | :--- | :---: | :--- |
| Thành viên thân thiết | Ba hạng Thành viên, Bạc, Vàng tính theo chi tiêu 12 tháng gần nhất (từ 5.000.000 ₫ lên Bạc, từ 10.000.000 ₫ lên Vàng). Mỗi 1.000 ₫ tiền tính điểm của đơn hoàn tất được 1 điểm, nhân hệ số hạng (×1,0, ×1,2, ×1,5); điểm chờ 7 ngày, hết hạn sau 12 tháng. Hạng Bạc trở lên miễn phí giao tận nơi; hạng Vàng có mã quà 10% mỗi năm hạng. Khách đổi điểm lấy voucher (tối thiểu 100 điểm, bội số của 100; 1 điểm = 100 ₫; voucher hiệu lực 30 ngày; tối đa 3 mã chưa dùng). | Chủ nuôi | Số điểm, hạng, voucher do máy chủ tính; đơn bị hoàn tiền thì điểm bị thu hồi; voucher hết hạn không được hoàn điểm |
| Quản lý điểm thành viên | Admin tìm khách, xem sổ điểm, điều chỉnh có lý do (từ 10 ký tự, tối đa ±5.000 điểm mỗi lần, không tự chỉnh cho chính mình) và thu hồi điểm khi ghi nhận trả hàng hoặc hoàn tiền. | Admin | Mọi biến động điểm đều ghi vào sổ và truy vết được người làm |
| Tuổi của bé | Hồ sơ bé nhập tuổi theo số năm và số tháng hoặc chọn chưa rõ tuổi, thay cho ngày sinh; tuổi hiển thị tự tăng theo thời gian. Mỗi tài khoản tối đa 10 bé và tối đa 5 bé tạo trong 1 phút. | Chủ nuôi | Vượt giới hạn thì báo lỗi rõ ràng |
| Lộ trình nối sang Đặt lịch | Lộ trình bắt buộc chọn giống (hoặc "Giống khác / giống lai" kèm nhóm lông), tính chu kỳ theo nhóm lông, có mục "Nguồn tham khảo". Nút "Đặt lịch ngày này" và "Đặt lịch cho bé …" mở Đặt lịch với bé, dịch vụ và ngày chọn sẵn. Mở rộng F22, không đổi tiêu chí của F22. | Chủ nuôi | Giá ở bước Đặt lịch khớp với mốc trên Lộ trình |

Chức năng ghi "ngoài phạm vi" ở mục 2 vẫn không làm.

## 5. Yêu cầu phi chức năng
- *Giao diện đáp ứng:* Hiển thị tốt và tự động tương thích trên các thiết bị (Desktop, Tablet, Mobile) bằng Bootstrap 5.
- *Kiểm tra dữ liệu:* Dữ liệu đầu vào (biểu mẫu đăng ký, thông tin thú cưng, đặt lịch) được kiểm tra tính hợp lệ trước khi xử lý.
- *Bảo mật & Phân quyền:* Phân quyền chặt chẽ giữa Khách hàng và Admin bằng ASP.NET Core Identity; mật khẩu người dùng được mã hóa an toàn.
- *Hiệu năng & Xử lý lịch:* Thời gian phản hồi trang dưới 2 giây; đảm bảo cơ chế giữ chỗ 10 phút, đệm 5 phút giữa các đơn và chống trùng lịch hẹn của Groomer.
- *Quản lý mã nguồn:* Tổ chức mã nguồn ASP.NET Core MVC rõ ràng, đúng chuẩn, dễ bảo trì và quản lý tiến độ qua GitHub.
- *Bảo mật và kiểm thử:* kiểm tra chống XSS, SQL Injection, CSRF và truy cập dữ liệu của người khác (IDOR); có test case cho các chức năng chính, dữ liệu biên và trường hợp lỗi.

## 6. Giới hạn và giả định
### Giới hạn thời gian: 
- Toàn bộ dự án được phân tích, thiết kế, lập trình và kiểm thử trong khuôn khổ thời lượng môn học (từ 15/10 đến 15/12/2026, sản phẩm hoàn thành trước 10/12).
### Giới hạn công nghệ & Tài nguyên:
- Sử dụng *SQL Server*: LocalDB trên máy mỗi thành viên khi phát triển, SQL Server trên Somee khi triển khai (theo tài liệu hướng dẫn của học phần). Thành viên không cài được .NET 10 làm việc qua GitHub Codespaces (cấu hình trong `.devcontainer/`).
- Tích hợp thanh toán trực tuyến sử dụng thẻ thử nghiệm trên môi trường *VNPay Sandbox*.
### Giả định kinh doanh:
- Giả định hệ thống vận hành cho 01 cửa hàng duy nhất tại khu vực TP.HCM; cước phí giao hàng cố định theo 2 phân vùng nội thành và ngoại thành TP.HCM.
- Tiền hoàn cọc do Admin chuyển thủ công.
- Khách hàng có trách nhiệm đưa thú cưng đến tiệm đúng giờ đã hẹn; quá giờ hẹn 15 phút mà chưa check-in thì hệ thống tự nhả chỗ để phục vụ khách hàng tiếp theo, tính 1 lần không đến và không hoàn tiền đã trả.
