---
name: lam-web-thuong-mai-dien-tu
description: Hướng dẫn xây dựng website thương mại điện tử vừa đặt lịch dịch vụ vừa bán hàng bằng ASP.NET Core MVC và SQL Server, theo lộ trình đồ án PawCare (UEH). Dùng khi cần lập kế hoạch, thiết kế, lập trình, kiểm thử, viết tài liệu hoặc triển khai một website tương tự (giữ giờ chống trùng, giỏ hàng, thanh toán VNPay, mã OTP qua email, điểm thành viên), hoặc rà soát một website như vậy về nghiệp vụ và bảo mật.
---

# Làm website thương mại điện tử có đặt lịch và bán hàng

Tài liệu này đúc kết cách nhóm PawCare (UEH, học phần Phát triển ứng dụng thương mại điện tử) đi từ ý tưởng đến website chạy thật: ASP.NET Core MVC (.NET 10), Entity Framework Core, SQL Server, triển khai trên Somee. Số liệu và quy tắc dưới đây lấy từ báo cáo và mã nguồn của nhóm. Khi áp dụng cho đề tài khác, hãy đối chiếu với `docs/business-workflow.md`, `docs/architecture.md`, `docs/database-design.md` trong repo rồi tự quyết định con số cho đề tài của mình.

## Khi nào dùng

- Bạn làm một website cho một cửa hàng hoặc tiệm dịch vụ có đủ hai nghiệp vụ: khách đặt giờ cho một nguồn lực có hạn (nhân viên, phòng, bàn) và khách mua hàng có tồn kho.
- Bạn cần một lộ trình làm đồ án có đầu ra và cách kiểm tra cho từng bước.
- Bạn muốn rà soát một website thương mại điện tử đang có về lỗ hổng nghiệp vụ, bảo mật và tài liệu.

Không dùng cho website chỉ trình bày nội dung (không có giao dịch), hoặc khi công nghệ bắt buộc khác với ASP.NET Core và SQL Server. Phần nguyên tắc và danh sách kiểm tra vẫn áp dụng được cho công nghệ khác.

## Sáu nguyên tắc nền

1. **Chốt quy tắc nghiệp vụ bằng con số trước khi viết mã**, rồi gom vào một chỗ duy nhất trong mã. Nhờ vậy mọi trang tính ra cùng một kết quả và khi đổi chỉ sửa một nơi.
2. **Máy chủ là chốt chặn duy nhất.** Giá, tồn kho, giờ trống, quyền sở hữu dữ liệu, mã giảm giá đều tính và kiểm tra ở máy chủ. Không tin giá trị gửi từ trình duyệt, kể cả trường ẩn và tham số trên địa chỉ.
3. **Mọi thứ hai người cùng tranh phải nằm trong một giao dịch** có khóa dòng: giờ của nhân viên, món hàng cuối cùng, lượt dùng của mã giảm giá.
4. **Dữ liệu tham khảo phải có nguồn và nói đúng mức chắc chắn.** Con số nào chỉ là gợi ý thì ghi rõ "tham khảo" và dẫn nguồn đã mở đọc, không trình bày như tiêu chuẩn.
5. **Bí mật không bao giờ vào repo.** Khóa thanh toán, mật khẩu email và chuỗi kết nối nằm trong cấu hình riêng của từng máy hoặc máy chủ.
6. **Mã, hình ảnh và nội dung do nhóm tự làm.** Học kỹ thuật từ website khác rồi tự cài đặt theo cách của mình, không sao chép mã, hình hay nội dung của ai, kể cả các hiệu ứng nổi bật. Ghi lại nguồn tham khảo và cách dùng công cụ AI.

## Lộ trình tám bước

| Bước | Việc cần làm | Đầu ra | Cách kiểm tra |
|---|---|---|---|
| 1. Yêu cầu | Khảo sát và phỏng vấn người dùng thật, lập danh sách chức năng có mã (F01, F02, ...) | `docs/requirements.md` | Mỗi chức năng có người dùng, mức ưu tiên và tiêu chí đạt |
| 2. Nghiên cứu | Sàng lọc website cùng lĩnh vực bằng dữ liệu lượng truy cập, phân tích sâu ba website | Bảng so sánh, rút ra điểm áp dụng và điểm khác biệt | Mỗi điểm áp dụng có dẫn chứng từ website tham khảo |
| 3. Nền tảng | Chọn tự xây dựng thay vì dùng mã mẫu; làm bản giao diện tĩnh HTML, CSS, JavaScript | Bản frontend tĩnh chạy được | Hết luồng chính trên trình duyệt, ghi lại hạn chế (dữ liệu lưu ở trình duyệt, không chống trùng được) |
| 4. Thiết kế | Wireframe, hệ thống thiết kế, sơ đồ cơ sở dữ liệu, quy trình nghiệp vụ | `docs/ui-design.md`, `docs/database-design.md`, `docs/business-workflow.md` | Kiểm tra tương phản màu, lưới 8 px, khổ 1366, 768, 390 px |
| 5. Phát triển | Chuyển sang ASP.NET Core MVC, EF Core, migration, mỗi chức năng một nhánh | Mã nguồn tách controller, service, model | Mỗi pull request làm một việc, được xem xét trước khi gộp |
| 6. Tích hợp | Thanh toán, email xác thực, bản đồ, video, biểu đồ | Khóa cấu hình đặt ngoài repo; khi thiếu khóa thì ẩn tính năng thay vì làm lỗi trang | Chạy được cả khi thiếu khóa |
| 7. Kiểm thử | Unit test, kiểm thử tích hợp, kịch bản trình duyệt tự động, kiểm thử thủ công theo test case | `TEST_PLAN.md`, `docs/testing/`, `tests/` | Có luồng chính, dữ liệu biên, trường hợp lỗi, tấn công cơ bản, nhiều người cùng thao tác |
| 8. Triển khai | Đưa lên máy chủ thật, đo lại trên môi trường thật | Website chạy ổn định, tài liệu cài đặt | Chạy thử trọn luồng trên máy chủ thật, không chỉ trên máy cá nhân |

## Quy tắc nghiệp vụ nên chốt bằng số

Đây là các quy tắc PawCare đã chốt. Đề tài khác chọn con số khác, nhưng phải chốt và gom vào một chỗ.

- **Đặt lịch:** bước 15 phút; giữ chỗ 10 phút trước khi xác nhận; đặt cọc 20% kèm mức hoàn cọc theo thời điểm hủy; hạn mức và đặt cọc tăng theo số lần lỡ hẹn; gợi ý ba giờ trống kế tiếp khi giờ đã chọn vừa bị giữ.
- **Báo giá:** giá dịch vụ cộng phụ thu theo cân nặng và độ dài lông nhân hệ số của dịch vụ, cộng phụ thu theo loài. Phụ thu lưu trong bảng cơ sở dữ liệu để tiệm đổi giá mà không sửa mã.
- **Bán hàng:** trừ kho có điều kiện trong cùng giao dịch với đơn; đơn thanh toán trực tuyến giữ hàng 10 phút, quá hạn thì tác vụ nền tự hủy; mã giảm giá khóa dòng khi giữ lượt.
- **Tài khoản:** mã OTP băm, hiệu lực 10 phút, sai 5 lần thì hủy mã, gửi lại sau 60 giây, tối đa 5 lần mỗi giờ; khóa tài khoản 15 phút sau 5 lần đăng nhập sai.
- **Điểm thành viên:** điểm tích sau một thời gian chờ bằng thời hạn đổi trả để chặn lỗi "mua, đổi điểm, trả hàng"; hoàn trả thì thu hồi điểm; có hạn dùng và giới hạn số lần đổi. Giá trị cụ thể nằm trong `Services/LoyaltyRules.cs` và `docs/business-workflow.md`.
- **Dữ liệu cá nhân hóa có dẫn chứng:** lộ trình chăm sóc chia theo nhóm lông, hiện khoảng thời gian thay vì một con số cứng, kèm mục "Nguồn tham khảo" gồm các nguồn đã mở đọc. Mức chắc chắn của từng con số được nói thật.

## Cấu trúc mã đề xuất

- **Controller** nhận yêu cầu, kiểm tra quyền và mã chống giả mạo, rồi gọi service. Không chứa quy tắc nghiệp vụ.
- **Service** chứa toàn bộ quy tắc: tính giá, giờ trống, giữ chỗ, đặt cọc, mã giảm giá, điểm.
- **Model và EF Core** quản lý bảng, ràng buộc, chỉ mục duy nhất và migration.
- **Tác vụ nền** hủy giữ chỗ quá hạn, hủy đơn chờ thanh toán, đánh dấu lịch "không đến".
- **Dữ liệu mẫu** nạp khi khởi động; dữ liệu demo chỉ nạp ở môi trường phát triển hoặc khi bật cờ cấu hình, không bao giờ mặc định ở môi trường thật.

## Bảo mật: rủi ro, biện pháp, cách kiểm

| Rủi ro | Biện pháp | Cách kiểm |
|---|---|---|
| Giả mạo yêu cầu (CSRF) | Mọi thao tác ghi dùng POST có mã chống giả mạo | Gửi POST không mã, phải bị từ chối |
| Chèn SQL | Truy vấn qua EF Core; câu SQL viết tay chỉ để khóa dòng và đều tham số hóa | Đếm bằng `git grep`, không đếm tay |
| Chèn script (XSS) | Razor mã hóa khi hiển thị; JavaScript dùng `textContent`; nơi phải dựng HTML bằng `innerHTML` thì mọi dữ liệu người dùng đi qua hàm mã hóa (`esc` trong `booking-wizard.js`) trước khi chèn | Đặt tên chứa thẻ script rồi mở lại trang |
| Truy cập trang quản trị | Controller quản trị yêu cầu vai trò Admin | Mở trang khi chưa đăng nhập và khi đăng nhập khách |
| Xem dữ liệu người khác (IDOR) | Mọi truy vấn lọc theo tài khoản đang đăng nhập; không nhận mã người dùng từ trình duyệt; đơn không thuộc tài khoản trả 404 | Truyền mã đơn, mã bé, mã lịch của tài khoản khác vào mọi chức năng |
| Lộ mật khẩu, OTP | Băm mật khẩu bằng Identity; OTP lưu dạng băm; khóa cấu hình ngoài repo | Quét repo tìm chuỗi giống bí mật, không in giá trị |
| Giả mạo kết quả thanh toán | Kiểm tra chữ ký, số tiền, trạng thái; mỗi giao dịch cập nhật đơn một lần | Gửi kết quả sai chữ ký, sai số tiền |
| Tranh chấp đồng thời | Giao dịch và khóa dòng; trừ kho có điều kiện | Hai yêu cầu cùng lúc cho cùng một giờ, chỉ một thành công |
| Giá do trình duyệt gửi | Tính lại giá ở máy chủ lúc xác nhận | Sửa giá trong form, tổng tiền phải không đổi |
| Chuyển hướng ra ngoài | `returnUrl` chỉ nhận đường dẫn nội bộ | Thử `//site-khac`, `https://site-khac` |
| Lạm dụng tạo dữ liệu | Giới hạn số hồ sơ mỗi tài khoản và số lần tạo nhanh mỗi phút; khóa đăng nhập | Tạo liên tục đến khi bị chặn |

## Kiểm thử

- **Unit test** cho quy tắc nghiệp vụ thuần túy (tính giá, chu kỳ, điểm).
- **Kiểm thử tích hợp** chạy ứng dụng thật trên cơ sở dữ liệu tạm có tên ngẫu nhiên, xóa sau khi xong; không chạm cơ sở dữ liệu phát triển. Kiểm tra cả việc áp dụng migration trên cơ sở dữ liệu trống và có dữ liệu cũ.
- **Trình duyệt tự động** đi qua luồng chính của khách, vì lỗi JavaScript không bị unit test bắt được.
- **Tranh chấp đồng thời:** dựng đúng một nguồn lực (một nhân viên, một món hàng cuối) để chứng minh chỉ một yêu cầu thành công.
- **Truy cập:** chạy công cụ kiểm tra tương phản và trợ năng trên các trang chính.
- Mỗi trường hợp có tên test, kết quả mong đợi và kết quả thực tế; ghi vào `TEST_PLAN.md` kèm ngày chạy.

## Thiết kế giao diện

- Hệ thống thiết kế viết thành tài liệu: bảng màu, một phông chữ duy nhất, lưới 8 px, nút, thẻ, các mốc responsive.
- Màu đạt WCAG AA: chữ thường từ 4,5:1, chữ lớn, viền ô nhập và biểu tượng từ 3:1. Màu nhấn sáng chỉ dùng làm nền nút, không dùng làm chữ trên nền trắng.
- Chữ trên trang ngắn, mỗi khối một ý. Ghi chú nội bộ của nhóm không bao giờ hiện lên giao diện.
- Ảnh nén, đặt kích thước, tải khi cần. Với máy chủ miễn phí tốc độ thấp, dung lượng mỗi trang là một ràng buộc thiết kế.
- Hiệu ứng chuyển động tôn trọng cài đặt giảm chuyển động của hệ điều hành và không chặn thao tác chính.

## Triển khai

- **Triển khai thử sớm** và đo trên môi trường thật. Các vấn đề nhóm gặp: mạng chặn cổng kết nối cơ sở dữ liệu, gói publish vượt dung lượng cho phép, tốc độ tải thấp.
- Khi không cập nhật được cơ sở dữ liệu từ xa, cho ứng dụng tự áp dụng migration lúc khởi động ở môi trường thật. Vì vậy mọi migration phải an toàn với dữ liệu đang có, và seed không được làm ứng dụng sập khi schema lệch.
- Giảm dung lượng: chỉ giữ runtime cần dùng, nén ảnh, nén phản hồi văn bản, chuyển video sang dịch vụ ngoài.
- Bật HTTPS và HSTS khi đã có chứng chỉ.
- **Sau khi nộp báo cáo, giữ ổn định mọi đường dẫn mà báo cáo đã ghi** (địa chỉ website, tên repo, tên và vị trí tài liệu, thư mục minh chứng). Cập nhật nội dung được, đổi tên hoặc xóa thì không.

## Làm việc nhóm và công cụ AI

- Mỗi chức năng một nhánh, mỗi pull request một việc. Gộp nhánh chính vào nhánh của mình trước khi tạo pull request và kiểm tra migration trước khi gộp, vì nhánh tách từ bản cũ gây xung đột.
- Trưởng nhóm xem xét mã, chạy thử theo danh sách kiểm tra trong issue rồi mới gộp.
- AI giúp viết mã và tài liệu nhanh, nhưng nhóm giữ quyền quyết định: nêu rõ phạm vi và ràng buộc, yêu cầu **lập kế hoạch trước và được duyệt rồi mới sửa mã**, kiểm chứng bằng build, test và chạy thử.
- Không cho công cụ AI đọc hoặc in tệp bí mật; kiểm tra thay đổi trước khi commit để không lọt chuỗi giống bí mật.
- Ghi nhật ký sử dụng AI: ai làm, lúc nào, công cụ nào, mục đích gì, AI đề xuất gì, nhóm quyết định gì và vì sao, cách kiểm chứng.

## Tài liệu của một đồ án chỉnh chu

Một chỗ duy nhất cho mỗi chủ đề, tên ổn định:

- `README.md`: giới thiệu, chạy nhanh, liên kết tài liệu.
- Hướng dẫn cho nhà phát triển: cài đặt, khóa cấu hình (chỉ ghi tên khóa), chạy test, xử lý lỗi thường gặp.
- Hướng dẫn sử dụng có ảnh chụp khoanh đỏ từng bước, cho khách và quản trị.
- Kiến trúc, cơ sở dữ liệu, nghiệp vụ, thiết kế giao diện, kế hoạch kiểm thử, `CHANGELOG.md`, nhật ký sử dụng AI.
- Tài liệu phải đúng với mã: mọi con số, tên khóa, nút bấm được đối chiếu với mã hoặc chạy thử, không chép từ tài liệu cũ.

## Danh sách kiểm tra trước khi nộp

- [ ] Mọi quy tắc nghiệp vụ có con số và nằm một chỗ trong mã.
- [ ] Giá, kho, giờ, quyền sở hữu được kiểm tra ở máy chủ; có test chứng minh.
- [ ] Hai yêu cầu cùng lúc vào cùng nguồn lực chỉ một thành công.
- [ ] Thiếu khóa cấu hình thì tính năng ẩn đi, trang không lỗi.
- [ ] Không có bí mật trong repo (quét cả lịch sử gần đây); tài khoản demo không dùng mật khẩu quản trị thật.
- [ ] Dữ liệu demo không tự nạp ở môi trường thật.
- [ ] Migration chạy được trên cơ sở dữ liệu trống và có dữ liệu cũ.
- [ ] Màu đạt tương phản; trang dùng được bằng bàn phím; có mô tả thay thế cho ảnh có nghĩa.
- [ ] Đã chạy thử trọn luồng trên máy chủ thật, kể cả thanh toán thử.
- [ ] Mọi đường dẫn đã ghi trong báo cáo còn mở được.
- [ ] Nhật ký sử dụng AI đầy đủ; nguồn tham khảo và hình ảnh có ghi nguồn.
