# NHẬT KÝ SỬ DỤNG AI – NHÓM 4 PAWCARE

## Quy ước sử dụng

1. Mỗi buổi một phần lớn; mỗi người một mục riêng trong mỗi buổi, chỉ viết trong mục của mình.
2. Mã mỗi lần ghi có dạng `B2-TN-01` (B + số buổi + tên mình + số thứ tự).
3. Ghi ngay lúc dùng AI, đi qua nhánh riêng và pull request; commit dạng `docs: ghi nhật ký AI B2-TN-01`.
4. Mỗi lần ghi gồm công cụ, mục đích, yêu cầu gửi AI (tóm lược, biên tập cho rõ), bảng quyết định của nhóm và cách nhóm kiểm chứng.

## Mục lục

- [Buổi 1](#buổi-1)
- [Buổi 2](#buổi-2)
- [Giai đoạn 3](#giai-đoạn-3--aspnet-core-mvc-131114122026)

# BUỔI 1

> Mã của Buổi 1: AI 1 (Claude) là B1-01; AI 2 (ChatGPT) là B1-02.

## SỬ DỤNG AI 1 (CLAUDE) PHÂN TÍCH YÊU CẦU
## Prompt
Bạn là chuyên gia phân tích nghiệp vụ cho dự án thương mại điện tử.
Thông tin dự án:

* Tên dự án: PawCare
* Sản phẩm hoặc dịch vụ: tiệm spa và grooming thú cưng, một chi nhánh, tự vận hành tại HCM. Đặt lịch dịch vụ là phần chính, bán đồ cho thú cưng là phần phụ.
* Khách hàng mục tiêu: Chủ nuôi chó mèo, chủ yếu dưới 45 tuổi, mới nuôi hoặc ít kinh nghiệm, đang đặt lịch qua tin nhắn hoặc hotline; Gia đình nuôi từ 2 thú trở lên
* Vấn đề kinh doanh:

Không biết chăm đúng, khó dự tính chi phí: Không rõ ăn bao nhiêu, bao lâu tắm hoặc cắt tỉa một lần, tốn bao nhiêu mỗi tháng.
Giá khó đoán: Giá niêm yết một đằng, phụ phí phát sinh theo lông và cân nặng, hóa đơn cuối cao hơn dự kiến
Đặt lịch thủ công: Phải nhắn tin hoặc gọi, không biết giờ trống đúng groomer, chờ xác nhận, dịp lễ tết dễ kín
Lo lắng khi giao thú cho người khác: Không biết sau dịch vụ bé thế nào
Xếp lịch thủ công (của tiệm): Dễ trùng lịch, khó cân đối giờ vắng và giờ kín.

* Website tham khảo: [Pet Mart Cửa Hàng Thú Cưng | Hà Nội, TP.HCM, Đà Nẵng, Hải Phòng](https://www.petmart.vn/)
[Dịch Vụ Grooming Cắt Tỉa Lông Chó Mèo tại TPHCM](https://dogparadise.vn/blogs/dich-vu/dich-vu-grooming-cat-tia-long-cho-meo)
[Mobile Pet Grooming Near You - Book Groomit Today](https://www.groomit.me/)
* Thời gian thực hiện: 7 tuần.
* Quy mô nhóm: 7 thành viên.

  - *Kết quả khảo sát ba website:*
  1. Pet Mart: có tìm kiếm và danh mục lớn, mua hàng trực tuyến; hệ thống lớn có thể vượt nhu cầu của một tiệm nhỏ.
  2. Dog Paradise: công khai bảng giá và quy trình grooming, nhưng bảng giá dạng ảnh khó tra cứu; trang khuyến khích liên hệ hoặc đặt trước.
  3. Groomit (Mỹ): đặt lịch số hóa, tra giá theo đặc điểm thú cưng và khu vực; mô hình tại nhà/xe lưu động khó áp dụng cho một tiệm đơn lẻ.

Hãy đề xuất:

1. Mục tiêu và phạm vi dự án.
2. Các nhóm người dùng và quyền hạn.
3. Danh sách chức năng cần có.
4. Quy trình nghiệp vụ chính.
5. Yêu cầu phi chức năng.
6. Các chức năng nên hoàn thành ở phiên bản đầu tiên.
7. Các chức năng nâng cao có thể bổ sung.
8. Rủi ro khi triển khai và cách giảm thiểu.

Phân biệt rõ:

* Yêu cầu bắt buộc.
* Yêu cầu có thể phát triển sau.
* Đề xuất cần nhóm xác minh thêm.

Không giả định nhóm có đủ thời gian hoặc năng lực để triển khai tất cả chức năng. Hãy giải thích cơ sở của từng đề xuất.
## Quy ước nhãn:
- **[BB]** là yêu cầu bắt buộc: thiếu thì hệ thống không giải quyết được vấn đề cốt lõi.
- **[SAU]** là có thể phát triển sau.
- **[XM]** là đề xuất cần nhóm xác minh với chủ tiệm hoặc khách trước khi chốt.

Giả định: hệ thống ở mức sản phẩm chạy được (web responsive), chưa phải hệ thống vận hành thật quy mô lớn. 

## 1. Mục tiêu và phạm vi
**Mục tiêu kinh doanh**
- Chuyển việc đặt lịch từ nhắn tin/gọi điện sang đặt lịch trực tuyến theo khung giờ trống. **[BB]** Đây là vấn đề lớn nhất và là nguồn doanh thu chính.
- Giá minh bạch ngay từ trước khi đặt: khách thấy khoảng giá theo cân nặng và loại lông, phụ phí được nêu rõ. **[BB]** Nó giải quyết nỗi lo "hóa đơn cao hơn dự kiến".
- Cho chủ nuôi biết thú cưng đang ở bước nào và kết quả sau dịch vụ. **[BB]** Nó giải quyết nỗi lo khi giao thú.
- Giảm trùng lịch và giúp tiệm thấy giờ vắng/giờ kín. **[BB]**
- Hướng dẫn chăm sóc và nhắc lịch định kỳ cho chủ nuôi mới, đồng thời kéo khách quay lại. **[BB]**
- Bán đồ thú cưng (phụ). **[SAU]**
- Chỉ số nên đo **[XM]**: tỷ lệ lịch đặt qua hệ thống, số lần trùng lịch/tháng, thời gian từ lúc khách hỏi đến lúc lịch được xác nhận, tỷ lệ khách quay lại.

**Trong phạm vi:** một chi nhánh tại HCM, chó và mèo, đặt lịch dịch vụ tại tiệm, hồ sơ thú cưng, báo giá, quản lý lịch groomer, cập nhật trạng thái, bán sản phẩm ở mức cơ bản.
**Ngoài phạm vi (phiên bản đầu):** nhiều chi nhánh, dịch vụ tại nhà, ứng dụng di động riêng, thú cưng khác ngoài chó mèo, vận chuyển đơn hàng, chăm sóc thú y/y tế, đưa đón thú. 

## 2. Nhóm người dùng và quyền hạn

| Nhóm | Quyền chính | Nhãn |
| --- | --- | --- |
| Khách vãng lai (chưa đăng nhập) | Xem dịch vụ, bảng giá, nội dung hướng dẫn, sản phẩm. | **[BB]** |
| Chủ nuôi (đã đăng ký) | Quản lý hồ sơ nhiều thú; đặt/hủy/dời lịch; xem trạng thái, ảnh, ghi chú sau dịch vụ; đánh giá dịch vụ; xem lịch sử; mua sản phẩm. | **[BB]** |
| Groomer/nhân viên | Xem lịch của mình; check-in/check-out; cập nhật trạng thái, ảnh, ghi chú; ghi nhận phụ phí; xem đánh giá từ khách hàng | **[BB]** |
| Chủ tiệm/quản lý | Toàn quyền: cấu hình dịch vụ, giá, ca làm, groomer, sản phẩm; duyệt/sửa/hủy lịch; xem báo cáo; quản lý tài khoản nhân viên; xem đánh giá từ khách hàng và rating nhân viên. | **[BB]** |

*Với tiệm tự vận hành, chủ tiệm thường kiêm lễ tân nên chưa tách vai trò này (bốn vai trò đã đủ cho phiên bản đầu).*
**Quy tắc phân quyền bắt buộc:** chủ nuôi chỉ thấy dữ liệu của mình; groomer chỉ sửa trạng thái các lịch được giao; chỉ chủ tiệm đổi giá và cấu hình. **[BB]**

## 3. Danh sách chức năng

**A. Tài khoản và hồ sơ thú cưng**
| Chức năng | Nhãn | Cơ sở |
| --- | --- | --- |
| Đăng ký/đăng nhập bằng email hoặc SĐT. | **[BB]** | Gắn lịch và lịch sử với một người |
| Hồ sơ thú cưng: loài, giống, tuổi, cân nặng, loại/độ dài lông, tính cách, ghi chú đặc biệt; nhiều thú/tài khoản | **[BB]** | Là dữ liệu đầu vào để tính giá và thời lượng; phục vụ nhóm nuôi từ 2 thú. |
| Đặt lịch không cần tài khoản (chỉ SĐT) | **[XM]** | Giảm rào cản nhưng khó gắn lịch sử; hỏi khách có chịu đăng ký không |

**B. Dịch vụ và giá**
| Chức năng | Nhãn | Cơ sở |
| --- | --- | --- |
| Danh mục dịch vụ, thời lượng, bảng giá theo bậc cân nặng/loại lông | **[BB]** | Giá là điểm yếu số 1 |
| Ước tính giá trước khi đặt từ hồ sơ thú, hiển thị khoảng giá và điều kiện phụ phí | **[BB]** | Giải quyết “giá niêm yết một đằng, hóa đơn một nẻo” |
| Ghi nhận phụ phí phát sinh và in hóa đơn chi tiết từng khoản | **[BB]** | Minh bạch sau dịch vụ |
| Chủ nuôi xác nhận phụ phí phát sinh trong hệ thống trước khi làm | **[SAU]** | Giá trị cao nhưng cần quy trình và thông báo thời gian thực; giai đoạn đầu nhân viên gọi/nhắn xác nhận rồi ghi lại |
| Quy tắc phụ phí cụ thể (lông rối, thú hung dữ, cân nặng vượt bậc) | **[XM]** | Chỉ chủ tiệm biết; thiếu thì công cụ ước giá sai |

**C. Đặt lịch**
| Chức năng | Nhãn | Cơ sở |
| --- | --- | --- |
| Xem khung giờ trống theo ngày và theo groomer | **[BB]** | "Không biết giờ trống đúng groomer" |
| Đặt 1 hoặc nhiều thú trong cùng một lần đặt | **[BB]** | Nhóm khách đích có 2+ thú; hệ thống cộng thời lượng |
| Chặn trùng lịch (khóa slot khi đang đặt) | **[BB]** | Trùng lịch là vấn đề của tiệm |
| Xác nhận lịch tự động khi slot hợp lệ | **[XM]** | Đỡ việc cho tiệm nhưng chủ tiệm có thể muốn duyệt thủ công |
| Hủy/dời lịch theo chính sách | **[BB]** | Phải có chức năng; nội dung chính sách (hạn hủy, phí) |
| Đặt cọc cho dịp lễ/Tết | **[SAU]** | Giảm no-show, nhưng cần cổng thanh toán và chính sách rõ |
| Email xác nhận và nhắc lịch | **[BB]** | Rẻ, ít rủi ro tích hợp |
| Nhắc qua Zalo/SMS | **[SAU]** | Hợp thói quen khách VN nhưng phát sinh chi phí và thủ tục tích hợp |

**D. Vận hành tiệm**
| Chức năng | Nhãn | Cơ sở |
| --- | --- | --- |
| Lịch theo groomer/ngày; ca làm và ngày nghỉ | **[BB]** | Cốt lõi của "xếp lịch thủ công" |
| Check-in: ghi cân nặng/tình trạng lông thực tế, điều chỉnh giá nếu lệch | **[BB]** | Điểm phát sinh phụ phí |
| Cập nhật trạng thái (đã nhận → đang tắm → sấy/cắt → xong → sẵn sàng đón) | **[BB]** | Rẻ mà giảm được nỗi lo; chỉ cần đổi trạng thái |
| Ảnh trước/sau và ghi chú sau dịch vụ | **[BB]** | Trả lời “sau dịch vụ bé thế nào”; chỉ upload ảnh + ô ghi chú |
| Báo cáo cơ bản: số lịch, tỷ lệ lấp đầy theo khung giờ, no-show, doanh thu | **[BB]** | Để cân đối giờ vắng/kín; chưa cần biểu đồ phức tạp |

**E. Hướng dẫn chăm sóc**
| Chức năng | Nhãn | Cơ sở |
| --- | --- | --- |
| Nội dung chu kỳ tắm/cắt tỉa theo loài, giống, loại lông | **[BB]** | Giải quyết không rõ ăn bao nhiêu, bao lâu tắm hoặc cắt tỉa một lần |
| Lượng ăn tham khảo | **[XM]** | Phụ thuộc loại thức ăn, độ tuổi, sức khỏe; sai có thể gây hại. Nếu làm thì ghi "tham khảo" và dẫn nguồn, hoặc bỏ |
| Nhắc lịch grooming kế tiếp theo chu kỳ sau mỗi lịch hoàn thành | **[BB]** | Đơn giản và kéo khách quay lại |
| Ước tính chi phí grooming hàng tháng (số thú × chu kỳ × giá) | **[BB]** | Tái dùng dữ liệu giá; trả lời “tốn bao nhiêu mỗi tháng” |
| Ước tính chi phí thức ăn và vật dụng | **[SAU]** | Cần dữ liệu ngoài phạm vi tiệm |

**F. Bán sản phẩm (phần phụ)**
| Chức năng | Nhãn | Cơ sở |
| --- | --- | --- |
| Danh mục và trang chi tiết sản phẩm | **[XM]** | Có bắt buộc theo yêu cầu "thương mại điện tử" của đề tài không? |
| Đặt hàng, nhận/thanh toán tại tiệm hoặc mua kèm khi đặt lịch | **[XM]** | Tối thiểu hóa vận chuyển và tồn kho |
| Giao hàng, mã giảm giá, quản lý tồn kho đầy đủ | **[SAU]** | Phức tạp, không thuộc lõi |

**G. Thanh toán và quản trị**
| Chức năng | Nhãn | Cơ sở |
| --- | --- | --- |
| Ghi nhận thanh toán tại tiệm (tiền mặt/chuyển khoản/QR) | **[BB]** | Không phụ thuộc bên thứ ba |
| Cổng thanh toán trực tuyến | **[SAU]** | Cần đăng ký merchant, thời gian kiểm thử |
| Quản lý tài khoản, phân quyền, dịch vụ, giá, sản phẩm | **[BB]** | Không có thì mọi thay đổi phải nhờ lập trình viên |

## 4. Quy trình nghiệp vụ chính

**4.1 Tư vấn và báo giá → đặt lịch**
1. Khách tạo hồ sơ thú (hoặc chọn thú đã có) và chọn dịch vụ.
2. Hệ thống hiển thị khoảng giá và điều kiện phụ phí.
3. Khách chọn ngày và khung giờ trống (có thể chọn groomer).
4. Hệ thống tính tổng thời lượng, giữ chỗ và chặn trùng.
5. Lịch được xác nhận tự động hoặc chờ tiệm duyệt.
6. Hệ thống gửi email xác nhận.

**4.2 Ngày dịch vụ**
1. Khách đến, nhân viên check-in và ghi tình trạng của pet thực tế (cân nặng, lông, bệnh nền,…).
2. Nếu lệch khỏi báo giá, nhân viên ghi phụ phí và báo khách xác nhận (ghi lại).
3. Groomer thực hiện và cập nhật trạng thái theo từng bước.
4. Hoàn tất: tải ảnh, ghi chú.
5. Khách thanh toán, hệ thống chốt hóa đơn chi tiết và trả thú.

**4.3 Hủy/dời/trễ giờ/no-show**
- Khách hủy hoặc dời trong hạn → slot được giải phóng.
- Quá hạn → áp dụng chính sách phí **[XM]**.
- Không đến → đánh dấu no-show; nhiều lần thì có thể khóa acc.

**4.4 Sau dịch vụ**
- Cho phép KH đánh giá chất lượng dịch vụ.
- Hệ thống tính ngày đề xuất cho lần sau theo chu kỳ.
- Gửi nhắc trước hạn; khách bấm vào là sang bước đặt lịch.

**4.5 Mua sản phẩm**
- Chọn sản phẩm → đặt → nhận/thanh toán tại tiệm → trừ tồn kho (nếu có).

**4.6 Vận hành định kỳ của chủ tiệm**
- Xem báo cáo lấp đầy → điều chỉnh ca làm hoặc khung giờ mở → giá/ưu đãi giờ vắng.

## 5. Yêu cầu phi chức năng

| Nhóm | Yêu cầu | Nhãn |
| --- | --- | --- |
| Bảo mật | HTTPS, băm mật khẩu, phân quyền theo vai trò, chống truy cập dữ liệu người khác | **[BB]** |
| Dữ liệu cá nhân | Chỉ thu thập dữ liệu cần thiết (SĐT, thông tin thú), có thông báo mục đích; ảnh thú chỉ hiển thị cho chủ của nó. Nhóm nên đối chiếu quy định bảo vệ dữ liệu cá nhân hiện hành của VN | **[BB]** |
| Toàn vẹn đặt lịch | Hai người không thể đặt cùng một slot (xử lý đồng thời) | **[BB]** |
| Dùng được trên điện thoại | Giao diện responsive; khách chủ yếu đặt qua điện thoại | **[BB]** |
| Dễ dùng | Người mới nuôi dùng được không cần hướng dẫn; đặt lịch tối đa vài bước | **[BB]** |
| Địa phương hóa | Tiếng Việt, VND, múi giờ VN | **[BB]** |
| Hiệu năng | Trang chính và xem slot phản hồi nhanh ở mức chấp nhận được | **[BB]** |
| Sao lưu | Sao lưu dữ liệu định kỳ | **[BB]** |
| Tính sẵn sàng/mở rộng | Cam kết uptime cao, mở rộng đa chi nhánh | **[SAU]** |

## 6. Chức năng nên hoàn thành ở phiên bản đầu
- [ ] 1. Tài khoản, phân quyền 4 vai trò
- [ ] 2. Hồ sơ nhiều thú
- [ ] 3. Danh mục dịch vụ và bảng giá theo bậc
- [ ] 4. Ước tính giá trước khi đặt
- [ ] 5. Đặt lịch theo slot + chặn trùng + nhiều thú
- [ ] 6. Hủy/dời lịch
- [ ] 7. Lịch groomer, ca làm
- [ ] 8. Check-in, phụ phí, hóa đơn chi tiết
- [ ] 9. Cập nhật trạng thái + ghi chú sau dịch vụ (+ ảnh)
- [ ] 10. Email xác nhận/nhắc lịch
- [ ] 11. Nội dung chu kỳ chăm sóc + nhắc lần sau
- [ ] 12. Đánh giá chất lượng dịch vụ 
- [ ] 13. Báo cáo cơ bản

## 7. Chức năng nâng cao
- [ ] Chủ nuôi xác nhận phụ phí trực tuyến
- [ ] Nhắc lịch qua Zalo/SMS
- [ ] Cổng thanh toán và đặt cọc dịp lễ
- [ ] Gói/combo dịch vụ, thẻ thành viên, tích điểm
- [ ] Giá hoặc ưu đãi theo giờ vắng/kín, chỉ nên làm khi có dữ liệu lấp đầy từ báo cáo cơ bản
- [ ] Hồ sơ tiêm phòng và nhắc lịch tiêm; tiệm không phải phòng khám thú y nên cần xem có phù hợp không
- [ ] Quản lý tồn kho và giao hàng đầy đủ
- [ ] Chatbot tư vấn, gợi ý dịch vụ bằng AI; rủi ro đưa ra lời khuyên sai về chăm sóc
- [ ] Đa chi nhánh, ứng dụng di động riêng

## 8. Rủi ro và cách giảm thiểu

| Rủi ro | Ảnh hưởng | Giảm thiểu |
| --- | --- | --- |
| Phạm vi phình to (muốn làm đủ mọi pain point) | Không kịp 7 tuần | Chốt MVP ở mục 6 từ tuần 1; có danh sách cắt giảm sẵn |
| Đặt lịch + chống trùng phức tạp hơn dự kiến | Lỗi lõi | Làm sớm nhất; kiểm thử đặt đồng thời; tách chặn trùng thành module riêng |
| Thiếu dữ liệu giá thật và quy tắc phụ phí | Ước giá sai, khách mất tin | Khảo sát giá các dịch vụ chăm sóc thú cưng; hiển thị khoảng giá, không hiển thị giá cố định |
| Khách không muốn đăng ký tài khoản | Giảm tỷ lệ đặt | Kiểm tra bằng khảo sát nhanh; cân nhắc đặt lịch chỉ với SĐT |
| Tranh chấp về phụ phí/hủy lịch | Mất khách | Chính sách hiển thị rõ lúc đặt; hóa đơn chi tiết; ghi nhận xác nhận phụ phí |
| Dữ liệu cá nhân và ảnh thú bị lộ | Pháp lý, mất uy tín | Phân quyền chặt, HTTPS, thu thập tối thiểu |
| Nội dung chăm sóc sai (đặc biệt lượng ăn) | Có thể hại thú | Chỉ đăng nội dung có nguồn; ghi “tham khảo”; bỏ phần lượng ăn nếu không kiểm chứng được |
| Phụ thuộc bên thứ ba (email, thanh toán, Zalo) | Trễ tiến độ | MVP chỉ dùng email; hoãn thanh toán và Zalo |
| 7 thành viên khó phối hợp, năng lực kỹ thuật không đều | Chậm, lỗi tích hợp | Phân vai rõ, chia module độc lập, họp ngắn hàng tuần, đánh giá năng lực thật ở tuần 1 |
| Không có người dùng thật để kiểm chứng | Không biết giải pháp có hiệu quả | Thử nghiệm với 5–10 khách quen; nếu là bản demo thì dùng kịch bản kiểm thử có dữ liệu mô phỏng |


# SỬ DỤNG AI 2 (ChatGPT) ĐỂ PHẢN BIỆN VÀ ĐÁNH GIÁ

## Prompt
Bạn là người phản biện độc lập cho một dự án website thương mại điện tử do nhóm sinh viên thực hiện trong một học phần. 

Tôi sẽ cung cấp thông tin dự án: 

- **Tên dự án:** PawCare 
- **Sản phẩm hoặc dịch vụ:** Tiệm spa và grooming thú cưng, một chi nhánh, tự vận hành tại HCM. Đặt lịch dịch vụ là phần chính, bán đồ cho thú cưng là phần phụ. 
- **Khách hàng mục tiêu:** Chủ nuôi chó mèo, chủ yếu dưới 45 tuổi, mới nuôi hoặc ít kinh nghiệm, đang đặt lịch qua tin nhắn hoặc hotline; Gia đình nuôi từ 2 thú trở lên.
- **Vấn đề kinh doanh:**  
  - *Không biết chăm đúng, khó dự tính chi phí:* Không rõ ăn bao nhiêu, bao lâu tắm hoặc cắt tỉa một lần, tốn bao nhiêu mỗi tháng. 
  - *Giá khó đoán:* Giá niêm yết một đằng, phụ phí phát sinh theo lông và cân nặng, hóa đơn cuối cao hơn dự kiến.
  - *Đặt lịch thủ công:* Phải nhắn tin hoặc gọi, không biết giờ trống đúng groomer, chờ xác nhận, dịp lễ tết dễ kín.
  - *Lo lắng khi giao thú cho người khác:* Không biết sau dịch vụ bé thế nào.
  - *Xếp lịch thủ công (của tiệm):* Dễ trùng lịch, khó cân đối giờ vắng và giờ kín.  
- **Website tham khảo:** 
  - [Pet Mart Cửa Hàng Thú Cưng | Hà Nội, TP.HCM, Đà Nẵng, Hải Phòng](https://www.petmart.vn/) 
  - [Dịch Vụ Grooming Cắt Tỉa Lông Chó Mèo tại TPHCM](https://dogparadise.vn/blogs/dich-vu/dich-vu-grooming-cat-tia-long-cho-meo) 
  - [Mobile Pet Grooming Near You - Book Groomit Today](https://www.groomit.me/) 
- **Thời gian thực hiện:** 7 tuần 
- **Quy mô nhóm:** 7 thành viên 

Dưới đây là danh sách yêu cầu do một công cụ AI khác đề xuất: 

**Quy ước nhãn:**
- `[BB]` là yêu cầu bắt buộc: thiếu thì hệ thống không giải quyết được vấn đề cốt lõi.
- `[SAU]` là có thể phát triển sau.
- `[XM]` là đề xuất cần nhóm xác minh với chủ tiệm hoặc khách trước khi chốt.

*Giả định:* Hệ thống ở mức sản phẩm chạy được (web responsive), chưa phải hệ thống vận hành thật quy mô lớn. 

### 1. Mục tiêu và phạm vi
**Mục tiêu kinh doanh**
1. Chuyển việc đặt lịch từ nhắn tin/gọi điện sang đặt lịch trực tuyến theo khung giờ trống. `[BB]` Đây là vấn đề lớn nhất và là nguồn doanh thu chính.
2. Giá minh bạch ngay từ trước khi đặt: khách thấy khoảng giá theo cân nặng và loại lông, phụ phí được nêu rõ. `[BB]` Nó giải quyết nỗi lo "hóa đơn cao hơn dự kiến".
3. Cho chủ nuôi biết thú cưng đang ở bước nào và kết quả sau dịch vụ. `[BB]` Nó giải quyết nỗi lo khi giao thú.
4. Giảm trùng lịch và giúp tiệm thấy giờ vắng/giờ kín. `[BB]`
5. Hướng dẫn chăm sóc và nhắc lịch định kỳ cho chủ nuôi mới, đồng thời kéo khách quay lại. `[BB]`
6. Bán đồ thú cưng (phụ). `[SAU]`

**Chỉ số nên đo `[XM]`:** Tỷ lệ lịch đặt qua hệ thống, số lần trùng lịch/tháng, thời gian từ lúc khách hỏi đến lúc lịch được xác nhận, tỷ lệ khách quay lại.
**Trong phạm vi:** Một chi nhánh tại HCM, chó và mèo, đặt lịch dịch vụ tại tiệm, hồ sơ thú cưng, báo giá, quản lý lịch groomer, cập nhật trạng thái, bán sản phẩm ở mức cơ bản.
**Ngoài phạm vi (phiên bản đầu):** Nhiều chi nhánh, dịch vụ tại nhà, ứng dụng di động riêng, thú cưng khác ngoài chó mèo, vận chuyển đơn hàng, chăm sóc thú y/y tế, đưa đón thú. 

### 2. Nhóm người dùng và quyền hạn
Với tiệm tự vận hành, chủ tiệm thường kiêm lễ tân nên chưa tách vai trò này (bốn vai trò đã đủ cho phiên bản đầu). 
Quy tắc phân quyền bắt buộc: chủ nuôi chỉ thấy dữ liệu của mình; groomer chỉ sửa trạng thái các lịch được giao; chỉ chủ tiệm đổi giá và cấu hình. `[BB]`

| Nhóm | Quyền chính | Nhãn |
| :--- | :--- | :--- |
| **Khách vãng lai** (chưa đăng nhập) | Xem dịch vụ, bảng giá, nội dung hướng dẫn, sản phẩm. | `[BB]` |
| **Chủ nuôi** (đã đăng ký) | Quản lý hồ sơ nhiều thú; đặt/hủy/dời lịch; xem trạng thái, ảnh, ghi chú sau dịch vụ; đánh giá dịch vụ; xem lịch sử; mua sản phẩm. | `[BB]` |
| **Groomer/nhân viên** | Xem lịch của mình; check-in/check-out; cập nhật trạng thái, ảnh, ghi chú; ghi nhận phụ phí; xem đánh giá từ khách hàng. | `[BB]` |
| **Chủ tiệm/quản lý** | Toàn quyền: cấu hình dịch vụ, giá, ca làm, groomer, sản phẩm; duyệt/sửa/hủy lịch; xem báo cáo; quản lý tài khoản nhân viên; xem đánh giá từ khách hàng và rating nhân viên. | `[BB]` |

### 3. Danh sách chức năng
**A. Tài khoản và hồ sơ thú cưng**
| Chức năng | Nhãn | Cơ sở |
| :--- | :--- | :--- |
| Đăng ký/đăng nhập bằng email hoặc SĐT. | `[BB]` | Gắn lịch và lịch sử với một người |
| Hồ sơ thú cưng: loài, giống, tuổi, cân nặng, loại/độ dài lông, tính cách, ghi chú; nhiều thú/tài khoản | `[BB]` | Là dữ liệu đầu vào để tính giá và thời lượng; phục vụ nhóm nuôi từ 2 thú. |
| Đặt lịch không cần tài khoản (chỉ SĐT) | `[XM]` | Giảm rào cản nhưng khó gắn lịch sử; hỏi khách có chịu đăng ký không |

**B. Dịch vụ và giá**
| Chức năng | Nhãn | Cơ sở |
| :--- | :--- | :--- |
| Danh mục dịch vụ, thời lượng, bảng giá theo bậc cân nặng/loại lông | `[BB]` | Giá là điểm yếu số 1 |
| Ước tính giá trước khi đặt từ hồ sơ thú, hiển thị khoảng giá và điều kiện phụ phí | `[BB]` | Giải quyết “giá niêm yết một đằng, hóa đơn một nẻo” |
| Ghi nhận phụ phí phát sinh và in hóa đơn chi tiết từng khoản | `[BB]` | Minh bạch sau dịch vụ |
| Chủ nuôi xác nhận phụ phí phát sinh trong hệ thống trước khi làm | `[SAU]` | Giá trị cao nhưng cần quy trình và thông báo thời gian thực; giai đoạn đầu nhân viên gọi/nhắn xác nhận rồi ghi lại |
| Quy tắc phụ phí cụ thể (lông rối, thú hung dữ, cân nặng vượt bậc) | `[XM]` | Chỉ chủ tiệm biết; thiếu thì công cụ ước giá sai |

**C. Đặt lịch**
| Chức năng | Nhãn | Cơ sở |
| :--- | :--- | :--- |
| Xem khung giờ trống theo ngày và theo groomer | `[BB]` | "Không biết giờ trống đúng groomer" |
| Đặt 1 hoặc nhiều thú trong cùng một lần đặt | `[BB]` | Nhóm khách đích có 2+ thú; hệ thống cộng thời lượng |
| Chặn trùng lịch (khóa slot khi đang đặt) | `[BB]` | Trùng lịch là vấn đề của tiệm |
| Xác nhận lịch tự động khi slot hợp lệ | `[XM]` | Đỡ việc cho tiệm nhưng chủ tiệm có thể muốn duyệt thủ công |
| Hủy/dời lịch theo chính sách | `[BB]` | Phải có chức năng; nội dung chính sách (hạn hủy, phí) |
| Đặt cọc cho dịp lễ/Tết | `[SAU]` | Giảm no-show, nhưng cần cổng thanh toán và chính sách rõ |
| Email xác nhận và nhắc lịch | `[BB]` | Rẻ, ít rủi ro tích hợp |
| Nhắc qua Zalo/SMS | `[SAU]` | Hợp thói quen khách VN nhưng phát sinh chi phí và thủ tục tích hợp |

**D. Vận hành tiệm**
| Chức năng | Nhãn | Cơ sở |
| :--- | :--- | :--- |
| Lịch theo groomer/ngày; ca làm và ngày nghỉ | `[BB]` | Cốt lõi của "xếp lịch thủ công" |
| Check-in: ghi cân nặng/tình trạng lông thực tế, điều chỉnh giá nếu lệch | `[BB]` | Điểm phát sinh phụ phí |
| Cập nhật trạng thái (đã nhận → đang tắm → sấy/cắt → xong → sẵn sàng đón) | `[BB]` | Rẻ mà giảm được nỗi lo; chỉ cần đổi trạng thái |
| Ảnh trước/sau và ghi chú sau dịch vụ | `[BB]` | Trả lời “sau dịch vụ bé thế nào”; chỉ upload ảnh + ô ghi chú |
| Báo cáo cơ bản: số lịch, tỷ lệ lấp đầy theo khung giờ, no-show, doanh thu | `[BB]` | Để cân đối giờ vắng/kín; chưa cần biểu đồ phức tạp |

**E. Hướng dẫn chăm sóc**
| Chức năng | Nhãn | Cơ sở |
| :--- | :--- | :--- |
| Nội dung chu kỳ tắm/cắt tỉa theo loài, giống, loại lông | `[BB]` | Giải quyết không rõ ăn bao nhiêu, bao lâu tắm hoặc cắt tỉa một lần |
| Lượng ăn tham khảo | `[XM]` | Phụ thuộc loại thức ăn, độ tuổi, sức khỏe; sai có thể gây hại. Nếu làm thì ghi "tham khảo" và dẫn nguồn, hoặc bỏ |
| Nhắc lịch grooming kế tiếp theo chu kỳ sau mỗi lịch hoàn thành | `[BB]` | Đơn giản và kéo khách quay lại |
| Ước tính chi phí grooming hàng tháng (số thú × chu kỳ × giá) | `[BB]` | Tái dùng dữ liệu giá; trả lời “tốn bao nhiêu mỗi tháng” |
| Ước tính chi phí thức ăn và vật dụng | `[SAU]` | Cần dữ liệu ngoài phạm vi tiệm |

**F. Bán sản phẩm (phần phụ)**
| Chức năng | Nhãn | Cơ sở |
| :--- | :--- | :--- |
| Danh mục và trang chi tiết sản phẩm | `[XM]` | Có bắt buộc theo yêu cầu "thương mại điện tử" của đề tài không? |
| Đặt hàng, nhận/thanh toán tại tiệm hoặc mua kèm khi đặt lịch | `[XM]` | Tối thiểu hóa vận chuyển và tồn kho |
| Giao hàng, mã giảm giá, quản lý tồn kho đầy đủ | `[SAU]` | Phức tạp, không thuộc lõi |

**G. Thanh toán và quản trị**
| Chức năng | Nhãn | Cơ sở |
| :--- | :--- | :--- |
| Ghi nhận thanh toán tại tiệm (tiền mặt/chuyển khoản/QR) | `[BB]` | Không phụ thuộc bên thứ ba |
| Cổng thanh toán trực tuyến | `[SAU]` | Cần đăng ký merchant, thời gian kiểm thử |
| Quản lý tài khoản, phân quyền, dịch vụ, giá, sản phẩm | `[BB]` | Không có thì mọi thay đổi phải nhờ lập trình viên |

### 4. Quy trình nghiệp vụ chính
**4.1 Tư vấn và báo giá → đặt lịch**
1. Khách tạo hồ sơ thú (hoặc chọn thú đã có) và chọn dịch vụ.
2. Hệ thống hiển thị khoảng giá và điều kiện phụ phí.
3. Khách chọn ngày và khung giờ trống (có thể chọn groomer).
4. Hệ thống tính tổng thời lượng, giữ chỗ và chặn trùng.
5. Lịch được xác nhận tự động hoặc chờ tiệm duyệt.
6. Hệ thống gửi email xác nhận.

**4.2 Ngày dịch vụ**
1. Khách đến, nhân viên check-in và ghi tình trạng của pet thực tế (cân nặng, lông, bệnh nền,…).
2. Nếu lệch khỏi báo giá, nhân viên ghi phụ phí và báo khách xác nhận (ghi lại).
3. Groomer thực hiện và cập nhật trạng thái theo từng bước.
4. Hoàn tất: tải ảnh, ghi chú.
5. Khách thanh toán, hệ thống chốt hóa đơn chi tiết và trả thú.

**4.3 Hủy/dời/trễ giờ/no-show**
1. Khách hủy hoặc dời trong hạn → slot được giải phóng.
2. Quá hạn → áp dụng chính sách phí `[XM]`.
3. Không đến → đánh dấu no-show; nhiều lần thì có thể khóa acc.

**4.4 Sau dịch vụ**
1. Cho phép KH đánh giá chất lượng dịch vụ.
2. Hệ thống tính ngày đề xuất cho lần sau theo chu kỳ.
3. Gửi nhắc trước hạn; khách bấm vào là sang bước đặt lịch.

**4.5 Mua sản phẩm** 
Chọn sản phẩm → đặt → nhận/thanh toán tại tiệm → trừ tồn kho (nếu có).

**4.6 Vận hành định kỳ của chủ tiệm** 
Xem báo cáo lấp đầy → điều chỉnh ca làm hoặc khung giờ mở → giá/ưu đãi giờ vắng.

### 5. Yêu cầu phi chức năng
| Nhóm | Yêu cầu | Nhãn |
| :--- | :--- | :--- |
| **Bảo mật** | HTTPS, băm mật khẩu, phân quyền theo vai trò, chống truy cập dữ liệu người khác | `[BB]` |
| **Dữ liệu cá nhân** | Chỉ thu thập dữ liệu cần thiết (SĐT, thông tin thú), có thông báo mục đích; ảnh thú chỉ hiển thị cho chủ của nó. | `[BB]` |
| **Toàn vẹn đặt lịch** | Hai người không thể đặt cùng một slot (xử lý đồng thời) | `[BB]` |
| **Dùng trên điện thoại** | Giao diện responsive; khách chủ yếu đặt qua điện thoại | `[BB]` |
| **Dễ dùng** | Người mới nuôi dùng được không cần hướng dẫn; đặt lịch tối đa vài bước | `[BB]` |
| **Địa phương hóa** | Tiếng Việt, VND, múi giờ VN | `[BB]` |
| **Hiệu năng** | Trang chính và xem slot phản hồi nhanh ở mức chấp nhận được | `[BB]` |
| **Sao lưu** | Sao lưu dữ liệu định kỳ | `[BB]` |
| **Tính sẵn sàng/mở rộng**| Cam kết uptime cao, mở rộng đa chi nhánh | `[SAU]` |

### 6. Chức năng nên hoàn thành ở phiên bản đầu
| STT | Chức năng |
| :--- | :--- |
| 1 | Tài khoản, phân quyền 4 vai trò |
| 2 | Hồ sơ nhiều thú |
| 3 | Danh mục dịch vụ và bảng giá theo bậc |
| 4 | Ước tính giá trước khi đặt |
| 5 | Đặt lịch theo slot + chặn trùng + nhiều thú |
| 6 | Hủy/dời lịch |
| 7 | Lịch groomer, ca làm |
| 8 | Check-in, phụ phí, hóa đơn chi tiết |
| 9 | Cập nhật trạng thái + ghi chú sau dịch vụ (+ ảnh) |
| 10 | Email xác nhận/nhắc lịch |
| 11 | Nội dung chu kỳ chăm sóc + nhắc lần sau |
| 12 | Đánh giá chất lượng dịch vụ |
| 13 | Báo cáo cơ bản |

### 7. Chức năng nâng cao
- Chủ nuôi xác nhận phụ phí trực tuyến
- Nhắc lịch qua Zalo/SMS
- Cổng thanh toán và đặt cọc dịp lễ
- Gói/combo dịch vụ, thẻ thành viên, tích điểm
- Giá hoặc ưu đãi theo giờ vắng/kín, chỉ nên làm khi có dữ liệu lấp đầy từ báo cáo cơ bản
- Hồ sơ tiêm phòng và nhắc lịch tiêm; tiệm không phải phòng khám thú y nên cần xem có phù hợp không
- Quản lý tồn kho và giao hàng đầy đủ
- Chatbot tư vấn, gợi ý dịch vụ bằng AI; rủi ro đưa ra lời khuyên sai về chăm sóc
- Đa chi nhánh, ứng dụng di động riêng

### 8. Rủi ro và cách giảm thiểu
| Rủi ro | Ảnh hưởng | Giảm thiểu |
| :--- | :--- | :--- |
| **Phạm vi phình to** | Không kịp 7 tuần | Chốt MVP ở mục 6 từ tuần 1; có danh sách cắt giảm sẵn |
| **Chặn trùng phức tạp** | Lỗi lõi | Làm sớm nhất; kiểm thử đặt đồng thời; tách chặn trùng thành module riêng |
| **Thiếu dữ liệu giá thật** | Ước giá sai, mất tin tưởng | Khảo sát giá các dịch vụ; hiển thị khoảng giá, không hiển thị giá cố định |
| **Khách lười đăng ký** | Giảm tỷ lệ đặt | Khảo sát nhanh; cân nhắc đặt lịch chỉ với SĐT |
| **Tranh chấp phụ phí** | Mất khách | Chính sách hiển thị rõ lúc đặt; hóa đơn chi tiết; ghi nhận xác nhận phụ phí |
| **Lộ ảnh/dữ liệu** | Pháp lý, mất uy tín | Phân quyền chặt, HTTPS, thu thập tối thiểu |
| **Nội dung chăm sóc sai** | Có thể hại thú | Chỉ đăng nội dung có nguồn; ghi “tham khảo”; bỏ phần lượng ăn nếu không kiểm chứng |
| **Phụ thuộc bên thứ ba** | Trễ tiến độ | MVP chỉ dùng email; hoãn thanh toán và Zalo |
| **7 thành viên khó phối hợp**| Chậm, lỗi tích hợp | Phân vai rõ, chia module độc lập, họp ngắn hàng tuần, đánh giá năng lực ở tuần 1 |
| **Không có User thật** | Không rõ hiệu quả | Thử nghiệm với 5–10 khách quen; hoặc dùng kịch bản kiểm thử có dữ liệu mô phỏng |

---

Hãy phản biện các yêu cầu trên theo những khía cạnh: 
- Có thực sự giải quyết vấn đề kinh doanh không? Có yêu cầu nào trùng lặp hoặc không cần thiết không? 
- Có chức năng nào vượt quá phạm vi của nhóm không? 
- Có thiếu chức năng cơ bản hoặc quy trình nghiệp vụ nào không? 
- Có rủi ro về dữ liệu, bảo mật hoặc quyền riêng tư không? 
- Có yêu cầu nào chưa đủ rõ để lập trình và kiểm thử không? 

Với mỗi vấn đề, hãy nêu lý do và đề xuất điều chỉnh. 

*Không mặc định rằng phương án của công cụ AI trước là đúng. Không tự ý thay đổi toàn bộ đề tài.*

## 1 Chi tiết các vấn đề AI 2 phản biện

**1.1 Có thực sự giải quyết vấn đề kinh doanh không? Có yêu cầu nào trùng lặp/không cần thiết?**
* **Vấn đề:** Tính năng “Lượng ăn tham khảo” (Mục E)
  * **Lý do:** Khách hàng mục tiêu đến với PawCare chủ yếu để giải quyết vấn đề grooming (tắm, tỉa lông), không phải để khám dinh dưỡng. Việc tư vấn sai lượng ăn có thể gây rủi ro về sức khỏe thú cưng, làm mất uy tín tiệm.
  * **Đề xuất điều chỉnh:** Loại bỏ hoàn toàn. Tập trung vào chu kỳ tắm/cắt tỉa là đủ để giải quyết vấn đề "Không biết chăm đúng" trong phạm vi grooming.
* **Vấn đề:** Tính năng “Bán sản phẩm” (Mục F)
  * **Lý do:** Theo mô tả ban đầu, đây chỉ là phần phụ. Nhưng nếu làm một hệ thống E-commerce bán lẻ đầy đủ (giỏ hàng, thanh toán, quản lý tồn kho độc lập) sẽ làm phân tán nguồn lực khỏi tính năng cốt lõi là đặt lịch.
  * **Đề xuất điều chỉnh:** Đơn giản hóa thành “Mua kèm dịch vụ” (Upsell). Khách chọn lịch tắm, hệ thống gợi ý “Mua thêm sữa tắm/pate mang về”, thanh toán gộp vào hóa đơn dịch vụ. Không làm hệ thống giỏ hàng mua sắm riêng biệt cho phiên bản này.
* **Vấn đề:** Chức năng "Ước tính chi phí grooming hàng tháng" (Mục E)
  * **Lý do:** Không mang lại giá trị thực tế cao lúc đặt lịch, dễ gây rối UI.
  * **Đề xuất điều chỉnh:** Chuyển thành một bài viết blog/landing page tĩnh (bảng biểu tham khảo) thay vì làm công cụ tính toán động phức tạp.

**1.2 Có chức năng nào vượt quá phạm vi của nhóm không? (7 tuần, 7 người)**
* **Vấn đề:** Chặn trùng lịch (Khóa slot realtime) (Mục C)
  * **Lý do:** Xử lý đồng thời (Concurrency) để khóa slot theo thời gian thực (giống rạp chiếu phim) đòi hỏi kỹ thuật cao, rất dễ gây lỗi (bug) hoặc khóa chết (deadlock) database. Trong 7 tuần, điều này là quá sức.
  * **Đề xuất điều chỉnh:** Giảm mức độ phức tạp. Chuyển sang cơ chế “Đặt chỗ (Pending) -> Tiệm xác nhận” hoặc xử lý trùng lịch ở mức Database Constraint cơ bản. Nếu có 2 người đặt cùng lúc, người submit sau sẽ nhận thông báo “Slot vừa được đặt, vui lòng chọn giờ khác”.
* **Vấn đề:** Phân chia 4 vai trò quản trị (Mục 2)
  * **Lý do:** Xây dựng UI/UX và logic phân quyền cho 3 luồng riêng biệt: Khách, Groomer, và Chủ tiệm tốn rất nhiều thời gian. Thực tế tiệm nhỏ thường chủ tiệm kiêm luôn lễ tân và xếp lịch.
  * **Đề xuất điều chỉnh:** Gộp vai trò Groomer và Chủ tiệm/Nhân viên thành 1 vai trò duy nhất là "Staff/Admin" cho phiên bản đầu (MVP). Ai trực máy tính ở quầy thì người đó thao tác cập nhật trạng thái.

**1.3 Có thiếu chức năng cơ bản hoặc quy trình nghiệp vụ nào không?**
* **Vấn đề:** Xử lý khách vãng lai (Walk-in)
  * **Lý do:** Tài liệu hoàn toàn tập trung vào khách đặt trực tuyến. Thực tế tiệm luôn có khách tự dắt chó/mèo đến. Nếu hệ thống không cho phép đưa khách này vào web, slot trống sẽ bị sai lệch so với thực tế, gây trùng lịch.
  * **Đề xuất điều chỉnh:** Bổ sung chức năng "Tạo lịch nhanh tại quầy (POS cơ bản)" dành riêng cho Admin để điền khách vãng lai vào slot trống ngay lập tức.
* **Vấn đề:** Thiếu cơ chế thông báo cho hệ thống nội bộ của tiệm
  * **Lý do:** Tài liệu có đề cập "Email xác nhận gửi cho khách", nhưng khi có booking mới, nhân viên/chủ tiệm biết bằng cách nào để chuẩn bị?
  * **Đề xuất điều chỉnh:** Bổ sung chức năng hiển thị Notification (chuông báo) hoặc tự động làm mới (auto-refresh) trang quản lý lịch của tiệm, hoặc gửi email thông báo về email của tiệm.

**1.4 Có rủi ro về dữ liệu, bảo mật hoặc quyền riêng tư không?**
* **Vấn đề:** Lưu trữ “Ảnh trước/sau dịch vụ” (Mục D)
  * **Lý do:** File ảnh gốc rất nặng. Nếu không kiểm soát, server của sinh viên (thường dùng gói free/rẻ) sẽ sập hoặc hết băng thông chỉ sau vài ngày test.
  * **Đề xuất điều chỉnh:** Bắt buộc thêm yêu cầu: Giới hạn kích thước file upload (VD: tối đa 2MB/ảnh) và chỉ lưu trữ ảnh tối đa 30 ngày, sau đó tự động xóa để tiết kiệm tài nguyên.
* **Vấn đề:** Quyền riêng tư của ảnh thú cưng
  * **Lý do:** Chủ nuôi (đặc biệt các giống chó/mèo đắt tiền) rất nhạy cảm với việc hình ảnh thú cưng của mình bị người khác xem hoặc lấy cắp.
  * **Đề xuất điều chỉnh:** Đảm bảo logic code kiểm tra quyền (Authorization): Chỉ User ID sở hữu thú cưng hoặc Admin mới gọi được API để xem URL hình ảnh đó.

**1.5 Có yêu cầu nào chưa đủ rõ để lập trình và kiểm thử không?**
* **Vấn đề:** Yêu cầu “Hủy/dời lịch theo chính sách” (Mục C)
  * **Lý do:** Từ "chính sách" là từ ngữ kinh doanh, Lập trình viên không thể code và Tester không thể viết test-case từ chữ này.
  * **Đề xuất điều chỉnh:** Lượng hóa rõ ràng ngay trong yêu cầu. Ví dụ: "Khách chỉ được phép ấn nút Hủy/Dời lịch trên web trước giờ hẹn tối thiểu 12 tiếng. Dưới 12 tiếng nút này bị mờ (disabled), khách phải gọi hotline".
* **Vấn đề:** "Ước tính giá trước khi đặt... hiển thị khoảng giá" (Mục B)
  * **Lý do:** Khoảng giá tính theo công thức nào? Việc tính toán động dựa vào 3 biến số (Cân nặng, Độ dài lông, Tình trạng rối) rất dễ sinh lỗi logic nếu không có ma trận (matrix) cụ thể.
  * **Đề xuất điều chỉnh:** Cần nhóm Business Analyst (hoặc thành viên phụ trách) cung cấp bảng Mapping giá cố định cho Dev. Ví dụ: Base price = Cân nặng. Phụ phí lông dài = +50k. Thay vì hiển thị "khoảng giá ước tính", hãy hiển thị "Giá cơ bản: X VND. Phụ phí thực tế sẽ xác nhận khi check-in".
* **Vấn đề:** "Cập nhật trạng thái... giảm nỗi lo" (Mục D)
  * **Lý do:** Việc này hoạt động ra sao ở phía người dùng? Người dùng phải F5 (tải lại trang) liên tục để chờ trạng thái đổi từ "Đang tắm" sang "Đã sấy"?
  * **Đề xuất điều chỉnh:** Làm rõ hành vi: Khách vào trang "Lịch sử của tôi" để xem dòng thời gian (Timeline). Không yêu cầu làm WebSockets (Realtime) để tiết kiệm thời gian, chỉ cần khách reload trang là thấy trạng thái mới.

> **Tiểu kết:** Danh sách AI 1 đề xuất khá đầy đủ về mặt kinh doanh nhưng đang hơi phình to về mặt kỹ thuật đối với một dự án học phần 7 tuần. Nhóm nên mạnh tay cắt bỏ các tính năng tư vấn râu ria, gộp role quản trị, và lượng hóa bằng số liệu cụ thể (giá, giờ hủy lịch) để Dev có thể bắt tay vào làm ngay.

---

## 2 Bảng Tổng hợp Đề xuất, Phản biện và Quyết định của nhóm

| Nội dung / Tính năng | AI thứ nhất đề xuất | AI thứ hai phản biện | Quyết định của nhóm |
| :--- | :--- | :--- | :--- |
| **Lượng ăn tham khảo** | Có | Không giải quyết vấn đề cốt lõi, có thể gây rủi ro sức khỏe thú cưng và mất uy tín. Đề xuất loại bỏ. | Loại bỏ hoàn toàn |
| **Bán sản phẩm** | Có | Việc làm hệ thống E-commerce đầy đủ sẽ gây phân tán nguồn lực. Đề xuất đơn giản hóa thành chức năng “Mua kèm dịch vụ” (Upsell) gộp vào hóa đơn. | Giữ lại nhưng thu hẹp thành chức năng “Mua kèm dịch vụ” (Upsell) |
| **Ước tính chi phí grooming hàng tháng** | Có | Không mang lại giá trị cao lúc đặt lịch, dễ gây rối UI. Đề xuất chuyển thành bảng biểu tham khảo tĩnh. | Giữ. Nếu không kịp triển khai, cân nhắc đổi thành trang nội dung/bảng biểu tĩnh vì đây là chức năng thêm. |
| **Chặn trùng lịch (Khóa slot realtime)** | Có | Đòi hỏi kỹ thuật cao, dễ sinh lỗi hoặc deadlock trong 7 tuần. Đề xuất đổi sang “Đặt chỗ -> Tiệm xác nhận”. | Giữ |
| **Phân chia vai trò quản trị** | Có (Khách vãng lai, Chủ nuôi, Groomer, Chủ tiệm) | Tốn nhiều thời gian thiết kế logic và UI riêng. Đề xuất gộp vai trò Groomer và Chủ tiệm thành một role “Staff/Admin”. | Gộp thành 3 vai trò: Khách vãng lai, Khách hàng, Admin như AI 2 đề xuất |
| **Xử lý khách vãng lai (Walk-in)** | Không có (chỉ tập trung khách online) | Thiếu sót này sẽ gây sai lệch dữ liệu slot trống thực tế. Đề xuất bổ sung “Tạo lịch nhanh tại quầy (POS)”. | Bổ sung chức năng “Tạo lịch nhanh tại quầy” cho Admin |
| **Cơ chế thông báo nội bộ cho tiệm** | Chỉ gửi email xác nhận cho khách | Nhân viên không biết có lịch mới. Đề xuất thêm Notification hoặc tự động làm mới trang quản lý. | Bổ sung Notification/Email thông báo cho hệ thống quản trị |
| **Lưu trữ ảnh trước/sau dịch vụ** | Có | Ảnh nặng dễ làm quá tải server sinh viên. Đề xuất giới hạn kích thước (tối đa 2MB) và tự động xóa sau 30 ngày. | Áp dụng giới hạn dung lượng upload 2MB và thời gian lưu 30 ngày |
| **Quyền riêng tư ảnh thú cưng** | Có đề cập chung chung | Chủ nuôi nhạy cảm. Cần đảm bảo logic phân quyền (Authorization) để chỉ chủ thú cưng và Admin mới xem được URL ảnh. | Bổ sung logic phân quyền bắt buộc cho API lấy ảnh |
| **Hủy/dời lịch theo chính sách** | Có | Từ “chính sách” quá chung chung, không thể code và test. Đề xuất lượng hóa rõ ràng bằng số (ví dụ: trước 12 tiếng). | Lượng hóa cụ thể (VD: chỉ cho phép thao tác trước 12 tiếng) |
| **Ước tính hiển thị khoảng giá** | Có | Dễ sinh lỗi logic do nhiều biến số. Đề xuất cung cấp bảng giá cố định thay cho khoảng giá động. | Hiển thị “Giá cơ bản” và ghi chú các khoản phụ phí sẽ xác nhận tại tiệm |
| **Cập nhật trạng thái trực tuyến** | Có | Cần làm rõ hành vi người dùng (không nên dùng WebSockets). Đề xuất xây dựng Timeline và tải lại trang thủ công. | Làm giao diện Timeline, cập nhật bằng cách tải lại trang thủ công |

### Người kiểm tra

Nguyễn Thanh Hà

*Ghi chú:* Prompt ghi thời gian thực hiện 7 tuần theo thời điểm hỏi AI. Kế hoạch thực tế là 15/10–15/12/2026 (xem PROJECT_PLAN.md).
---

# BUỔI 2

### Nhật ký của Đoàn Thị Thu Ngọc

#### B2-TN-01 – Lập kế hoạch triển khai giao diện

- **Công cụ:** Claude
- **Bước đề bài:** Bước 1 (Mục 2)
- **Mục đích:** Phân loại yêu cầu, xác định nội dung 4 trang, đề xuất phân công, liệt kê rủi ro tích hợp.

**Prompt (nguyên văn):**

````text
Nhóm tôi đang thực hiện dự án website thương mại điện tử trong môn Phát triển ứng dụng thương mại điện tử (Buổi 2: HTML5 & CSS3).

Ở Buổi 1, nhóm đã hoàn thành:
- Chủ đề cửa hàng: PawCare, tiệm spa và grooming thú cưng tại TP.HCM. Dịch vụ đặt lịch là chính, bán thức ăn và phụ kiện là phụ.
- Đối tượng khách hàng: chủ nuôi chó mèo tại TP.HCM, chủ yếu dưới 45 tuổi, mới nuôi hoặc ít kinh nghiệm.
- Website tham khảo: Pet Mart, Dog Paradise, Groomit.
- Các yêu cầu đã xác định (F01–F15): [dán danh sách F01–F15 tại đây]
- Bản phác thảo giao diện (wireframe của Thanh Hà): [mô tả bố cục từng trang hoặc đính kèm ảnh]
- Thành viên và vai trò dự kiến: Thu Ngọc (nhóm trưởng), Thanh Hà (UI/UX), Hồng Hạnh (frontend), Bảo Ngọc (backend), Thành Đạt (backend), Huỳnh Giao (admin/dashboard), Bảo Nghi (đăng nhập, kiểm thử).
- Thời hạn nộp Buổi 2: [ngày]

Hãy giúp nhóm lập kế hoạch triển khai giao diện ở Buổi 2.

Yêu cầu:
1. Xác định nội dung cần xây dựng cho ít nhất 4 trang HTML.
2. Xác định các thành phần giao diện dùng chung.
3. Đề xuất cách tổ chức CSS và hình ảnh.
4. Chia công việc thành các nhiệm vụ nhỏ.
5. Đề xuất thứ tự thực hiện và tiêu chí hoàn thành.
6. Xác định các vấn đề có thể xảy ra khi tích hợp mã nguồn.

Ràng buộc từ đề bài:
- Chưa viết mã HTML/CSS.
- Không đề xuất backend, cơ sở dữ liệu hoặc thanh toán trực tuyến.
- Kế hoạch phải kế thừa kết quả Buổi 1 và phù hợp với sinh viên mới học HTML5, CSS3.

Lưu ý riêng cho nhóm:
- Buổi 2 chỉ làm giao diện tĩnh, không dùng JavaScript. Với các yêu cầu F01–F15 cần JS/backend (đặt lịch theo giờ trống, tài khoản khách hàng, giỏ hàng...), hãy lập bảng phân loại: yêu cầu nào thể hiện được bằng giao diện tĩnh (ví dụ form đặt lịch hoặc trang đăng nhập chỉ để minh họa), yêu cầu nào hoãn lại cho buổi sau. Không tự bổ sung chức năng ngoài phạm vi.
- Với 4 trang bắt buộc, hãy đề xuất cách áp dụng cho PawCare: trang Danh sách sản phẩm hiển thị dịch vụ và sản phẩm như thế nào, trang Chi tiết sản phẩm dùng cho dịch vụ hay sản phẩm nào (kèm lý do). Nhớ có tối thiểu 8 mục trên trang danh sách.
- Vai trò backend, admin và đăng nhập chưa có việc đúng chuyên môn ở Buổi 2. Hãy chia lại công việc theo HTML/CSS, gồm cả việc quản lý GitHub (nhánh riêng, pull request, xử lý xung đột) và kiểm thử. Mỗi thành viên phải phụ trách một phần mã mà bạn ấy có thể giải thích được.
- Giữ cấu trúc thư mục tham khảo của đề: index.html, products.html, product-detail.html, about.html, css/style.css, images/, docs/ui-design.md, README.md.

Định dạng đầu ra (dùng tiếng Việt, ngắn gọn):
1. Bảng nội dung 4 trang (trang | nội dung chính | thành phần dùng chung | người phụ trách).
2. Bảng phân loại yêu cầu F01–F15 (làm ở Buổi 2 / hoãn / lý do).
3. Bảng phân công nhiệm vụ (nhiệm vụ | người làm | thứ tự | tiêu chí hoàn thành).
4. Danh sách rủi ro khi tích hợp mã và cách phòng tránh.
Nếu thiếu thông tin để làm tốt, hãy ghi rõ giả định bạn đã dùng hoặc hỏi tôi tối đa 3 câu trước khi làm.
````

#### B2-TN-02 – Tạo bộ wireframe bằng HTML5 và CSS3

- **Công cụ:** Claude
- **Bước đề bài:** Bước 1 (Mục 2)
- **Mục đích:** Tạo bộ wireframe 4 trang và một tệp CSS dùng chung để cả nhóm thống nhất bố cục.

**Prompt (nguyên văn):**

````text
VAI TRÒ
Bạn là lập trình viên frontend và UI/UX, đang hướng dẫn một nhóm sinh viên MỚI HỌC HTML5 và CSS3. Hãy viết mã nguồn dễ đọc, có chú thích tiếng Việt, đặt tên rõ ràng. Mỗi dòng mã quan trọng phải có thể giải thích được cho người mới.

BỐI CẢNH
Nhóm đang làm website thương mại điện tử tên PawCare: tiệm spa và grooming thú cưng tại TP.HCM, một chi nhánh. Đặt lịch dịch vụ là chức năng chính, bán thức ăn và phụ kiện là phần phụ. Khách chính là chủ nuôi chó mèo tại TP.HCM, mới nuôi hoặc ít kinh nghiệm, đặt lịch qua tin nhắn hoặc hotline. Bài tập Buổi 2 của môn "Phát triển ứng dụng WEB/TMĐT" yêu cầu 4 trang HTML. Giai đoạn này nhóm cần WIREFRAME BẰNG MÃ (độ chi tiết thấp, chưa phải thiết kế hoàn chỉnh) để cả nhóm thống nhất bố cục trước khi làm giao diện thật.

SẢN PHẨM CẦN TẠO
Bộ file wireframe chạy được khi mở trực tiếp bằng trình duyệt, không cần máy chủ:
wireframe/
  index.html            (Trang chủ)
  products.html         (Danh sách dịch vụ và sản phẩm)
  product-detail.html   (Chi tiết: lấy dịch vụ "Tắm sấy" làm ví dụ)
  about.html            (Giới thiệu cửa hàng)
  css/style.css         (một file CSS dùng chung cho cả 4 trang)
  README.md             (cách mở, cấu trúc, quy ước đặt tên)

RÀNG BUỘC KỸ THUẬT (bắt buộc)
- Chỉ HTML5 và CSS3. KHÔNG JavaScript. KHÔNG Bootstrap, Tailwind hay thư viện CSS nào.
- Dùng thẻ semantic: header, nav, main, section, article, footer. Mỗi trang có đúng một h1, thứ tự h2/h3 hợp lý.
- Bố cục bằng Flexbox hoặc CSS Grid. Không định vị thủ công bằng position:absolute để xếp bố cục.
- Responsive tại 3 kích thước: 1366px (máy tính), 768px (máy tính bảng), 390px (điện thoại). Dùng media query. Không tràn ngang ở cả ba kích thước. Không dùng hamburger JavaScript: ở điện thoại menu xếp gọn bằng flex-wrap hoặc xếp dọc.
- Wireframe TRẮNG ĐEN XÁM: chỉ dùng thang xám. Chỗ đặt ảnh là khung xám có nhãn như "Ảnh dịch vụ", "Banner". Khai báo màu bằng biến CSS ở :root (ví dụ --color-bg, --color-surface, --color-text, --color-muted, --color-primary, --color-accent, --color-border) và gán giá trị xám, để sau này nhóm chỉ thay giá trị biến là đổi bảng màu.
- Font hệ thống (system-ui, sans-serif). Khoảng cách dùng bội của 8px.
- Hover và focus-visible rõ ràng cho mọi liên kết và nút (viền đậm hơn, không làm xê dịch bố cục). Tương phản chữ/nền đạt tối thiểu 4,5:1.
- Đường dẫn tương đối. Tên file và class CSS viết thường, nối bằng dấu gạch ngang (ví dụ product-card). Không dùng style="" trong HTML.
- Thẻ html có lang="vi". Mọi ảnh thật (nếu có) phải có alt; khung ảnh giả dùng div có aria-label.
- Các nút "Đặt lịch", "Thêm vào giỏ", ô tìm kiếm chỉ là GIAO DIỆN, chưa có chức năng. Không viết form gửi dữ liệu, không backend.

THÀNH PHẦN DÙNG CHUNG (sao chép y hệt ở 4 trang)
- Header: logo chữ "PawCare" (khung xám giữ chỗ logo), menu 3 liên kết đúng đường dẫn: Trang chủ (index.html), Dịch vụ & Sản phẩm (products.html), Giới thiệu (about.html), ô tìm kiếm (giao diện), nút "Đặt lịch" dẫn tới products.html, biểu tượng giỏ hàng (khung giữ chỗ). Trang hiện tại có trạng thái "đang chọn" (aria-current="page").
- Footer: tên cửa hàng, 3 cột (Liên kết nhanh, Liên hệ, Giờ mở cửa), dòng bản quyền. Giờ mở cửa: 8:00–19:00. Địa chỉ, hotline, email: để placeholder "[địa chỉ]", "[hotline]", "[email]". Không bịa thông tin.

NỘI DUNG TỪNG TRANG
1) index.html
- Banner: tiêu đề, một câu mô tả ngắn, nút "Đặt lịch ngay" (dẫn products.html), khung ảnh lớn bên phải trên máy tính, xếp dọc ở điện thoại.
- Khu "Dịch vụ nổi bật": 4 thẻ (Tắm sấy, Cắt tỉa tạo kiểu, Vệ sinh tai, Cắt móng), mỗi thẻ có khung ảnh, tên, dòng "Giá từ [giá]", liên kết "Xem chi tiết".
- Khu "Sản phẩm nổi bật": 4 thẻ sản phẩm, cùng cấu trúc thẻ.
- Khu "Vì sao chọn PawCare": 3 ô, nội dung placeholder "[Điểm nổi bật 1/2/3]".
- Liên kết sang products.html và about.html.
2) products.html
- Tiêu đề trang và một dòng mô tả.
- Phần "Dịch vụ" gồm 7 thẻ: Tắm sấy; Cắt tỉa tạo kiểu; Vệ sinh tai; Cắt móng; Combo Tắm sấy + Vệ sinh tai + Cắt móng; Combo Tắm sấy + Cắt tỉa; Trọn gói. ⚠ (tên combo chờ nhóm chốt)
- Phần "Sản phẩm bán kèm" gồm 8 thẻ: thức ăn hạt cho chó; thức ăn hạt cho mèo; pate cho mèo; snack thưởng cho chó; đồ gặm cho chó; vòng cổ và dây dắt; bát ăn; lược chải lông. ⚠
- Mỗi thẻ: khung ảnh, tên, giá "[giá]", nút/liên kết "Xem chi tiết" dẫn product-detail.html.
- Lưới: 4 cột ở 1366px, 2 cột ở 768px, 1 cột ở 390px. Các thẻ cao đều nhau kể cả khi tên dài khác nhau.
3) product-detail.html (dịch vụ "Tắm sấy")
- Đường dẫn "Quay lại danh sách" (products.html).
- Bên trái: khung ảnh chính và 3 khung ảnh nhỏ. Bên phải: tên, giá "Giá từ [giá]", mô tả ngắn "[mô tả]".
- Thuộc tính: Áp dụng cho (chó, mèo), Thời lượng ước tính "[thời lượng]", Hình thức (tại tiệm).
- Bảng giá mẫu: hàng là mốc cân nặng ("Dưới 5 kg", "5–10 kg", "10–20 kg", "Trên 20 kg"), cột là độ dài lông ("Lông ngắn", "Lông dài"), ô là "[giá]".
- Nút "Đặt lịch" (to, dễ bấm). Ở điện thoại ảnh nằm trên, thông tin nằm dưới.
- Dưới cùng: khu "Dịch vụ/sản phẩm liên quan" gồm 3 thẻ.
4) about.html
- Giới thiệu PawCare (2 đoạn placeholder), ảnh minh họa (khung xám), 3 giá trị (placeholder), khu thông tin liên hệ (placeholder như footer), liên kết "Đặt lịch" dẫn products.html. Các đoạn được chia thành các section có tiêu đề, không đặt trong một đoạn dài.

CHÚ THÍCH TRONG WIREFRAME
Ở đầu mỗi trang thêm một khối chú thích ngắn (thẻ details đóng sẵn, nhãn "Ghi chú wireframe") nêu mục đích trang, các thành phần chính và hành vi dự kiến trên máy tính / máy tính bảng / điện thoại. Không dùng JavaScript.

CÁCH TRẢ LỜI
1. Trước tiên mô tả ngắn cấu trúc và lý do chọn Grid hay Flexbox cho từng khu vực.
2. In đầy đủ nội dung của TỪNG file, mỗi file trong một khối mã riêng có tên file ở trên.
3. Cuối cùng cho bảng tự kiểm tra: ở mỗi mục dưới đây ghi Đã đáp ứng / Chưa đáp ứng và chỉ rõ chỗ trong mã: đủ 4 trang; liên kết giữa các trang đúng; một file CSS dùng chung; không JavaScript và không framework; Grid/Flexbox; 3 mốc responsive; hover và focus-visible; thẻ semantic; không style trong HTML; không bịa thông tin kinh doanh.
4. Nêu rõ các giả định bạn đã đặt ra ở những chỗ đề không nói.
5. KHÔNG khẳng định đã chạy thử trên trình duyệt hay đã sửa lỗi thành công, vì bạn không có trình duyệt. Chỉ ghi "cần kiểm tra bằng DevTools ở 1366/768/390".
6. Không thêm trang, chức năng, màu sắc hay thông tin ngoài yêu cầu. Nếu thiếu thông tin thì dùng placeholder dạng "[...]" và liệt kê danh sách placeholder ở cuối.
````

#### B2-TN-03 – Kiểm tra cấu trúc dự án

- **Công cụ:** Claude
- **Bước đề bài:** Bước 2 (Mục 3)
- **Mục đích:** Kiểm tra cấu trúc thư mục hiện tại, đề xuất cách tổ chức, quy ước đặt tên và lỗi tích hợp.

**Prompt (nguyên văn):**

````text
Nhóm tôi đang phát triển website thương mại điện tử từ dự án Buổi 1.

Cấu trúc thư mục hiện tại:
[.gitignore, AGENTS.md, AI_USAGE_LOG.md, PROJECT_PLAN.md, README.md, REQUIREMENTS.md, docs/business-workflow.md, docs/competitor analytics.md]

Nhóm dự kiến có các trang:
index.html, products.html, product-detail.html, about.html.

Hãy giúp nhóm:
1. Kiểm tra cấu trúc thư mục hiện tại.
2. Đề xuất cách tổ chức file HTML, CSS và hình ảnh.
3. Xác định các thành phần giao diện nên dùng chung.
4. Đề xuất quy ước đặt tên file và class CSS.
5. Hướng dẫn cách liên kết CSS và hình ảnh bằng đường dẫn tương đối.
6. Chỉ ra các lỗi có thể xảy ra khi tích hợp mã nguồn từ nhiều thành viên.

Không tạo lại toàn bộ dự án.
Không sử dụng framework CSS.
Giải thích rõ lý do của từng đề xuất.
````

#### B2-TN-04 – Hoàn thiện trang chi tiết sản phẩm (product-detail.html)

- **Công cụ:** Claude
- **Bước đề bài:** Bước 6 (Mục 7), Phần A
- **Mục đích:** Hoàn thiện trang chi tiết dịch vụ Tắm sấy: tìm giá tham khảo của đối thủ, thay đường dẫn ảnh, bổ sung nội dung hữu ích và chỉnh CSS để ảnh vừa khung. Bản tự kiểm tra của người phụ trách ghi ở cuối mục.

**Prompt:**

````text
VAI TRÒ
Bạn là lập trình viên frontend và UI/UX, đang hướng dẫn nhóm sinh viên mới học HTML5 và CSS3. Mã phải dễ đọc, có chú thích tiếng Việt, giải thích được cho người mới.

BỐI CẢNH
Nhóm làm website PawCare: tiệm spa và grooming chó mèo tại TP.HCM, một chi nhánh. Tôi phụ trách trang product-detail.html (dịch vụ "Tắm sấy"). Đính kèm là HTML và CSS hiện tại của dự án.

NHIỆM VỤ
Rà soát và cải thiện trang chi tiết theo các yêu cầu:
1. Bố trí rõ ràng giữa khu ảnh và khu thông tin.
2. Có đủ: hình ảnh sản phẩm, tên và giá bán, mô tả, thuộc tính phù hợp, nút mua hàng dạng giao diện, liên kết quay lại danh sách.
3. Nút "Đặt lịch" dễ nhận biết.
4. Bố cục phù hợp màn hình lớn và nhỏ (1366, 768, 390 px).
5. Dùng Grid hoặc Flexbox đúng chỗ, giải thích lý do chọn.
6. Thống nhất với trang chủ (màu, font, nút, thẻ trong css/style.css).

RÀNG BUỘC
- Chỉ HTML5 và CSS3. Không JavaScript, backend, thanh toán thật, framework CSS.
- Không đổi phần header, footer và các lớp CSS dùng chung của trang khác.
- Không tự bịa thông tin kinh doanh. Dữ liệu không có thì để "[...]".
- Giữ nguyên quyết định nhóm: giữ 3 ảnh nhỏ (thumb), không thêm breadcrumb.

CÁCH TRẢ LỜI
1. Liệt kê ngắn các vấn đề bạn thấy trong mã hiện tại.
2. Với mỗi chỉnh sửa: ghi số dòng, đoạn cũ, đoạn mới, và giải thích thuộc tính CSS quan trọng.
3. Chỉ cung cấp phần cần bổ sung hoặc sửa, không in lại cả tệp.
4. Cuối cùng cho bảng tự kiểm tra từng yêu cầu: Đã đáp ứng / Chưa đáp ứng, chỉ rõ chỗ trong mã.
5. Không khẳng định đã chạy thử trình duyệt; ghi "cần kiểm tra bằng DevTools ở 1366/768/390".
````

*Đính kèm khi gửi: product-detail.html và css/style.css hiện tại của dự án.*

**Kết quả và cách xử lý:**

- Giá: giữ giá từng dòng do nhóm tự đặt trong khoảng đó.
- Nội dung thêm: quy trình, lưu ý, câu hỏi thường gặp, thẻ liên quan; loại bỏ đề xuất breadcrumb; giữ 3 ảnh nhỏ theo quyết định của nhóm.
- CSS: bản đầu dùng chế độ cắt ảnh nên ảnh mất phần rìa, đã yêu cầu sửa thành hiển thị trọn ảnh; bỏ đoạn trùng với style.css.
- Kiểm tra: tự dán mã vào tệp, xem bằng Live Preview rồi commit lên nhánh riêng.

### Nhật ký của Nguyễn Thanh Hà
#### B2-TH-01 – Thiết kế hệ thống nhận diện UI & Viết tài liệu docs/ui-design.md

- **Công cụ:** Gemini
- **Bước đề bài:** Buổi 2 – Bước 2 (Mục 3.1) & Bước 3 (Mục 4.1).
- **Mục đích:** Xây dựng và thống nhất hệ thống thiết kế UI (Design System) cho website PawCare, bao gồm bảng màu, kiểu chữ Nunito, hệ thống khoảng cách 8-point, các mốc kiểm thử responsive (1366px, 768px, 390px), quy ước nút bấm, thẻ và đặt tên class; kiểm tra độ tương phản qua WebAIM Contrast Checker và xây dựng tài liệu `docs/ui-design.md`.

**Prompt:**

```text
VAI TRÒ
Bạn là chuyên gia UI/UX và thiết kế hệ thống (Design System) cho ứng dụng web thương mại điện tử.

BỐI CẢNH
Nhóm đang phát triển giao diện website PawCare: tiệm spa, grooming và đồ dùng chó mèo dành cho Gen Z và người đi làm trẻ (22–35 tuổi) tại TP.HCM. Website gồm 4 trang HTML5/CSS3 (index.html, products.html, product-detail.html, about.html). Tôi phụ trách xây dựng tài liệu thiết kế UI (docs/ui-design.md) và thiết kế bộ Logo dự án.

NHIỆM VỤ
Hãy đề xuất hệ thống thiết kế UI toàn diện cho dự án PawCare bao gồm:
1. Bảng màu (7 màu): Màu chính (Primary), Hover, Nhấn (Accent), Nền Web, Nền Card, Text chính, Text phụ.
2. Kiểu chữ (Typography): Chọn 1 phông chữ duy nhất hỗ trợ tiếng Việt tốt (bo tròn nhẹ, thân thiện với chủ nuôi thú cưng), quy định cỡ chữ và trọng lượng (weight) cho H1, H2, H3, Body, Small.
3. Khoảng cách (Spacing): Bội số của 8px (4px, 8px, 16px, 24px, 32px, 48px).
4. Mốc Responsive Breakpoints: 1366px (Desktop), 768px (Tablet), 390px (Mobile).
5. Thành phần dùng chung: Nút bấm (Button Primary/Secondary), Thẻ (Card), Header, Footer.
6. Quy ước đặt tên Class & Tệp: Viết theo kiểu kebab-case, quy ước đặt tên file hình ảnh.

RÀNG BUỘC
- Đảm bảo độ tương phản giữa chữ và nền đạt tiêu chuẩn WCAG AA (tối thiểu 4.5:1 cho chữ thường qua WebAIM Contrast Checker).
- Không sử dụng CSS framework (Bootstrap/Tailwind) hay JavaScript.
- Xuất kết quả dưới dạng cấu trúc Markdown chuẩn để dán trực tiếp vào docs/ui-design.md.

CÁCH TRẢ LỜI
1. Liệt kê bảng màu kèm mã HEX và kết quả kiểm tra tương phản WebAIM.
2. Cung cấp bảng quy định Typography và Spacing.
3. Cung cấp trọn vẹn nội dung file docs/ui-design.md bằng định dạng Markdown.
````
**Kết quả và cách xử lý:**
- Bảng màu & Typography: Thống nhất sử dụng phông chữ Nunito và bộ 7 mã màu: Màu chính Xanh ngọc (#00A896), Hover (#028090), Nhấn Cam (#f78c57), Nền Web (#F8F9FA), Nền Card (#FFFFFF), Text chính (#212529), Text phụ (#6C757D).
- Kiểm tra tương phản (Accessibility): Khi kiểm tra thử nghiệm cặp chữ Trắng trên nền Xanh ngọc (#00A896) qua WebAIM Contrast Checker, hệ thống báo Fail với tỉ lệ tương phản 2.98:1 (chưa đạt chuẩn WCAG AA). Đã điều chỉnh lại quy tắc nút bấm: Nút chính (.btn-primary) dùng màu nền Cam Nhấn (#f78c57) chữ #212529 hoặc nền Xanh ngọc đậm (#028090) chữ Trắng để đạt tỉ lệ tương phản chuẩn.   
- Khắc phục liên kết ảnh Logo: File ui-design.md nằm trong thư mục docs/ còn tệp ảnh logo nằm trong thư mục images/ ở cấp thư mục gốc. Đã điều chỉnh đường dẫn tương đối từ ./assets/ thành ../images/logo-icon.png để hiển thị đúng ảnh.   
- Xử lý phản hồi trên GitHub Pull Request: Khi nhận review trên GitHub PR về lỗi lặp đoạn văn bản trong mục "Quy ước viết code giao diện", đã tiến hành xóa phần thừa trong file, thực hiện git commit, git push cập nhật nhánh riêng và ấn chọn "Resolve conversation".   
- Kiểm tra: Dán mã Markdown vào tệp docs/ui-design.md, kiểm tra hiển thị qua Markdown Preview VS Code rồi commit lên nhánh riêng.
- Bảng màu trên phản ánh phương án thiết kế ban đầu tại Buổi 2. Trong các giai đoạn tiếp theo, nhóm tiếp tục điều chỉnh hệ thống màu sắc để cải thiện độ tương phản và đồng bộ giao diện. Bảng màu chính thức được cập nhật tại `docs/ui-design.md`.
#### B3-TH-01 – Xây dựng bộ hàm tính giá dịch vụ biến đổi (price-calculator.js)

- **Công cụ:** Gemini
- **Bước đề bài:** Giai đoạn 4 – Máy tính giá theo cân nặng, độ dài lông và đưa vào giỏ
- **Mục đích:** Viết 3 hàm thuần logic (`isPricedService`, `getBasePrice`, `calculatePrice`) để tự động tính phụ thu theo mốc cân nặng, độ dài lông và loại thú cưng (Mèo) mà không can thiệp trực tiếp vào giao diện hay localStorage.

**Prompt:**

```text
VAI TRÒ: Lập trình viên JavaScript logic cho website thương mại điện tử.
BỐI CẢNH: Dự án PawCare (dịch vụ spa thú cưng). Tôi phụ trách file frontend/js/services/price-calculator.js.
NHIỆM VỤ: Viết 3 hàm:
1. isPricedService(product): trả về true cho các dịch vụ giá từ (id 1, 2, 5, 6, 7).
2. getBasePrice(product): trả về giá gốc.
3. calculatePrice(product, options): tính giá tạm tính = giá gốc + phụ thu cân nặng (<5kg, 5-10kg, 10-20kg, >20kg) + phụ thu lông (short/long) + phụ thu Mèo (+50.000đ).
RÀNG BUỘC: Không đụng DOM/giao diện, không đụng localStorage, gán 3 hàm vào window, dịch vụ cố định trả về giá gốc.
```

**Kết quả và cách xử lý:**

- AI hỗ trợ đề xuất cấu trúc ba hàm `isPricedService`, `getBasePrice` và `calculatePrice` phục vụ tính giá dịch vụ trên bản frontend.
- Phương án triển khai tách logic tính giá khỏi giao diện và localStorage để thuận tiện tích hợp với các thành phần khác.
- Nội dung thuộc giai đoạn frontend thử nghiệm, trước khi dự án chuyển sang ASP.NET Core MVC.

#### B4-TH-01 – Phân tích yêu cầu và triển khai hiệu ứng giao diện (Issue #112)

Công cụ: ChatGPT.

Bước đề bài: Hoàn thiện hiệu ứng giao diện, responsive và trang trí (Issue #112); chuẩn bị nội dung báo cáo mục 3.12.

Mục đích: Phân tích yêu cầu công việc, xác định các hiệu ứng phù hợp với website PawCare và xây dựng phương án triển khai không ảnh hưởng đến logic nghiệp vụ.

Prompt (tóm lược nội dung yêu cầu, không phải nguyên văn):

Dựa trên yêu cầu Issue #112, tài liệu thiết kế giao diện docs/ui-design.md và cấu trúc mã nguồn hiện tại của PawCare, hướng dẫn chi tiết từng bước triển khai các công việc được giao.

Yêu cầu:

Triển khai tối thiểu ba hiệu ứng có mục đích UX rõ ràng.

Tuân thủ bảng màu, kiểu chữ và phong cách thiết kế đã được nhóm thống nhất.

Đảm bảo giao diện responsive tại các kích thước 1366px, 768px và 390px.

Hỗ trợ prefers-reduced-motion.

Chỉ thay đổi các thành phần liên quan đến giao diện, không can thiệp vào Controller, Service hoặc logic nghiệp vụ.

Hướng dẫn từng bước thực hiện và kiểm tra kết quả trên Visual Studio Code và trình duyệt.

Kết quả & kiểm tra:

AI đề xuất và hỗ trợ xây dựng ba hiệu ứng:

Hero Carousel: Sử dụng CSS Animation và JavaScript để tự động chuyển banner sau 6 giây, hỗ trợ điều hướng thủ công và tạm dừng chuyển động.

Scroll Reveal: Sử dụng Intersection Observer API kết hợp CSS Transition để nội dung xuất hiện nhẹ nhàng khi người dùng cuộn trang.

Booking Stepper: Sử dụng CSS Transition và các trạng thái is-current, is-done để thể hiện bước hiện tại và các bước đã hoàn thành trong quy trình đặt lịch.

Các hiệu ứng được triển khai thử nghiệm trong frontend/css/effects.css và frontend/js/components/effects.js.

Thành viên trực tiếp bổ sung mã nguồn, chạy thử trên trình duyệt, kiểm tra hoạt động của từng hiệu ứng và phản hồi các vấn đề phát sinh để điều chỉnh.

Quyết định: Áp dụng ba hiệu ứng trên bản thử nghiệm frontend. Chưa tích hợp chính thức vào ASP.NET Core MVC do các Views chức năng chưa được merge đầy đủ vào nhánh main.

#### B4-TH-02 – Tạo hình ảnh và triển khai thành phần trang trí giao diện

Công cụ: ChatGPT và công cụ tạo hình ảnh AI.

Bước đề bài: Hoàn thiện trang trí giao diện (Issue #112).

Mục đích: Tăng tính nhận diện thương hiệu PawCare, tạo sự thân thiện và đồng nhất về mặt thị giác giữa các trang.

Prompt (tóm lược nội dung yêu cầu, không phải nguyên văn):

Dựa trên tài liệu thiết kế giao diện và các tài liệu triển khai chức năng của nhóm, tạo hình ảnh và hướng dẫn tích hợp ba thành phần trang trí:

Hình chó ló đầu tại biểu mẫu đặt lịch (.tt-lo-dau).

Họa tiết dấu chân trên banner trang chủ (.tt-nen-chan).

Đường sóng chuyển tiếp vào footer (.tt-song).

Các thành phần trang trí phải phù hợp với lĩnh vực chăm sóc thú cưng, sử dụng bảng màu của PawCare, không che khuất nội dung, không gây tràn ngang và không ảnh hưởng đến khả năng tương tác của người dùng.

Tách riêng các tài nguyên hình ảnh để thuận tiện quản lý và tái sử dụng. Điều chỉnh kích thước, vị trí và khoảng cách dựa trên kết quả hiển thị thực tế.

Kết quả & kiểm tra:

AI hỗ trợ tạo hình ảnh trang trí và xây dựng mã CSS trong frontend/css/trang-tri.css.

Tài nguyên hình ảnh được lưu tại frontend/images/decorations/.

Triển khai hình chó ló đầu tại biểu mẫu đặt lịch, điều chỉnh kích thước và vị trí để hai chân chó nằm sát mép biểu mẫu.

Triển khai họa tiết dấu chân làm nền banner trang chủ.

Thiết kế đường sóng chuyển tiếp vào footer với màu xanh mint đồng nhất với hệ thống nhận diện PawCare.

Đồng bộ thành phần sóng footer trên cả bảy trang frontend: trang chủ, danh sách sản phẩm, chi tiết sản phẩm, giới thiệu, giỏ hàng, đặt lịch và nhân viên.

Thành viên trực tiếp đánh giá giao diện qua nhiều lần chạy thử, yêu cầu điều chỉnh những thành phần chưa phù hợp và lựa chọn phương án thiết kế cuối cùng.

Quyết định:

Không sử dụng hình nền dấu chân PNG do xuất hiện đường nối giữa các ảnh lặp, khoảng cách thiếu tự nhiên và họa tiết quá nổi bật. Thay thế bằng SVG có độ trong suốt thấp.

Không sử dụng ảnh sóng footer PNG ban đầu do tạo cảm giác hình ảnh bị tách rời khỏi bố cục website. Thay thế bằng SVG có màu sắc liền mạch với nền footer.

Giữ hình chó ló đầu PNG, điều chỉnh vị trí và kích thước bằng CSS.

Sử dụng chung một tệp trang-tri.css để thuận tiện bảo trì và đảm bảo tính nhất quán giữa các trang.

#### B4-TH-03 – Rà soát và khắc phục lỗi giao diện trong quá trình triển khai

Công cụ: ChatGPT.

Bước đề bài: Tích hợp và kiểm thử giao diện (Issue #112).

Mục đích: Xác định nguyên nhân và khắc phục các lỗi bố cục phát sinh khi bổ sung hiệu ứng và thành phần trang trí.

Prompt (tóm lược nội dung yêu cầu, không phải nguyên văn):

Phân tích ảnh chụp giao diện, mã nguồn HTML/CSS và kết quả kiểm tra bằng Chrome DevTools để xác định nguyên nhân các vấn đề sau:

Banner trang chủ mất bố cục hai cột sau khi bổ sung CSS trang trí.

Hình ảnh banner hiển thị quá lớn so với thiết kế ban đầu.

Họa tiết dấu chân xuất hiện đường nối giữa các ảnh lặp.

Trình duyệt vẫn sử dụng hình ảnh PNG sau khi đã tạo tài nguyên SVG.

Hình chó ló đầu chưa nằm sát mép biểu mẫu đặt lịch.

Sóng footer chưa đồng nhất với màu nền và bố cục website.

Đề xuất phương án khắc phục với phạm vi thay đổi nhỏ nhất, ưu tiên kiểm tra nguyên nhân trước khi sửa mã nguồn. Không viết lại toàn bộ CSS dùng chung hoặc thay đổi các chức năng đã được triển khai.

Kết quả & kiểm tra:

Sử dụng Chrome DevTools để kiểm tra Computed Styles, thuộc tính Grid, kích thước phần tử và danh sách stylesheet đang được trình duyệt sử dụng.

Sử dụng document.styleSheets, getComputedStyle() và Fetch API để kiểm tra việc nạp tài nguyên CSS.

Phát hiện trang chủ thiếu liên kết nạp pages.css trong quá trình chỉnh sửa HTML.

Khôi phục liên kết pages.css và giữ trang-tri.css là tệp CSS bổ sung, qua đó khôi phục bố cục banner ban đầu.

Kiểm tra và cập nhật đường dẫn tài nguyên từ PNG sang SVG.

Điều chỉnh kích thước, vị trí hình chó ló đầu và khoảng cách giữa sóng trang trí với nội dung footer.

Sử dụng PowerShell và Git Diff để kiểm tra các tệp HTML đã được cập nhật, hạn chế việc ghi đè mã nguồn không liên quan.

Thành viên trực tiếp thực hiện các thao tác sửa mã, tải lại trang và kiểm tra kết quả hiển thị sau mỗi lần điều chỉnh.

Quyết định: Không áp dụng phương án viết lại toàn bộ CSS bố cục. Giữ nguyên các stylesheet gốc, khôi phục những liên kết bị thiếu và giới hạn phần bổ sung trong các tệp hiệu ứng, trang trí cùng các class HTML cần thiết.

#### B4-TH-04 – Kiểm thử responsive và khả năng giảm chuyển động

Công cụ: ChatGPT.

Bước đề bài: Kiểm thử giao diện và chuẩn bị báo cáo mục 3.12 (Issue #112).

Mục đích: Đánh giá khả năng hiển thị trên nhiều kích thước màn hình, kiểm tra hiện tượng tràn ngang và khả năng hỗ trợ người dùng có nhu cầu giảm chuyển động.

Prompt (tóm lược nội dung yêu cầu, không phải nguyên văn):

Hướng dẫn kiểm thử toàn bộ các trang PawCare bằng Chrome DevTools tại ba kích thước màn hình:

Desktop: 1366px.

Tablet: 768px.

Mobile: 390px.

Kiểm tra khả năng hiển thị của header, banner, danh sách sản phẩm, biểu mẫu đặt lịch, thanh tiến trình và footer. Hướng dẫn sử dụng JavaScript trong Console để phát hiện hiện tượng tràn ngang.

Kiểm tra hoạt động của các hiệu ứng khi bật chế độ prefers-reduced-motion, hướng dẫn lưu ảnh minh chứng và tổng hợp bảng hiệu ứng, kỹ thuật triển khai, mục đích UX phục vụ báo cáo mục 3.12.

Kết quả & kiểm tra:

Thành viên trực tiếp kiểm thử bảy trang frontend tại ba kích thước màn hình, tương ứng 21 trường hợp kiểm thử responsive.

Sử dụng document.documentElement.scrollWidth và document.documentElement.clientWidth để kiểm tra hiện tượng tràn ngang.

Kết quả kiểm tra tràn ngang được thành viên xác nhận là false.

Kiểm thử chế độ prefers-reduced-motion thông qua Chrome DevTools.

AI hỗ trợ tổng hợp bảng hiệu ứng, kỹ thuật triển khai và mục đích UX phục vụ báo cáo mục 3.12.

Lưu năm ảnh minh chứng tại docs/screenshots/responsive-va-effect/:

ket-qua-test-responsive.png

responsive-laptop-effect.png

responsive-mobile-effect-reduced.png

responsive-tablet.png

thanh-tien-trinh.png

Quyết định: Ghi nhận kết quả kiểm thử trên bản frontend thử nghiệm. Cần thực hiện lại các trường hợp kiểm thử sau khi tích hợp vào website ASP.NET Core MVC để đảm bảo kết quả phản ánh đúng hệ thống chính thức.

#### B4-TH-05 – Rà soát trạng thái repository và lập phương án tích hợp MVC

Công cụ: ChatGPT.

Bước đề bài: Tích hợp giao diện sau khi các Views được merge (Issue #112).

Mục đích: Kiểm tra mức độ sẵn sàng của mã nguồn backend, xác định phạm vi tích hợp và hạn chế xung đột với công việc của các thành viên khác.

Prompt (tóm lược nội dung yêu cầu, không phải nguyên văn):

Dựa trên kết quả kiểm tra Git, danh sách branch, cấu trúc thư mục backend, tài liệu triển khai các chức năng và quy định trong AGENTS.md, xác định những công việc có thể hoàn thành trước và những công việc cần chờ các thành viên khác merge mã nguồn.

Hướng dẫn phương án chuyển các hiệu ứng CSS, JavaScript và tài nguyên trang trí từ bản thử nghiệm frontend sang ASP.NET Core MVC mà không ghi đè các Views hoặc thay đổi logic nghiệp vụ của thành viên khác.

Kết quả & kiểm tra:

Thành viên thực hiện các lệnh git status, git fetch origin, git log, git ls-tree và git diff để kiểm tra trạng thái repository.

Xác nhận đang làm việc trên branch riêng feat/ui-effects-responsive.

Tại thời điểm kiểm tra, nhánh origin/main chưa có đầy đủ các Views chức năng cần thiết để tích hợp.

Qua rà soát AGENTS.md, xác định thư mục frontend/ là bản baseline và không phải mã nguồn triển khai chính thức.

AI đề xuất sử dụng các tài nguyên đã xây dựng trên bản thử nghiệm để chuẩn bị tích hợp vào thư mục backend/PawCare.Web/wwwroot/.

Chưa thay đổi Controller, Service, Model hoặc cơ sở dữ liệu.

Quyết định: Giữ lại kết quả thử nghiệm để phục vụ tích hợp, không merge các thay đổi vào baseline frontend khi chưa được nhóm xác nhận. Chờ các Views chức năng được merge đầy đủ, sau đó tích hợp hiệu ứng và thành phần trang trí vào Views Razor, kiểm thử lại trên MVC trước khi hoàn thiện Pull Request và đóng Issue #112.
#### B4-TH-06 – Tích hợp hiệu ứng giao diện vào MVC và kiểm thử theo góp ý PR

- **Ngày thực hiện:** 09/12/2026.
- **Người thực hiện:** Nguyễn Thanh Hà.
- **Công cụ:** ChatGPT (GPT-6.2).
- **Bước đề bài:** Buổi 4 – Hoàn thiện hiệu ứng giao diện và kiểm tra responsive (#112).
- **Nhánh thực hiện:** `feat/ui-effects-responsive`.
- **Mục đích:** Tích hợp các hiệu ứng giao diện đã xây dựng trên frontend thử nghiệm vào website ASP.NET Core MVC chính thức, khôi phục frontend baseline và kiểm thử lại theo góp ý của trưởng nhóm.

**Prompt (viết lại có cấu trúc từ các yêu cầu thực tế trong phiên làm việc, không phải nguyên văn):**

```text
Vai trò: Bạn là lập trình viên frontend hỗ trợ hoàn thiện giao diện
website ASP.NET Core MVC PawCare của Nhóm 4.

Bối cảnh:
- Các hiệu ứng giao diện đã được xây dựng và kiểm thử trên frontend.
- Các Razor Views và chức năng nghiệp vụ đã được tích hợp vào main.
- Trưởng nhóm yêu cầu chuyển hiệu ứng sang backend/PawCare.Web
  và khôi phục nguyên trạng frontend baseline.

Nhiệm vụ:
1. Hướng dẫn sao lưu mã thử nghiệm và cập nhật main mới nhất.
2. Tích hợp Scroll Reveal, Hero Carousel và Booking Stepper
   vào giao diện MVC chính thức.
3. Bổ sung hình chó ló đầu, nền dấu chân và sóng footer.
4. Tận dụng carousel động F19 và quy trình đặt lịch F08 hiện có.
5. Kiểm tra responsive tại 1366px, 768px và 390px.
6. Hỗ trợ prefers-reduced-motion.
7. Phân tích lỗi phát sinh khi chạy thử và đề xuất cách khắc phục.

Ràng buộc:
- Không thay đổi Controller, Service, Model hoặc cơ sở dữ liệu.
- Không thay đổi logic nghiệp vụ đặt lịch, giữ chỗ và thanh toán.
- Không tạo cơ chế carousel trùng lặp với chức năng F19.
- Giữ nguyên hệ thống màu sắc và phong cách thiết kế của nhóm.
- Khôi phục thư mục frontend/ về baseline.
- Chú thích mã nguồn bằng tiếng Việt.

Đầu ra:
- Mã CSS, JavaScript và các thay đổi Razor cần thiết.
- Hướng dẫn tích hợp và kiểm thử từng bước.
- Kết quả kiểm thử và các giới hạn còn tồn tại.
```

**Kết quả và kiểm tra:**

- Chuyển `effects.css`, `effects.js` và ba tài nguyên trang trí vào `backend/PawCare.Web/wwwroot/`.
- Cập nhật `_Layout.cshtml` để nạp CSS, JavaScript hiệu ứng và hiển thị sóng footer.
- Tích hợp nền dấu chân và Scroll Reveal vào `Views/Home/Index.cshtml`.
- Tận dụng carousel F19 có sẵn, giữ chu kỳ tự động chuyển banner 5 giây, bổ sung nút tạm dừng/tiếp tục và xử lý khi thay đổi tùy chọn reduced motion.
- Bổ sung thanh tiến trình đặt lịch 4 bước tại `Views/Booking/Index.cshtml` và `Views/Booking/Held.cshtml`.
- Đồng bộ trạng thái hiển thị thanh tiến trình với kết quả tải giờ trống trong `booking-slots.js`, không thay đổi nghiệp vụ F08.
- Tích hợp hình chó ló đầu vào biểu mẫu đặt lịch.
- Điều chỉnh CSS header để menu không chồng lấn ô tìm kiếm trên màn hình desktop.
- Khôi phục thư mục `frontend/` về phiên bản `origin/main`; kiểm tra Git Diff không còn khác biệt tại thư mục này.
- Chạy `dotnet build` thành công, 0 lỗi và 7 cảnh báo thuộc các Controller/Service ngoài phạm vi chỉnh sửa.
- Khởi chạy website MVC tại `http://localhost:5211/`.
- Kiểm thử trực tiếp carousel, xác nhận các nút trước/sau và tạm dừng/tiếp tục hoạt động sau khi khắc phục lỗi.
- Kiểm tra tràn ngang trang chủ tại 1366px, 768px và 390px: cả ba kích thước đều PASS.
- Cập nhật ảnh minh chứng giao diện MVC tại `docs/screenshots/responsive-va-effect/`.

**Lỗi và hạn chế của đề xuất AI được phát hiện trong quá trình thực hiện:**

- Phương án ban đầu triển khai hiệu ứng trên frontend thử nghiệm chưa phù hợp yêu cầu tích hợp MVC. Sau góp ý của trưởng nhóm, mã được chuyển sang backend và frontend được khôi phục.
- AI ban đầu đề xuất chuyển thanh tiến trình đặt lịch từ 4 bước xuống 3 bước. Thành viên không lựa chọn phương án này nhằm bảo đảm tính nhất quán với thiết kế ban đầu.
- CSS và JavaScript carousel từ prototype không phù hợp hoàn toàn với carousel F19, do đó loại bỏ cơ chế trùng lặp và tận dụng mã hiện có.
- Khi chạy thử MVC, nút chuyển banner trước và chức năng tiếp tục tự động chuyển chưa hoạt động đúng. Sau khi kiểm tra HTML thực tế bằng Console, điều chỉnh Razor và khởi động lại ứng dụng, các chức năng hoạt động bình thường.
- Phát hiện lỗi chồng lấn giữa menu và ô tìm kiếm trên desktop. Khắc phục bằng cách bố trí header thành hai hàng.
- Thao tác format thủ công trên Razor tạo ra nhiều thay đổi khoảng trắng và xuống dòng không cần thiết; đã phát hiện và kiểm tra lại bằng Git Diff.

**Quyết định của thành viên:**

- Giữ nguyên thanh tiến trình 4 bước theo thiết kế ban đầu.
- Sử dụng carousel động F19 thay vì thay thế bằng carousel prototype.
- Không chỉnh sửa các cảnh báo biên dịch ngoài phạm vi Issue #112.
- Trực tiếp thực hiện các thao tác chỉnh sửa, khởi chạy website, kiểm thử và chụp ảnh minh chứng trên máy cá nhân.
- Tiếp tục sử dụng nhánh và PR hiện tại để cập nhật các thay đổi theo góp ý của trưởng nhóm.

**Giới hạn kiểm chứng:**

- AI hỗ trợ phân tích mã nguồn, đề xuất phương án, hướng dẫn thao tác và đọc kết quả kiểm thử; không trực tiếp thực thi ứng dụng MVC trên máy của thành viên.
- Kết quả kiểm tra tràn ngang không thay thế cho kiểm thử trực quan và kiểm thử chức năng.
- Cần xác nhận đầy đủ các trạng thái của thanh tiến trình đặt lịch và kết quả kiểm thử reduced motion trước khi kết luận hoàn thành toàn bộ tiêu chí của Issue #112.
**Cập nhật sau khi tích hợp main mới nhất (09/12/2026):**

- Tích hợp PR #148 từ `origin/main` vào nhánh `feat/ui-effects-responsive`.
- Phát sinh merge conflict tại `Booking/Index.cshtml` và `layout.css`.
- Giữ phương án header một hàng và menu tài khoản mới của nhóm, loại bỏ phương án header hai hàng đã đề xuất trước đó.
- Kết hợp giao diện đặt lịch mới với thanh tiến trình 4 bước và hình chó ló đầu, giữ nguyên đường dẫn đăng nhập mới.
- Kiểm tra Git Diff với `origin/main`: không còn thay đổi ngoài phạm vi Issue #112, thư mục frontend giữ nguyên baseline.
- Build lại thành công trên .NET 10 với 0 lỗi, 7 cảnh báo cũ ngoài phạm vi chỉnh sửa. Thành viên chạy thử website MVC tại localhost và xác nhận giao diện hoạt động bình thường sau khi tích hợp.
- Cập nhật PR hiện tại để trưởng nhóm review trước khi hợp nhất vào main.
### Nhật ký của Nguyễn Hồng Hạnh

#### B2-HH-01 – Hoàn thiện CSS dùng chung và header/footer cho 4 trang

- **Công cụ:** Claude
- **Bước đề bài:** Bước 4 (Mục 5)
- **Mục đích:** Hỗ trợ code phần style, quy định responsive. Thống nhất header footer. Giải thích code

**Prompt (nguyên văn):**

````text
# HOÀN THIỆN CSS DÙNG CHUNG VÀ HEADER/FOOTER CHO WEBSITE PAWCARE

## 1. Vai trò và bối cảnh

Bạn là người hỗ trợ lập trình frontend, có nhiệm vụ chỉnh sửa một dự án website thương mại điện tử PawCare sử dụng HTML5 và CSS3 thuần, không dùng JavaScript hoặc framework CSS.

Tôi là sinh viên đang học HTML/CSS và thực hiện dự án nhóm. Tôi cần bạn đề xuất chỉnh sửa code dựa trên các file hiện có, giải thích ngắn gọn những thay đổi quan trọng và giúp tôi hiểu cách kiểm tra kết quả.

Đây là dự án nhóm, vì vậy cần bảo toàn cấu trúc và phạm vi công việc của các thành viên khác. Không tự ý tái thiết kế toàn bộ website.

## 2. Nhiệm vụ theo GitHub issue

Hoàn thiện CSS dùng chung và header/footer theo các yêu cầu sau:

1. Giữ nguyên tên các class hiện có để không làm hỏng giao diện bốn trang HTML.
2. Thay các giá trị biến trong `:root` theo tài liệu `docs/ui-design.md`. Các biến khoảng cách phải sử dụng bội số của 8 px.
3. Hoàn thiện nền tảng CSS gồm reset phù hợp, font chữ, tiêu đề, liên kết và trạng thái `:focus-visible` rõ ràng.
4. Hoàn thiện khung chứa dùng chung, header, các nút/liên kết và footer.
5. Sao chép một đoạn HTML header giống hệt và một đoạn HTML footer giống hệt sang cả bốn trang. Chỉ được khác giá trị `aria-current` trong liên kết menu tương ứng với trang hiện tại.
6. Không chỉnh sửa CSS riêng từng trang, tức mục 8 trong `css/style.css`.
7. Không sử dụng JavaScript hoặc framework CSS.
8. Không viết lại toàn bộ dự án nếu chỉ cần sửa một số phần.

**Điều kiện hoàn thành theo issue:**

- Cả bốn trang dùng chung nền và hệ thống giao diện nhất quán.
- Header/footer giống nhau trên cả bốn trang, ngoại trừ `aria-current` theo trang hiện tại.
- Không còn mã màu viết trực tiếp ngoài `:root` trong CSS, ngoại trừ trường hợp cần thiết phải được giải thích rõ.
- Các liên kết điều hướng trỏ đến file HTML thực tế.
- Không làm hỏng CSS hoặc nội dung riêng của từng trang.

## 3. Tài liệu thiết kế chính thức: `docs/ui-design.md`

### Bảng màu

- Màu chính (Primary): `#007A6E`
- Màu logo trang trí: `#00A090`
- Màu hover: `#00665C`
- Màu nhấn (Accent): `#FC7060`
- Màu nền website (Background): `#F8F9FA`
- Màu nền card: `#FFFFFF`
- Màu chữ chính: `#212529`
- Màu chữ phụ: `#5C6570`

### Kiểu chữ

Font chữ chính: Nunito.

| Thành phần      | Kích thước | Trọng lượng |
| --------------- | ---------: | ----------: |
| H1              |       32px |         700 |
| H2              |       24px |         700 |
| H3              |       20px |         600 |
| Nội dung thường |       16px |         400 |
| Chữ nhỏ         |       14px |         400 |

Nếu cần tải hoặc nhúng Nunito từ nguồn bên ngoài, hãy kiểm tra cấu hình hiện có trước. Không tự thêm phụ thuộc bên ngoài nếu chưa cần thiết. Nếu font chưa được tải, hãy giải thích và đề xuất cách xử lý phù hợp.

### Khoảng cách

Các khoảng cách thiết kế gồm 8px, 16px, 24px, 32px và 48px. Hệ thống biến hiện có có thể giữ thêm các bội số của 8px cần thiết, chẳng hạn 64px.

### Logo

- Logo vuông dùng ở header/favicon: `images/logo-icon.png`
- Logo đầy đủ dùng ở footer/trang giới thiệu: `images/logo-full.png`

Hãy kiểm tra file thực tế có tồn tại trước khi sử dụng. Header cần hiển thị logo vuông với kích thước khoảng 40 × 40px. Footer sử dụng logo đầy đủ nếu phù hợp với cấu trúc hiện tại và yêu cầu của nhóm.

### Các thành phần dùng chung

- Header: logo bên trái; menu gồm ba liên kết Trang chủ, Dịch vụ & Sản phẩm, Giới thiệu; ô tìm kiếm giao diện; nút Đặt lịch; biểu tượng giỏ hàng.
- Nút chính: nền `#FC7060`, chữ `#212529`. Khi hover: nền `#00665C`, chữ trắng.
- Nút phụ: nền trắng, viền `#007A6E`, chữ màu chính. Khi hover: nền `#00665C`, chữ trắng.
- Nút có `border-radius: 8px`.
- Card: nền trắng, bo góc 12px. Không sửa CSS riêng của card nếu thuộc phạm vi trang khác.
- Footer: tên thương hiệu, ba cột Liên kết nhanh, Liên hệ, Giờ mở cửa và dòng bản quyền.
- Quy ước tên class: `kebab-case`.

### Responsive

- Desktop: kiểm tra tại 1366px.
- Tablet: kiểm tra tại 768px.
- Mobile: kiểm tra tại 390px.
- Các breakpoint hiện có trong CSS là `max-width: 1023px` và `max-width: 599px`. Không tự thay đổi nếu không có lý do cụ thể.

## 4. Các file và cấu trúc hiện tại

Dự án có bốn trang HTML, một CSS dùng chung và tài liệu thiết kế:

- `css/style.css`: CSS dùng chung cho bốn trang.
- `index.html`: trang chủ.
- `products.html`: trang danh sách dịch vụ và sản phẩm.
- `product-detail.html`: trang chi tiết.
- `about.html`: trang giới thiệu.
- `docs/ui-design.md`: tài liệu hệ thống thiết kế.
- `images/logo-icon.png`: logo vuông.
- `images/logo-full.png`: logo đầy đủ.

## 5. CSS hiện tại

File `css/style.css` đã có cấu trúc tương đối đầy đủ với các mục:

1. Biến CSS (`:root`)
2. Nền tảng
3. Khung chứa
4. Header
5. Nút
6. Khung ảnh giả
7. Lưới và thẻ
8. CSS riêng từng trang
9. Footer
10. Responsive

Một số class đã được sử dụng và phải giữ nguyên tên, bao gồm:

`.site-header`, `.container`, `.header-inner`, `.logo`, `.logo-box`, `.main-nav`, `.nav-list`, `.search`, `.header-btn`, `.cart-box`, `.btn`, `.btn-primary`, `.btn-outline`, `.site-footer`, `.footer-brand`, `.footer-cols`, `.footer-title`, `.footer-list`, `.copyright`.

CSS hiện có đã chứa nhiều quy tắc về Flexbox, liên kết, hover, focus và responsive. Hãy đọc và tận dụng các quy tắc này, tránh tạo quy tắc trùng lặp hoặc ghi đè không cần thiết.

Đặc biệt, giữ nguyên toàn bộ phạm vi CSS riêng từng trang trong mục 8, từ `.hero` đến `.cta-title`, trừ khi phát hiện lỗi khiến yêu cầu dùng chung không thể hoàn thành. Nếu gặp trường hợp này, hãy báo cáo và xin xác nhận thay vì tự sửa.

## 6. HTML header hiện tại trong `index.html`

Header đang có cấu trúc sau:

```html
<header class="site-header">
  <div class="container header-inner">
    <a class="logo" href="index.html">
      <span class="logo-box" aria-hidden="true">Logo</span>
      PawCare
    </a>

    <nav class="main-nav" aria-label="Menu chính">
      <ul class="nav-list">
        <li><a href="index.html" aria-current="page">Trang chủ</a></li>
        <li><a href="products.html">Dịch vụ &amp; Sản phẩm</a></li>
        <li><a href="about.html">Giới thiệu</a></li>
      </ul>
    </nav>

    <div class="search" role="search">
      <label for="search-input">Tìm kiếm</label>
      <input id="search-input" type="search"
             placeholder="Tìm dịch vụ, sản phẩm">
    </div>

    <a class="btn btn-primary header-btn"
       href="products.html">Đặt lịch</a>

    <div class="cart-box" role="img"
         aria-label="Biểu tượng giỏ hàng">Giỏ</div>
  </div>
</header>
```

Đây là cấu trúc hiện tại của trang chủ, không phải yêu cầu giữ nguyên ô logo giả. Hãy thay ô logo giả bằng logo thật nếu tài nguyên tồn tại, nhưng giữ nguyên tên class `.logo` và bố cục chung.

Lưu ý:

- Tài liệu thiết kế chốt ba liên kết menu, không phải bốn liên kết.
- Không tự thêm mục Chi tiết vào menu nếu tài liệu thiết kế và HTML hiện tại không yêu cầu.
- Ô tìm kiếm chỉ cần giao diện, không cần xử lý tìm kiếm bằng JavaScript.
- Nút Đặt lịch và giỏ hàng chưa cần xử lý nghiệp vụ.
- Mỗi trang cần có `aria-current="page"` ở liên kết đại diện cho trang hiện tại; các liên kết còn lại không có thuộc tính này.
- Nếu cần chỉnh `id` của ô tìm kiếm để tránh trùng lặp trong một trang, hãy kiểm tra nhãn `label` tương ứng và không thay đổi không cần thiết.

## 7. HTML footer hiện tại

Footer đang có cấu trúc gồm:

- `<footer class="site-footer">`
- `.container`
- `.footer-brand`
- `.footer-cols` với ba cột:
  - Liên kết nhanh
  - Liên hệ
  - Giờ mở cửa
- `.copyright`

Thông tin liên hệ đang có các chỗ giữ chỗ như `[địa chỉ]`, `[hotline]`, `[email]`, `[năm]`. Không tự bịa thông tin thật. Hãy giữ nguyên các chỗ giữ chỗ nếu chưa có dữ liệu được nhóm xác nhận.

Hãy sử dụng logo đầy đủ ở footer nếu tài nguyên có sẵn và việc bổ sung không làm thay đổi đáng kể bố cục hoặc phá vỡ class hiện có.

## 8. Phạm vi chỉnh sửa và nguyên tắc bảo toàn code

Được phép:

- Cập nhật giá trị biến trong `:root`.
- Điều chỉnh CSS nền tảng, typography, liên kết và focus.
- Hoàn thiện `.container`, header, nút/liên kết và footer.
- Thay ô logo giả bằng logo thật theo tài nguyên có sẵn.
- Đồng bộ HTML header/footer giữa bốn trang.
- Sửa các mã màu viết trực tiếp ngoài `:root` trong phạm vi được giao bằng cách sử dụng biến CSS phù hợp.
- Bổ sung quy tắc cần thiết nếu thực sự thiếu, miễn là không phá vỡ cấu trúc hiện tại.

Không được:

- Viết lại toàn bộ CSS hoặc HTML.
- Đổi tên class hiện có.
- Sửa CSS riêng từng trang trong mục 8.
- Thay đổi nội dung banner, card, lưới sản phẩm hoặc bố cục riêng của trang.
- Xóa các thành phần tìm kiếm, nút Đặt lịch hoặc giỏ hàng.
- Thêm JavaScript, thư viện hoặc framework CSS.
- Tự tạo thông tin liên hệ, giá sản phẩm hoặc nội dung chưa được cung cấp.
- Thay đổi tên file, cấu trúc thư mục hoặc cấu hình Git không cần thiết.

Nếu phát hiện mâu thuẫn giữa CSS hiện có, tài liệu thiết kế và yêu cầu GitHub issue, hãy ưu tiên yêu cầu issue cùng tài liệu thiết kế đã chốt, nhưng báo cáo rõ mâu thuẫn và cách xử lý. Không âm thầm tự quyết định các thay đổi vượt phạm vi.

## 9. Các bước thực hiện

Hãy làm theo thứ tự:

**Bước 1: Kiểm tra repository**

- Xác minh các file HTML, CSS, tài liệu thiết kế và hình ảnh logo.
- Đọc CSS hiện tại trước khi sửa.
- Xác định các mã màu viết trực tiếp ngoài `:root`.
- Kiểm tra header/footer của cả bốn trang để phát hiện khác biệt.
- Không sửa file ngay nếu chưa xác định rõ phạm vi.

**Bước 2: Lập kế hoạch ngắn**

- Liệt kê những phần cần sửa trong `style.css`.
- Liệt kê các khác biệt cần đồng bộ trong bốn file HTML.
- Nêu rõ những phần sẽ giữ nguyên.

**Bước 3: Chỉnh sửa&#x20;**

- Thực hiện các thay đổi tối thiểu.
- Tận dụng class và cấu trúc hiện có.
- Không viết lại toàn bộ file nếu không cần.
- Giữ nguyên mục 8 trong `style.css`.

**Bước 4: Giải thích và hướng dẫn tôi tự kiểm tra**

## 10. Cách giải thích cho người mới học

Tôi đang học HTML/CSS nên không chỉ cần code chạy được. Sau khi sửa, hãy giải thích ngắn gọn bằng tiếng Việt, tránh thuật ngữ khó hoặc giải thích chúng bằng ví dụ đơn giản.

Tôi muốn hiểu:

- Biến CSS có tác dụng gì.
- Tại sao cần giữ nguyên tên class.
- Header/footer được dùng chung giữa bốn trang như thế nào.
- Tại sao cần dùng biến màu thay vì viết mã màu trực tiếp.
- Tôi cần kiểm tra những gì trước khi gửi Pull Request.

**Bắt đầu bằng việc kiểm tra các file hiện có, sau đó lập kế hoạch ngắn và tiến hành chỉnh sửa trong đúng phạm vi được giao.**
````
#### B2-HH-02 – Nâng cấp Header

- **Công cụ:** Claude
- **Bước đề bài:** Bước 4 (Mục 5)
- **Mục đích:** Cải tiến header sao cho đẹp và dễ nhìn hơn sau khi tự quan sát kết quả AI code lần 1.

**Prompt (nguyên văn):**

````text
Tôi muốn nâng cấp phần giao diện (UI) của Header theo hướng hiện đại, chuyên nghiệp và trực quan hơn, nhưng vẫn giữ bản sắc thương hiệu PawCare.1. Các yêu cầu cải thiện1.1. Ô tìm kiếm (Search bar)
* Giữ nguyên vị trí và chức năng hiện tại.
* Bổ sung icon kính lúp bên trong ô tìm kiếm, đặt ở bên trái hoặc bên phải tùy theo phương án thiết kế hợp lý.
* Icon phải được viết bằng SVG inline trực tiếp trong HTML, không sử dụng file PNG/JPG hoặc emoji.
* Cải thiện border, border-radius và hiệu ứng focus để ô tìm kiếm trông hiện đại, thân thiện hơn.
1.2. Nút Đặt lịch (CTA)
* Giữ màu cam san hô hiện tại làm màu chủ đạo để duy trì nhận diện thương hiệu và nhấn mạnh đây là hành động quan trọng nhất trên Header.
* Bổ sung icon lịch (calendar) nhỏ bên cạnh chữ "Đặt lịch".
* Icon phải được triển khai bằng SVG inline trực tiếp trong HTML.
* Thiết kế hiệu ứng hover tinh tế, ưu tiên màu nền tối hơn một chút, kết hợp transition mượt mà.
* Đảm bảo icon và nội dung chữ được căn chỉnh cân đối.
1.3. Màu nền Header (Optional – đề xuất phương án)
* Tôi đang cân nhắc thay đổi nền trắng hiện tại vì nhiều website hiện đại sử dụng màu nền riêng cho khu vực Header để tạo sự phân tách với nội dung chính.
* Hãy đánh giá liệu PawCare có nên sử dụng nền khác màu trắng hay không.
* Nếu có, đề xuất 2–3 phương án màu nền phù hợp với nhận diện thương hiệu PawCare (xanh teal, cam san hô, trắng).
* Ưu tiên các tone sáng, nhẹ nhàng, thân thiện, phù hợp với lĩnh vực chăm sóc thú cưng.
* Đảm bảo logo, menu, ô tìm kiếm và CTA có độ tương phản tốt trên nền mới.
* Không tự ý chọn màu quá đậm hoặc quá nổi bật làm giảm khả năng đọc nội dung.
2. Nguyên tắc triển khai kỹ thuật
* Sử dụng SVG inline trực tiếp trong HTML cho tất cả icon mới (search, calendar...). Không tạo thêm file ảnh icon riêng.
* Có thể tham khảo thư viện Lucide Icons để lựa chọn icon có phong cách outline tối giản, đồng bộ.
* Sử dụng thuộc tính currentColor khi phù hợp để icon có thể kế thừa màu sắc từ CSS.
* Tận dụng các class CSS hiện có, hạn chế tạo thêm class không cần thiết.
* Không sử dụng emoji thay thế icon giao diện.
* Viết CSS riêng cho các trạng thái mặc định, hover, focus và responsive khi cần thiết.
Lưu ý quan trọng: Hãy ưu tiên cải thiện thẩm mỹ nhưng không đánh đổi tính nhất quán của hệ thống giao diện hiện tại. Nếu có đề xuất thay đổi màu nền Header, hãy giải thích lý do lựa chọn trước khi triển khai.
````

#### B2-HH-03 – Hoàn thiện Trang chủ

- **Công cụ:** Claude
- **Bước đề bài:** 
- **Mục đích:** Hỗ trợ code trang chủ và giải thích code.

**Prompt (nguyên văn):**

````text
# PROMPT: HOÀN THIỆN TRANG CHỦ INDEX.HTML – WEBSITE PAWCARE

## 1. Vai trò và bối cảnh

Bạn là lập trình viên Frontend hỗ trợ phát triển website thương mại điện tử PawCare bằng HTML5 và CSS3 thuần.

Tôi là sinh viên đang học HTML/CSS và thực hiện dự án nhóm. Tôi cần bạn đề xuất chỉnh sửa code dựa trên các file hiện có, giải thích ngắn gọn những thay đổi quan trọng và giúp tôi hiểu cách kiểm tra kết quả.

Đây là dự án nhóm được thực hiện theo từng task tuần tự. Các task trước đã hoàn thành phần header, footer thống nhất cho cả bốn trang và CSS dùng chung. Vì vậy, nhiệm vụ hiện tại chỉ tập trung hoàn thiện nội dung trang chủ `index.html` và CSS riêng của trang này.

Tôi sẽ cung cấp  tài liệu và mã nguồn mới nhất. 

## **2. Nhiệm vụ của task**

Hoàn thiện trang chủ PawCare với các khu vực sau:

1. Banner giới thiệu PawCare:

   - Tiêu đề chính: **Chăm sóc thú cưng, an tâm từng khoảnh khắc.**

   - Mô tả ngắn: PawCare mang đến trải nghiệm chăm sóc thú cưng tiện lợi với dịch vụ grooming chuyên nghiệp, báo giá minh bạch và đặt lịch trực tuyến theo thời gian trống của groomer.

   - CTA chính: **Đặt lịch ngay**.

   - CTA phụ (nếu bố cục hiện tại phù hợp): **Khám phá dịch vụ**.

   - Ảnh banner - hiện đã quy ước tên nhưng chưa có nội dung, bạn cứ code đúng mã tên vào đi ảnh sẽ update sau\

2. Khu vực Dịch vụ nổi bật:

   - Hiển thị 4 thẻ dịch vụ (cơ sở chọn từ index.html và readme.md trong thư mục images), mỗi thẻ gồm:

     - Hình ảnh minh họa.

     - Tên dịch vụ.

     - Mô tả ngắn.

     - Thông tin giá hoặc hướng dẫn xem giá.

     - Liên kết xem chi tiết.

   - **Quy định về hiển thị giá:**
     PawCare sử dụng công cụ báo giá tự động dựa trên thông tin thú cưng, thay vì một mức giá cố định áp dụng cho tất cả trường hợp.
     Các yếu tố tính giá gồm:

     - Loài thú cưng.

     - Mốc cân nặng.

     - Độ dài lông (ngắn hoặc dài).\

   - Giá cuối cùng được xác định sau khi khách hàng lựa chọn các thông tin trên công cụ báo giá.
     Do đó:

     - Không tự đặt giá cụ thể cho các dịch vụ.

     - Không hiển thị những mức giá giả định trên thẻ dịch vụ.

     - Sử dụng nội dung thống nhất: **"Giá từ công cụ báo giá"** hoặc **"Tính giá theo đặc điểm của bé"**.

     - Có thể thêm một dòng hướng dẫn ngắn: "Chọn cân nặng và độ dài lông để nhận báo giá phù hợp".

     - Mỗi thẻ có liên kết "Xem chi tiết" hoặc "Tính giá".\

   - Bên dưới khu vực này có liên kết **"Xem tất cả dịch vụ"**.
     **Danh mục dịch vụ hiện có của PawCare (7 dịch vụ):**

     - Tắm sấy.

     - Cắt tỉa tạo kiểu.

     - Vệ sinh tai.

     - Cắt móng.

     - Combo Tắm sấy + Vệ sinh tai + Cắt móng.

     - Combo Tắm sấy + Cắt tỉa.

     - Trọn gói.

   - Chỉ hiển thị 4 dịch vụ nổi bật đã chọn ở trên tại trang chủ. Các dịch vụ còn lại được xem trong trang danh sách dịch vụ.

3. Khu vực Sản phẩm nổi bật:
   Hiển thị 4 thẻ sản phẩm ((cơ sở chọn từ index.html và readme.md trong thư mục images), mỗi thẻ gồm:

   - Hình ảnh sản phẩm.

   - Tên sản phẩm.

   - Vị trí hiển thị giá.

   - Liên kết xem chi tiết.

4. **Quy định về giá:**

   - Để trống phần giá trị giá bán hoặc sử dụng placeholder phù hợp để tôi tự điền số sau.

   - Không tự đặt giá.

   - Thiết kế vị trí giá thống nhất giữa các thẻ.

   - Mỗi sản phẩm có liên kết "Xem chi tiết".

5. Bên dưới khu vực này có liên kết **"Xem tất cả sản phẩm"**.
   **Danh mục sản phẩm hiện có của PawCare (8 sản phẩm):**

   - Thức ăn hạt chó.

   - Thức ăn hạt mèo.

   - Pate mèo.

   - Snack thưởng chó.

   - Đồ gặm chó.

   - Vòng cổ và dây dắt.

   - Bát ăn.

   - Lược chải lông.

6. Chỉ hiển thị 4 sản phẩm nổi bật đã chọn ở trên tại trang chủ.

7. Khu vực Vì sao chọn PawCare:

   - Mỗi ô gồm:

     - Icon hoặc hình minh họa nhỏ.

     - Tiêu đề.

     - Mô tả ngắn.

   - **Ba nội dung được chốt:**
     **Ô 1: Đặt lịch chủ động, không cần chờ xác nhận**
     Mô tả: Xem giờ trống, lựa chọn groomer phù hợp hoặc để PawCare tự sắp xếp. Hệ thống hỗ trợ giữ chỗ trong 10 phút và hạn chế trùng lịch.
     **Ô 2: Minh bạch chi phí trước khi đặt**
     Mô tả: Nhận báo giá dựa trên loài, cân nặng và độ dài lông của thú cưng. Biết trước chi phí dự kiến và thời lượng dịch vụ trước khi xác nhận lịch hẹn.
     **Ô 3: Hồ sơ chăm sóc riêng cho từng bé**
     Mô tả: Lưu trữ thông tin thú cưng, theo dõi lịch sử grooming và phiếu kết quả sau dịch vụ. PawCare còn hỗ trợ gợi ý khẩu phần ăn, sản phẩm và chu kỳ chăm sóc phù hợp.
     Bên dưới có liên kết **"Tìm hiểu thêm về PawCare"** dẫn đến trang giới thiệu.

8. CSS riêng của trang chủ:

   - Bổ sung hoặc điều chỉnh các class cần thiết để hoàn thiện giao diện.

   - Đảm bảo responsive theo hệ thống thiết kế hiện có.

   - Không làm ảnh hưởng các trang còn lại.

## 3. Các file cần kiểm tra trước khi chỉnh sửa

Hãy đọc các file sau trong repository:
**File HTML:**

- `index.html`: trang chủ cần hoàn thiện.
- `products.html`: kiểm tra cấu trúc và cách liên kết tới trang danh sách.
- `product-detail.html`: kiểm tra cấu trúc và cách liên kết tới trang chi tiết.

**File CSS:**

- `css/style.css`

**Tài liệu:**

- `docs/ui-design.md`: hệ thống thiết kế giao diện.

Nếu có tài liệu mới hơn hoặc nội dung mâu thuẫn với thông tin trong prompt, hãy ưu tiên phiên bản đã cập nhật trong repository và báo cáo những điểm mâu thuẫn đáng chú ý.

## 4. Tài nguyên hình ảnh

Dự án có thư mục `images/`, dự kiến phân chia như sau:

### 4.1. Banner và hình ảnh cửa hàng

| Đường dẫn dự kiến                    | Mục đích                        |
| ------------------------------------ | ------------------------------- |
| `images/pages/banner-trangchu.jpg`   | Banner trang chủ                |
| `images/pages/gioithieu-cuahang.jpg` | Ảnh cửa hàng ở trang giới thiệu |

### 4.2. Hình ảnh dịch vụ

| Đường dẫn dự kiến                 | Tên dịch vụ      |
| --------------------------------- | ---------------- |
| `images/services/tam-say.jpg`     | Tắm sấy          |
| `images/services/cat-tia.jpg`     | Cắt tỉa tạo kiểu |
| `images/services/ve-sinh-tai.jpg` | Vệ sinh tai      |
| `images/services/cat-mong.jpg`    | Cắt móng         |

### 4.3. Hình ảnh sản phẩm

| Đường dẫn dự kiến                    | Tên sản phẩm         | Dùng ở trang chủ |
| ------------------------------------ | -------------------- | ---------------- |
| `images/products/thucan-hat-cho.jpg` | Thức ăn hạt cho chó  | Có               |
| `images/products/thucan-hat-meo.jpg` | Thức ăn hạt cho mèo  | Có               |
| `images/products/pate-meo.jpg`       | Pate cho mèo         | Có               |
| `images/products/snack-cho.jpg`      | Snack thưởng cho chó | Có               |
| `images/products/do-gam-cho.jpg`     | Đồ gặm cho chó       | Không            |
| `images/products/vongco-daydat.jpg`  | Vòng cổ và dây dắt   | Không            |
| `images/products/bat-an.jpg`         | Bát ăn               | Không            |
| `images/products/luoc-chai-long.jpg` | Lược chải lông       | Không            |

Đây là danh sách tài nguyên dự kiến, không phải xác nhận rằng tất cả file đã tồn tại.

**Yêu cầu bắt buộc:**

- Sử dụng đúng đường dẫn tương đối tính từ vị trí của `index.html`.
- Không tự đặt tên file hoặc sử dụng ảnh không tồn tại.
- Nếu ảnh chưa tồn tại, hãy báo cáo cụ thể file nào đang thiếu và giữ lại một giải pháp tạm thời phù hợp, không tạo đường dẫn ảnh giả.
- Tất cả ảnh nội dung phải sử dụng thẻ `<img>` với thuộc tính `alt` mô tả đúng nội dung ảnh.
- Không sử dụng `background-image` thay cho thẻ `<img>` đối với các ảnh banner, dịch vụ và sản phẩm cần có văn bản thay thế.
- Sử dụng `object-fit` và tỷ lệ khung hình phù hợp để ảnh không bị méo hoặc biến dạng.

Liên kết xem chi tiết sử dụng `product-detail.html` nếu phù hợp với cấu trúc hiện tại.

Liên kết "Xem tất cả sản phẩm" dẫn tới `products.html`.

Bảo toàn về header và footer: Nếu phát hiện lỗi thực sự trong header/footer ảnh hưởng đến trang chủ, hãy báo cáo trước, không tự mở rộng phạm vi công việc.

## 7. Quy định về CSS

Hãy kiểm tra CSS dùng chung hiện tại trước khi tạo class mới.

**Nguyên tắc:**

1. Tận dụng các class dùng chung đã có.
2. Chỉ bổ sung class riêng khi thực sự cần thiết cho trang chủ.
3. Không thay đổi các quy tắc CSS dùng chung của header, footer, nút, card hoặc responsive nếu không cần thiết.
4. Không sử dụng JavaScript hoặc framework CSS.

### Responsive

Đảm bảo trang chủ hiển thị phù hợp tại ba kích thước kiểm thử:

| Thiết bị | Chiều rộng | Yêu cầu                                  |
| -------- | ---------: | ---------------------------------------- |
| Desktop  |     1366px | Banner 2 cột, các card 4 cột             |
| Tablet   |      768px | Banner 2 cột nếu phù hợp, các card 2 cột |
| Mobile   |      390px | Banner xếp dọc, các card 1 cột           |

Sử dụng các breakpoint hiện có trong `style.css` nếu phù hợp:

- Tablet: `max-width: 1023px`.
- Mobile: `max-width: 599px`.

## 8. Các file được phép chỉnh sửa

**Được phép:**

- `index.html`: hoàn thiện nội dung bên trong `<main>`.
- `css/style.css`: bổ sung CSS riêng cho trang chủ.

**Không được tự ý chỉnh sửa:**

- Header và footer của cả bốn trang.
- `docs/ui-design.md`.

Nếu phát hiện cần thay đổi file ngoài phạm vi trên, hãy nêu lý do và xin xác nhận trước.

## 9. Quy trình thực hiện

Thực hiện tuần tự theo các bước sau:

### Bước 1. Kiểm tra repository

- Đọc các file và tài liệu được yêu cầu.
- Kiểm tra chính xác đường dẫn CSS.
- Kiểm tra các ảnh thực tế trong thư mục `images/`.
- Kiểm tra cấu trúc HTML hiện tại của bốn trang.
- Xác định các class CSS có thể tái sử dụng.
- Kiểm tra nội dung và thông tin giá hiện có.

### Bước 2. Lập kế hoạch

Trước khi sửa code, hãy trình bày ngắn gọn:

- Các khu vực cần hoàn thiện trong `index.html`.
- Các hình ảnh có thể sử dụng và hình ảnh còn thiếu.
- Các class CSS có thể tái sử dụng.
- Những class mới dự kiến bổ sung.
- Những thông tin nội dung hoặc giá chưa được cung cấp.

### Bước 3. Tiến hành chỉnh sửa

### Bước 4. Kiểm tra sau chỉnh sửa

### Bước 5. Báo cáo kết quả

Sau khi hoàn thành, hãy báo cáo:

1. Những file đã chỉnh sửa.
2. Những khu vực đã hoàn thiện.
3. Những class CSS mới được thêm và mục đích sử dụng.
4. Các hình ảnh còn thiếu hoặc thông tin chưa được cung cấp.
5. Kết quả kiểm tra HTML, liên kết và responsive.
6. Những điểm tôi cần tự kiểm tra trước khi tạo Pull Request.

## 10. Cách giải thích cho người mới học

Tôi đang học HTML/CSS nên cần hiểu code bạn đã chỉnh sửa, không chỉ nhận kết quả.

Hãy giải thích ngắn gọn bằng tiếng Việt:

- Cấu trúc của từng khu vực trong `<main>`.
- Cách sử dụng `<section>` và `<article>` trong trang chủ.
- Cách sử dụng `<img>` và thuộc tính `alt`.
- Cách các class CSS dùng chung được tái sử dụng.
- Cách CSS Grid/Flexbox bố trí các card.
- Cách media query giúp giao diện thay đổi theo kích thước màn hình.

Không cần giải thích lại toàn bộ HTML/CSS cơ bản. Chỉ tập trung vào những phần mới hoặc đã thay đổi trong task này.
````

#### B2-HH-04 – Hoàn thiện Trang chủ

- **Công cụ:** Claude
- **Bước đề bài:** 
- **Mục đích:** Hỗ trợ code phần cart.js và giải thích code.

**Prompt (nguyên văn):**

````text
# PROMPT: TRIỂN KHAI TASK GIỎ HÀNG – PAWCARE

Bạn hãy đóng vai Frontend Developer có kinh nghiệm xây dựng website thương mại điện tử bằng HTML, CSS và JavaScript thuần (Vanilla JavaScript).

Tôi đang thực hiện dự án **PawCare – Spa và chăm sóc thú cưng** cho môn Phát triển ứng dụng thương mại điện tử tại UEH. Hãy hỗ trợ triển khai task `feat/cart-logic` dựa trên repository và tài liệu tôi cung cấp.

**Mục tiêu:** Viết code tương thích với cấu trúc dự án, tái sử dụng chức năng hiện có và không làm ảnh hưởng đến các task đã hoàn thành.

## 1. Bối cảnh dự án

Task này nối tiếp `feat/products-data`. Hiện tại:

- Dữ liệu sản phẩm đã được tách thành file JavaScript riêng.
- Trang danh sách sản phẩm đã render dữ liệu động.
- Header đã tích hợp chức năng tìm kiếm.
- Các trang có HTML/CSS và JavaScript riêng.

Cấu trúc chính:

```text
docs/
  ui-design.md
frontend/
  css/
  images/
  js/
    components/
    data/
    pages/
    services/
    utils/
  cart.html
  products.html
  product-detail.html
  index.html
  about.html
  booking.html
  staff.html
AGENTS.md
README.md
```

Không xây dựng lại website, thay đổi cấu trúc dữ liệu sản phẩm hoặc viết lại chức năng đã hoàn thành.

## 2. Phân tích trước khi code

**Bắt buộc đọc và kiểm tra trước khi chỉnh sửa:**

Tài liệu:

- `docs/ui-design.md`
- `AGENTS.md` và các tài liệu liên quan nếu cần.

Các file:

- `frontend/js/data/products.js`
- `frontend/js/services/cart.js` (nếu đã tồn tại)
- `frontend/js/utils/format.js`
- `frontend/js/components/header.js`
- `frontend/js/components/render-products.js`
- `frontend/js/pages/products-page.js`
- JavaScript của trang chi tiết sản phẩm.
- `frontend/cart.html`, `products.html`, `product-detail.html`, `index.html`.
- CSS liên quan.

Xác định:

1. Cấu trúc dữ liệu sản phẩm, ID, tên, hình ảnh và giá.
2. Cách các nút thêm giỏ hàng và options đang hoạt động.
3. Giao diện hiện tại của trang giỏ hàng.
4. Cách nhúng JavaScript và thứ tự tải file.
5. Header đã có `id="cart-count"` chưa.
6. Các hàm có thể tái sử dụng.

**Không tự giả định tên biến, hàm, ID, đường dẫn hoặc cấu trúc dữ liệu.** Nếu thiếu thông tin quan trọng, hãy hỏi tôi trước khi triển khai.

## 3. Yêu cầu chức năng

### 3.1. Quản lý dữ liệu

Sử dụng `localStorage` với khóa `cart`.

Quy tắc:

- Chỉ `frontend/js/services/cart.js` được phép đọc/ghi localStorage liên quan đến giỏ hàng.
- Các file khác phải gọi hàm từ `cart.js`.
- Dữ liệu được duy trì khi reload hoặc chuyển trang.
- Nếu dữ liệu trống hoặc JSON lỗi, trả về `[]`, không làm website crash.

Cấu trúc mỗi dòng giỏ hàng:

```javascript
{
  key,
  id,
  quantity,
  options,
  unitPrice
}
```

Chỉ lưu các trường trên, không lưu tên hoặc hình ảnh. Khi render, lấy thông tin sản phẩm từ `products.js` thông qua ID.

Phân biệt sản phẩm theo ID và options:

- Cùng ID, cùng options: tăng quantity.
- Cùng ID, khác options: tạo dòng riêng.

### 3.2. Các hàm bắt buộc trong `cart.js`

Triển khai các hàm sau, đảm bảo tương thích với quy ước hiện tại của nhóm:

| Hàm                                           | Chức năng                                                                                         |
| --------------------------------------------- | ------------------------------------------------------------------------------------------------- |
| `loadCart()`                                  | Đọc dữ liệu, xử lý JSON lỗi và trả về `[]` nếu không hợp lệ.                                      |
| `saveCart(cart)`                              | Lưu dữ liệu giỏ hàng.                                                                             |
| `addToCart(id, quantity, options, unitPrice)` | Thêm sản phẩm, gộp dòng trùng, tự lấy giá nếu không truyền `unitPrice`, từ chối ID không tồn tại. |
| `updateQuantity(key, quantity)`               | Cập nhật số lượng, xóa dòng nếu quantity < 1.                                                     |
| `removeFromCart(key)`                         | Xóa đúng dòng theo key.                                                                           |
| `clearCart()`                                 | Xóa toàn bộ giỏ hàng.                                                                             |
| `getCartCount()`                              | Tính tổng quantity, không phải số dòng.                                                           |
| `getCartTotal()`                              | Tính tổng `unitPrice × quantity`.                                                                 |
| `updateCartBadge()`                           | Cập nhật `#cart-count`, không gây lỗi nếu phần tử không tồn tại.                                  |

Mọi thao tác làm thay đổi giỏ hàng phải lưu dữ liệu và cập nhật badge phù hợp.

### 3.3. Tích hợp header

Trong `frontend/js/components/header.js`:

- Bổ sung gọi `updateCartBadge()` ở cuối file theo ghi chú của leader.
- Đảm bảo badge cập nhật khi trang tải.
- Không xóa hoặc ghi đè chức năng tìm kiếm.
- Tránh đăng ký `DOMContentLoaded` trùng lặp.
- Badge phải đồng bộ trên tất cả trang có header.

### 3.4. Tích hợp thêm sản phẩm

**Trang `products.html`:**

- Nút thêm giỏ hàng gọi `addToCart()`.
- Không ảnh hưởng nút xem chi tiết và chức năng hiện có.

**Trang `product-detail.html`:**

- Lấy đúng ID, giá và options của sản phẩm.
- Truyền đúng options nếu có.
- Không có options thì sử dụng giá trị phù hợp với quy ước của nhóm.

Nếu cần sửa file ngoài phạm vi leader giao, hãy giải thích lý do và phạm vi thay đổi trước.

## 4. Yêu cầu chất lượng

- Sử dụng Vanilla JavaScript, không thêm framework/thư viện.
- Tuân thủ coding convention và cấu trúc hiện tại.
- Ưu tiên tái sử dụng, tránh trùng lặp logic.
- Không tạo nhiều nơi quản lý giỏ hàng.
- Không thao tác localStorage ngoài `cart.js`.
- Không phá vỡ chức năng tìm kiếm, CSS hoặc các tính năng hiện có.
- Không tạo file mới nếu không thực sự cần thiết.
- Xử lý dữ liệu thiếu, sai định dạng và sản phẩm không tồn tại.
- Không để phát sinh lỗi JavaScript trên Console.

## 5. Quy trình triển khai

**Bước 1: Phân tích**

Đọc tài liệu, kiểm tra repository và xác định phương án tích hợp. Chưa chỉnh sửa code.

**Bước 2: Triển khai**

## 6. Đầu ra

Cung cấp kết quả theo cấu trúc:

1. **Code triển khai:** Ghi rõ vị trí cần thêm/thay thế và cung cấp code hoàn chỉnh cho từng vị trí.
2. **Chức năng hoàn thành:** Đối chiếu với yêu cầu.
3. **Lưu ý tích hợp:** Những thay đổi có thể ảnh hưởng đến thành viên khác.
````
### Nhật ký của Phạm Bảo Ngọc
#### B2-PBN-01 – Xây dựng danh sách sản phẩm (products.html)
- **Công cụ:** Claude
- **Bước đề bài:** Bước 5 (Mục 6) Xây dựng trang danh sách sản phẩm
- **Mục đích:** Hoàn thiện danh sách 7 dịch vụ + 8 sản phẩm bán kèm; lưới 4/2/1 cột ở 1366/768/390 px; thẻ cao đều; ảnh có alt; hover/focus; không dùng JavaScript, framework CSS hay backend; chỉ sửa phần cần thiết.

**Prompt (nguyên văn):**

````text
Nhóm tôi đang xây dựng trang products.html cho cửa hàng thương mại điện tử.

HTML hiện tại:
<!DOCTYPE html>
<html lang="vi">
<head>
  <meta charset="UTF-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>Dịch vụ &amp; Sản phẩm – PawCare (wireframe)</title>
  <link rel="stylesheet" href="css/style.css">
</head>
<body>

  <!-- ===== HEADER (giống hệt ở 4 trang, chỉ khác aria-current) ===== -->
  <header class="site-header">
    <div class="container header-inner">
      <!-- Logo vuông thật + chữ PawCare (alt rỗng vì đã có chữ PawCare bên cạnh) -->
      <a class="logo" href="index.html">
        <img class="logo-img" src="images/logo/logo-icon.png" alt="" width="40" height="40">
        PawCare
      </a>

      <!-- Menu chính: 3 liên kết -->
      <nav class="main-nav" aria-label="Menu chính">
        <ul class="nav-list">
          <li><a href="index.html">Trang chủ</a></li>
          <li><a href="products.html" aria-current="page">Dịch vụ &amp; Sản phẩm</a></li>
          <li><a href="about.html">Giới thiệu</a></li>
        </ul>
      </nav>

      <!-- Ô tìm kiếm: chỉ là giao diện, không có form gửi dữ liệu -->
      <div class="search" role="search">
        <label for="search-input">Tìm kiếm</label>
        <!-- Icon kính lúp (Lucide "search"), kế thừa màu từ CSS qua currentColor -->
        <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
          <circle cx="11" cy="11" r="8"></circle>
          <path d="m21 21-4.3-4.3"></path>
        </svg>
        <input id="search-input" type="search" placeholder="Tìm dịch vụ, sản phẩm">
      </div>

      <!-- Nút Đặt lịch dẫn tới trang danh sách -->
      <a class="btn btn-primary header-btn" href="booking.html">
        <!-- Icon lịch (Lucide "calendar") -->
        <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
          <path d="M8 2v4"></path>
          <path d="M16 2v4"></path>
          <rect width="18" height="18" x="3" y="4" rx="2"></rect>
          <path d="M3 10h18"></path>
        </svg>
        Đặt lịch
      </a>

      <!-- Biểu tượng giỏ hàng (Lucide "shopping-cart"), chưa xử lý nghiệp vụ -->
      <div class="cart-box" role="img" aria-label="Giỏ hàng">
        <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
          <circle cx="8" cy="21" r="1"></circle>
          <circle cx="19" cy="21" r="1"></circle>
          <path d="M2.05 2.05h2l2.66 12.42a2 2 0 0 0 2 1.58h9.78a2 2 0 0 0 1.95-1.57l1.65-7.43H5.12"></path>
        </svg>
      </div>
    </div>
  </header>

  <main class="container">
    <!-- ===== GHI CHÚ WIREFRAME ===== -->
    <details class="wireframe-note">
      <summary>Ghi chú wireframe</summary>
      <p><strong>Mục đích:</strong> cho khách xem toàn bộ dịch vụ (chức năng chính) và sản phẩm bán kèm (phần phụ), rồi bấm vào trang chi tiết.</p>
      <ul>
        <li><strong>Thành phần:</strong> tiêu đề trang, phần Dịch vụ (7 thẻ), phần Sản phẩm bán kèm (8 thẻ).</li>
        <li><strong>Máy tính (1366px):</strong> lưới 4 cột.</li>
        <li><strong>Máy tính bảng (768px):</strong> lưới 2 cột.</li>
        <li><strong>Điện thoại (390px):</strong> lưới 1 cột.</li>
        <li>Thẻ trong cùng lưới cao đều nhau; nút "Xem chi tiết" luôn nằm ở đáy thẻ.</li>
        <li>⚠ Tên combo và danh sách sản phẩm đang chờ nhóm chốt.</li>
      </ul>
    </details>

    <!-- ===== TIÊU ĐỀ TRANG ===== -->
    <div class="page-head">
      <h1>Dịch vụ &amp; Sản phẩm</h1>
      <p class="page-desc">[mô tả ngắn cho trang danh sách]</p>
    </div>

    <!-- ===== DỊCH VỤ (7 thẻ) ===== -->
    <section class="section" aria-labelledby="services-title">
      <div class="section-head">
        <h2 id="services-title">Dịch vụ</h2>
      </div>

      <div class="grid grid-4">
        <article class="card">
          <div class="img-box" role="img" aria-label="Ảnh dịch vụ Tắm sấy">Ảnh dịch vụ</div>
          <h3 class="card-title">Tắm sấy</h3>
          <p class="card-price">[giá]</p>
          <a class="btn btn-outline card-action" href="product-detail.html" aria-label="Xem chi tiết Tắm sấy">Xem chi tiết</a>
        </article>

        <article class="card">
          <div class="img-box" role="img" aria-label="Ảnh dịch vụ Cắt tỉa tạo kiểu">Ảnh dịch vụ</div>
          <h3 class="card-title">Cắt tỉa tạo kiểu</h3>
          <p class="card-price">[giá]</p>
          <a class="btn btn-outline card-action" href="product-detail.html" aria-label="Xem chi tiết Cắt tỉa tạo kiểu">Xem chi tiết</a>
        </article>

        <article class="card">
          <div class="img-box" role="img" aria-label="Ảnh dịch vụ Vệ sinh tai">Ảnh dịch vụ</div>
          <h3 class="card-title">Vệ sinh tai</h3>
          <p class="card-price">[giá]</p>
          <a class="btn btn-outline card-action" href="product-detail.html" aria-label="Xem chi tiết Vệ sinh tai">Xem chi tiết</a>
        </article>

        <article class="card">
          <div class="img-box" role="img" aria-label="Ảnh dịch vụ Cắt móng">Ảnh dịch vụ</div>
          <h3 class="card-title">Cắt móng</h3>
          <p class="card-price">[giá]</p>
          <a class="btn btn-outline card-action" href="product-detail.html" aria-label="Xem chi tiết Cắt móng">Xem chi tiết</a>
        </article>

        <!-- ⚠ Tên combo chờ nhóm chốt -->
        <article class="card">
          <div class="img-box" role="img" aria-label="Ảnh dịch vụ Combo Tắm sấy, Vệ sinh tai, Cắt móng">Ảnh dịch vụ</div>
          <h3 class="card-title">Combo Tắm sấy + Vệ sinh tai + Cắt móng</h3>
          <p class="card-price">[giá]</p>
          <a class="btn btn-outline card-action" href="product-detail.html" aria-label="Xem chi tiết Combo Tắm sấy, Vệ sinh tai, Cắt móng">Xem chi tiết</a>
        </article>

        <article class="card">
          <div class="img-box" role="img" aria-label="Ảnh dịch vụ Combo Tắm sấy, Cắt tỉa">Ảnh dịch vụ</div>
          <h3 class="card-title">Combo Tắm sấy + Cắt tỉa</h3>
          <p class="card-price">[giá]</p>
          <a class="btn btn-outline card-action" href="product-detail.html" aria-label="Xem chi tiết Combo Tắm sấy, Cắt tỉa">Xem chi tiết</a>
        </article>

        <article class="card">
          <div class="img-box" role="img" aria-label="Ảnh dịch vụ Trọn gói">Ảnh dịch vụ</div>
          <h3 class="card-title">Trọn gói</h3>
          <p class="card-price">[giá]</p>
          <a class="btn btn-outline card-action" href="product-detail.html" aria-label="Xem chi tiết Trọn gói">Xem chi tiết</a>
        </article>
      </div>
    </section>

    <!-- ===== SẢN PHẨM BÁN KÈM (8 thẻ) ⚠ danh sách chờ nhóm chốt ===== -->
    <section class="section" aria-labelledby="products-title">
      <div class="section-head">
        <h2 id="products-title">Sản phẩm bán kèm</h2>
      </div>

      <div class="grid grid-4">
        <article class="card">
          <div class="img-box" role="img" aria-label="Ảnh sản phẩm Thức ăn hạt cho chó">Ảnh sản phẩm</div>
          <h3 class="card-title">Thức ăn hạt cho chó</h3>
          <p class="card-price">[giá]</p>
          <a class="btn btn-outline card-action" href="product-detail.html" aria-label="Xem chi tiết Thức ăn hạt cho chó">Xem chi tiết</a>
        </article>

        <article class="card">
          <div class="img-box" role="img" aria-label="Ảnh sản phẩm Thức ăn hạt cho mèo">Ảnh sản phẩm</div>
          <h3 class="card-title">Thức ăn hạt cho mèo</h3>
          <p class="card-price">[giá]</p>
          <a class="btn btn-outline card-action" href="product-detail.html" aria-label="Xem chi tiết Thức ăn hạt cho mèo">Xem chi tiết</a>
        </article>

        <article class="card">
          <div class="img-box" role="img" aria-label="Ảnh sản phẩm Pate cho mèo">Ảnh sản phẩm</div>
          <h3 class="card-title">Pate cho mèo</h3>
          <p class="card-price">[giá]</p>
          <a class="btn btn-outline card-action" href="product-detail.html" aria-label="Xem chi tiết Pate cho mèo">Xem chi tiết</a>
        </article>

        <article class="card">
          <div class="img-box" role="img" aria-label="Ảnh sản phẩm Snack thưởng cho chó">Ảnh sản phẩm</div>
          <h3 class="card-title">Snack thưởng cho chó</h3>
          <p class="card-price">[giá]</p>
          <a class="btn btn-outline card-action" href="product-detail.html" aria-label="Xem chi tiết Snack thưởng cho chó">Xem chi tiết</a>
        </article>

        <article class="card">
          <div class="img-box" role="img" aria-label="Ảnh sản phẩm Đồ gặm cho chó">Ảnh sản phẩm</div>
          <h3 class="card-title">Đồ gặm cho chó</h3>
          <p class="card-price">[giá]</p>
          <a class="btn btn-outline card-action" href="product-detail.html" aria-label="Xem chi tiết Đồ gặm cho chó">Xem chi tiết</a>
        </article>

        <article class="card">
          <div class="img-box" role="img" aria-label="Ảnh sản phẩm Vòng cổ và dây dắt">Ảnh sản phẩm</div>
          <h3 class="card-title">Vòng cổ và dây dắt</h3>
          <p class="card-price">[giá]</p>
          <a class="btn btn-outline card-action" href="product-detail.html" aria-label="Xem chi tiết Vòng cổ và dây dắt">Xem chi tiết</a>
        </article>

        <article class="card">
          <div class="img-box" role="img" aria-label="Ảnh sản phẩm Bát ăn">Ảnh sản phẩm</div>
          <h3 class="card-title">Bát ăn</h3>
          <p class="card-price">[giá]</p>
          <a class="btn btn-outline card-action" href="product-detail.html" aria-label="Xem chi tiết Bát ăn">Xem chi tiết</a>
        </article>

        <article class="card">
          <div class="img-box" role="img" aria-label="Ảnh sản phẩm Lược chải lông">Ảnh sản phẩm</div>
          <h3 class="card-title">Lược chải lông</h3>
          <p class="card-price">[giá]</p>
          <a class="btn btn-outline card-action" href="product-detail.html" aria-label="Xem chi tiết Lược chải lông">Xem chi tiết</a>
        </article>
      </div>
    </section>
  </main>

  <!-- ===== FOOTER (giống hệt ở 4 trang) ===== -->
  <footer class="site-footer">
    <div class="container">
      <p class="footer-brand">PawCare</p>

      <div class="footer-cols">
        <div>
          <h2 class="footer-title">Liên kết nhanh</h2>
          <ul class="footer-list">
            <li><a href="index.html">Trang chủ</a></li>
            <li><a href="products.html">Dịch vụ &amp; Sản phẩm</a></li>
            <li><a href="about.html">Giới thiệu</a></li>
          </ul>
        </div>

        <div>
          <h2 class="footer-title">Liên hệ</h2>
          <ul class="footer-list">
            <li>Địa chỉ: 279 Nguyễn Tri Phương, Phường Diên Hồng</li>
            <li>Hotline: 0123456789</li>
            <li>Email: pawcare@ueh.edu.st.vn</li>
          </ul>
        </div>

        <div>
          <h2 class="footer-title">Giờ mở cửa</h2>
          <p>8:00–19:00</p>
        </div>
      </div>

      <p class="copyright">© 2026 PawCare. [nội dung bản quyền]</p>
    </div>
  </footer>

</body>
</html>

CSS hiện tại:
/* =========================================================
   PawCare – WIREFRAME (độ chi tiết thấp)
   File CSS dùng chung cho cả 4 trang.
   Thứ tự đọc file:
     1. Biến CSS          6. Khung ảnh giả
     2. Nền tảng          7. Lưới và thẻ (card)
     3. Khung chứa        8. Riêng từng trang
     4. Header            9. Footer
     5. Nút và liên kết  10. Responsive (768px, 390px)
   Cách viết: "desktop trước" – kiểu mặc định dành cho 1366px,
   media query bên dưới ghi đè cho máy tính bảng và điện thoại.
   ========================================================= */

@import url("https://fonts.googleapis.com/css2?family=Nunito:wght@400;600;700&display=swap");
/* ---------- 1. BIẾN CSS ----------
   Muốn đổi bảng màu thật sau này: chỉ sửa giá trị ở đây. */
:root {
 /* Màu – theo docs/ui-design.md, mục 1 */
  --color-bg: #F8F9FA;             /* nền web */
  --color-card: #FFFFFF;           /* nền card, header, ô nhập */
  --color-surface: var(--color-card); /* nền khối phụ (docs chưa quy định riêng → dùng màu card) */
  --color-text: #212529;           /* chữ chính */
  --color-muted: #5C6570;          /* chữ phụ */
  --color-primary: #007A6E;        /* màu chính: liên kết, viền nút phụ */
  --color-primary-hover: #00665C;  /* hover, focus */
  --color-on-primary: #FFFFFF;     /* chữ đặt trên nền màu chính/hover */
  --color-accent: #FC7060;         /* nền nút chính */
  --color-logo: #00A090;           /* màu logo – chỉ dùng trang trí */
  --color-border: var(--color-muted); /* docs chưa quy định màu viền → dùng màu chữ phụ (≥ 3:1) */
  --color-placeholder: #D9D9D9;    /* TẠM: nền khung ảnh giả, xóa khi có ảnh thật */
  /* Màu bổ sung cho Header (docs chưa quy định → cần cập nhật docs) */
  --color-header-bg: #E8F5F3;      /* nền Header: teal nhạt (phương án B). A: var(--color-card), C: #FFF3F0 */
  --color-accent-hover: #EF6551;   /* hover nút Đặt lịch: cam đậm hơn một chút (chữ #212529 ≈ 4,9:1) */
  --color-focus-ring: #BFDEDB;     /* vầng sáng teal quanh ô tìm kiếm khi focus */
  --color-header-line: #B8DCD7;    /* đường kẻ dưới Header: teal nhạt, chỉ trang trí */
  --radius-pill: 999px;            /* bo tròn hoàn toàn cho ô tìm kiếm */
  /* Khoảng cách – luôn là bội của 8px */
  --space-1: 8px;
  --space-2: 16px;
  --space-3: 24px;
  --space-4: 32px;
  --space-6: 48px;
  --space-8: 64px;

  /* Chữ, bo góc, viền */
  --font-base: "Nunito", system-ui, sans-serif;
  --radius: 8px;                   /* nút, ô nhập */
  --radius-card: 12px;             /* card */
  --border-width: 2px;

  /* Chiều rộng tối đa của nội dung */
  --container-width: 1200px;
}


/* ---------- 2. NỀN TẢNG ---------- */

/* Tính width/height gồm cả padding và viền → dễ canh, tránh tràn ngang */
*,
*::before,
*::after {
  box-sizing: border-box;
}

html {
  -webkit-text-size-adjust: 100%;
}

body {
  margin: 0;
  font-family: var(--font-base);
  font-size: 1rem;              /* 16px */
  font-weight: 400;
  line-height: 1.5;
  color: var(--color-text);
  background-color: var(--color-bg);
}

img {
  max-width: 100%;
  height: auto;
}

button,
input {
  font: inherit;
}

h1,
h2,
h3 {
  margin: 0 0 var(--space-2);
  line-height: 1.25;
  color: var(--color-text);
}

h1 { font-size: 2rem;    font-weight: 700; }  /* 32px */
h2 { font-size: 1.5rem;  font-weight: 700; }  /* 24px */
h3 { font-size: 1.25rem; font-weight: 600; }  /* 20px */

p {
  margin: 0 0 var(--space-2);
}

/* Liên kết chữ: màu chính (≈4,9:1 trên nền web), hover đổi màu + gạch dày hơn */
a {
  color: var(--color-primary);
  text-decoration-thickness: 1px;
  text-underline-offset: 4px;
}

a:hover {
  color: var(--color-primary-hover);
  text-decoration-thickness: 3px;
}

/* Focus bàn phím: dùng màu hover đậm (≈7:1) thay vì màu nhấn cam (chỉ ≈2,6:1) */
a:focus-visible,
button:focus-visible,
input:focus-visible,
summary:focus-visible {
  outline: 3px solid var(--color-primary-hover);
  outline-offset: 2px;
}


/* ---------- 3. KHUNG CHỨA ---------- */

/* Giữ nội dung ở giữa, không rộng quá 1200px */
.container {
  width: 100%;
  max-width: var(--container-width);
  margin: 0 auto;
  padding: 0 var(--space-3);
}

/* Mỗi khu nội dung lớn cách nhau đều */
.section {
  padding: var(--space-6) 0;
}

/* Dòng tiêu đề khu + liên kết "Xem tất cả" nằm cùng hàng (Flexbox) */
.section-head {
  display: flex;
  flex-wrap: wrap;               /* hẹp quá thì liên kết xuống dòng */
  justify-content: space-between;
  align-items: baseline;
  gap: var(--space-2);
  margin-bottom: var(--space-3);
}

.section-head h2 {
  margin: 0;
}

/* Khối "Ghi chú wireframe" (thẻ details, đóng sẵn) */
.wireframe-note {
  margin: var(--space-3) 0;
  padding: var(--space-2);
  background-color: var(--color-surface);
  border: var(--border-width) dashed var(--color-border);
  border-radius: var(--radius);
}

.wireframe-note summary {
  font-weight: 600;
  cursor: pointer;
}

.wireframe-note p,
.wireframe-note ul {
  margin: var(--space-1) 0 0;
}

.wireframe-note ul {
  padding-left: var(--space-3);
}


/* ---------- 4. HEADER ---------- */

.site-header {
  background-color: var(--color-header-bg);
  /* Đường kẻ mảnh 1px, chỉ trang trí */
  border-bottom: 1px solid var(--color-header-line);
}

/* Flexbox: xếp logo – menu – tìm kiếm – nút – giỏ hàng trên một hàng */
.header-inner {
  display: flex;
  flex-wrap: wrap;               /* cho phép xuống hàng ở màn hình nhỏ */
  align-items: center;
  gap: var(--space-2);
  padding-top: var(--space-2);
  padding-bottom: var(--space-2);
}

.logo {
  display: flex;
  align-items: center;
  gap: var(--space-1);
  font-size: 20px;
  font-weight: 700;
  color: var(--color-primary);
  text-decoration: none;
}

.logo:hover {
  color: var(--color-primary-hover);
}

.logo-img {
  display: block;
  width: 40px;
  height: 40px;
  object-fit: contain;
}

/* Menu chiếm phần trống còn lại, đẩy ô tìm kiếm sang phải */
.main-nav {
  flex: 1;
}

.nav-list {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-1);
  margin: 0;
  padding: 0;
  list-style: none;
}

/* Viền trong suốt có sẵn → hover chỉ đổi màu, không đổi kích thước */
.nav-list a {
  display: block;
  padding: var(--space-1) var(--space-2);
  color: var(--color-text);
  text-decoration: none;
  border: var(--border-width) solid transparent;
  border-radius: var(--radius);
  transition: color 0.2s ease, background-color 0.2s ease, border-color 0.2s ease;
}

.nav-list a:hover {
  color: var(--color-primary-hover);
  background-color: var(--color-card);
  border-color: var(--color-primary-hover);
}

/* Trang hiện tại: bắt cả aria-current="page" và "true". Đặt SAU :hover */
.nav-list a[aria-current] {
  color: var(--color-primary);
  background-color: var(--color-card);
  border-color: var(--color-primary);
}

/* Ô tìm kiếm – chỉ là giao diện.
   .search là khung định vị: icon kính lúp nằm tuyệt đối bên trái ô nhập. */
.search {
  position: relative;
  display: flex;
  align-items: center;
}

/* Nhãn chỉ dành cho trình đọc màn hình (icon + placeholder đã đủ nghĩa với mắt thường) */
.search label {
  position: absolute;
  width: 1px;
  height: 1px;
  margin: -1px;
  padding: 0;
  overflow: hidden;
  clip: rect(0, 0, 0, 0);
  white-space: nowrap;
  border: 0;
}

.search svg {
  position: absolute;
  top: 50%;
  left: var(--space-2);
  width: 20px;
  height: 20px;
  color: var(--color-muted);
  transform: translateY(-50%);
  pointer-events: none;          /* bấm vào icon vẫn rơi vào ô nhập */
  transition: color 0.2s ease;
}

.search input {
  width: 240px;
  min-height: 40px;
  padding: 0 var(--space-2) 0 var(--space-6);  /* chừa chỗ cho icon bên trái */
  font: inherit;
  color: var(--color-text);
  background-color: var(--color-card);
  border: 1px solid var(--color-border);
  border-radius: var(--radius-pill);
  -webkit-appearance: none;      /* Safari: cho phép bo tròn ô type="search" */
  appearance: none;
  transition: border-color 0.2s ease, box-shadow 0.2s ease;
}

.search input::placeholder {
  color: var(--color-muted);
  opacity: 1;
}

.search input:hover {
  border-color: var(--color-primary);
}

/* Focus: viền đậm thêm 1px + vầng sáng teal. Không đổi kích thước ô.
   outline trong suốt vẫn hiện ở chế độ High Contrast của Windows. */
.search input:focus-visible {
  border-color: var(--color-primary-hover);
  outline: 2px solid transparent;
  outline-offset: 2px;
  box-shadow: 0 0 0 1px var(--color-primary-hover),
              0 0 0 4px var(--color-focus-ring);
}

.search:focus-within svg {
  color: var(--color-primary-hover);
}

/* Nút Đặt lịch: icon lịch + chữ, canh giữa theo chiều dọc */
.header-btn {
  gap: var(--space-1);
}

.header-btn svg {
  flex-shrink: 0;
  width: 20px;
  height: 20px;
}

/* Biểu tượng giỏ hàng (chưa có nghiệp vụ) */
.cart-box {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 40px;
  height: 40px;
  color: var(--color-primary);
  background-color: var(--color-card);
  border: 1px solid var(--color-border);
  border-radius: var(--radius);
}

.cart-box svg {
  width: 20px;
  height: 20px;
}
/* Người dùng bật "giảm chuyển động" → tắt hiệu ứng chuyển màu */
@media (prefers-reduced-motion: reduce) {
  .btn,
  .nav-list a,
  .search svg,
  .search input {
    transition: none;
  }
}


/* ---------- 5. NÚT ---------- */

.btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 40px;
  padding: var(--space-1) var(--space-3);
  font: inherit;
  font-weight: 600;
  text-align: center;
  text-decoration: none;
  border: var(--border-width) solid var(--color-primary);
  border-radius: var(--radius);
  cursor: pointer;  
  transition: color 0.2s ease, background-color 0.2s ease, border-color 0.2s ease;
}

/* Nút chính: nền nhấn cam, chữ tối (≈5,7:1). Hover: nền #00665C, chữ trắng */
.btn-primary {
  color: var(--color-text);
  background-color: var(--color-accent);
  border-color: var(--color-accent);
}

.btn-primary:hover {
  color: var(--color-on-primary);
  background-color: var(--color-primary-hover);
  border-color: var(--color-primary-hover);
}

/* Nút phụ: nền trắng, viền + chữ màu chính. Hover: nền #00665C, chữ trắng */
.btn-outline {
  color: var(--color-primary);
  background-color: var(--color-card);
  border-color: var(--color-primary);
}

.btn-outline:hover {
  color: var(--color-on-primary);
  background-color: var(--color-primary-hover);
  border-color: var(--color-primary-hover);
}

/* Docs: nút phụ khi focus có vòng viền 2px */
.btn-outline:focus-visible {
  outline-width: var(--border-width);
}

/* Nút to, dễ bấm (trang chi tiết) */
.btn-large {
  width: 100%;
  max-width: 320px;
  min-height: 56px;
  padding: var(--space-2) var(--space-4);
  font-size: 18px;
}


/* ---------- 6. KHUNG ẢNH GIẢ ---------- */

/* Khung xám có nhãn, thay cho ảnh thật */
.img-box {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 100%;
  aspect-ratio: 4 / 3;          /* giữ tỉ lệ khung dù rộng hẹp thế nào */
  padding: var(--space-1);
  font-size: 14px;
  text-align: center;
  color: var(--color-text);
  background-color: var(--color-placeholder);
  border: var(--border-width) dashed var(--color-border);
  border-radius: var(--radius);
}

.img-box-wide {
  aspect-ratio: 16 / 10;        /* banner, ảnh chính */
}

.img-box-square {
  aspect-ratio: 1 / 1;          /* ảnh nhỏ (thumbnail) */
}


/* ---------- 7. LƯỚI VÀ THẺ ---------- */

/* CSS Grid cho danh sách thẻ.
   minmax(0, 1fr): cột co lại được, chữ dài không làm tràn ngang. */
.grid {
  display: grid;
  gap: var(--space-3);
}

.grid-4 {
  grid-template-columns: repeat(4, minmax(0, 1fr));
  grid-auto-rows: 1fr;          /* mọi hàng cao bằng hàng cao nhất → thẻ cao đều */
}

.grid-3 {
  grid-template-columns: repeat(3, minmax(0, 1fr));
}

/* Thẻ dịch vụ / sản phẩm: nền trắng, bo góc 12px */
.card {
  display: flex;
  flex-direction: column;
  gap: var(--space-1);
  padding: var(--space-2);
  background-color: var(--color-card);
  border: 1px solid var(--color-border);
  border-radius: var(--radius-card);
}

.card-title {
  margin: 0;
  overflow-wrap: anywhere;      /* tên dài thì xuống dòng, không tràn */
}

.card-price {
  margin: 0;
  color: var(--color-muted);
}

/* margin-top: auto đẩy nút xuống đáy thẻ → các nút thẳng hàng */
.card-action {
  margin-top: auto;
}

/* Ô "Vì sao chọn PawCare", ô "Giá trị" */
.feature-box {
  padding: var(--space-3);
  background-color: var(--color-surface);
  border: var(--border-width) solid var(--color-border);
  border-radius: var(--radius);
}

.feature-box p {
  margin: 0;
  color: var(--color-muted);
}


/* ---------- 8. RIÊNG TỪNG TRANG ---------- */

/* 8.1 Trang chủ – Banner: Grid 2 cột (chữ trái, ảnh phải) */
.hero {
  padding: var(--space-8) 0;
  background-color: var(--color-surface);
}

.hero-inner {
  display: grid;
  grid-template-columns: 1fr 1fr;
  align-items: center;
  gap: var(--space-4);
}

.hero-title {
  font-size: 40px;
}

.hero-text {
  font-size: 18px;
  color: var(--color-muted);
}

.more-link {
  margin: var(--space-3) 0 0;
}

/* 8.2 Danh sách – tiêu đề trang */
.page-head {
  padding-top: var(--space-2);
}

.page-desc {
  color: var(--color-muted);
}

/* 8.3 Chi tiết – Grid 2 cột: ảnh trái, thông tin phải */
.back-link {
  display: inline-block;
  margin-bottom: var(--space-3);
}

.detail {
  display: grid;
  grid-template-columns: 1fr 1fr;
  align-items: start;
  gap: var(--space-6);
}

.gallery {
  display: flex;
  flex-direction: column;
  gap: var(--space-2);
}

.thumbs {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: var(--space-2);
}

.detail-info {
  display: flex;
  flex-direction: column;
  gap: var(--space-4);
}

.detail-info h2 {
  margin-bottom: var(--space-1);
}

.detail-price {
  font-size: 24px;
  font-weight: 700;
}

/* Danh sách thuộc tính / liên hệ: Grid 2 cột (nhãn – giá trị) */
.attr-list {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: var(--space-1) var(--space-3);
  margin: 0;
}

.attr-list dt {
  font-weight: 600;
}

.attr-list dd {
  margin: 0;
}

/* Bảng giá: nếu quá hẹp thì cuộn trong khung, trang không tràn ngang */
.table-wrap {
  overflow-x: auto;
}

.price-table {
  width: 100%;
  border-collapse: collapse;
}

.price-table caption {
  padding-bottom: var(--space-1);
  text-align: left;
  color: var(--color-muted);
}

.price-table th,
.price-table td {
  padding: var(--space-1) var(--space-2);
  text-align: left;
  border: 1px solid var(--color-border);
}

.price-table thead th {
  background-color: var(--color-surface);
}

/* 8.4 Giới thiệu – Grid 2 cột: chữ trái, ảnh phải */
.about-intro {
  display: grid;
  grid-template-columns: 3fr 2fr;
  align-items: start;
  gap: var(--space-4);
}

.about-text {
  display: flex;
  flex-direction: column;
  gap: var(--space-3);
}

.about-text p {
  margin: 0;
}

/* Khối kêu gọi "Đặt lịch" */
.cta-box {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  align-items: center;
  gap: var(--space-2);
  padding: var(--space-4);
  background-color: var(--color-surface);
  border: var(--border-width) solid var(--color-border);
  border-radius: var(--radius);
}

.cta-title {
  margin: 0;
  font-size: 20px;
}


/* ---------- 9. FOOTER ---------- */

.site-footer {
  margin-top: var(--space-8);
  padding: var(--space-6) 0 var(--space-3);
  background-color: var(--color-surface);
  border-top: var(--border-width) solid var(--color-border);
}

.footer-brand {
  margin-bottom: var(--space-3);
  font-size: 20px;
  font-weight: 700;
  color: var(--color-primary);
}

/* Grid 3 cột: Liên kết nhanh – Liên hệ – Giờ mở cửa */
.footer-cols {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: var(--space-4);
}

.footer-title {
  margin-bottom: var(--space-1);
  font-size: 16px;
  font-weight: 700;
}

.footer-list {
  display: flex;
  flex-direction: column;
  gap: var(--space-1);
  margin: 0;
  padding: 0;
  list-style: none;
}

.site-footer p {
  margin: 0;
}

.copyright {
  margin-top: var(--space-4);
  padding-top: var(--space-2);
  font-size: 14px;
  color: var(--color-muted);
  border-top: 1px solid var(--color-border);
}


/* ---------- 10. RESPONSIVE ---------- */

/* 10.1 MÁY TÍNH BẢNG (mốc kiểm tra: 768px) */
@media (max-width: 1023px) {
  /* Menu xuống hàng thứ hai, chiếm hết chiều ngang */
  .main-nav {
    order: 5;
    flex-basis: 100%;
  }

  /* Ô tìm kiếm, nút, giỏ hàng dồn sang phải ở hàng một */
  .search {
    margin-left: auto;
  }

  /* 4 cột → 2 cột */
  .grid-4 {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .hero-title {
    font-size: 32px;
  }

  .detail {
    gap: var(--space-4);
  }

  .about-intro {
    grid-template-columns: 1fr 1fr;
  }
}

/* 10.2 ĐIỆN THOẠI (mốc kiểm tra: 390px) */
@media (max-width: 599px) {
  .container {
    padding: 0 var(--space-2);
  }

  /* Header 3 hàng: [logo ... Đặt lịch, giỏ] / [tìm kiếm] / [menu] */
  .header-btn {
    margin-left: auto;
  }

  .search {
    order: 4;
    flex-basis: 100%;
    margin-left: 0;
  }

  .search input {
    flex: 1;
    width: auto;
    min-width: 0;               /* cho phép ô nhập co lại, tránh tràn */
  }

  /* Mọi lưới thẻ → 1 cột */
  .grid-4,
  .grid-3 {
    grid-template-columns: 1fr;
  }

  .grid-4 {
    grid-auto-rows: auto;       /* 1 cột thì không cần ép cao đều */
  }

  /* Banner xếp dọc: chữ trên, ảnh dưới */
  .hero {
    padding: var(--space-6) 0;
  }

  .hero-inner {
    grid-template-columns: 1fr;
  }

  .hero-title {
    font-size: 28px;
  }

  /* Chi tiết: ảnh trên, thông tin dưới */
  .detail {
    grid-template-columns: 1fr;
  }

  .btn-large {
    max-width: none;
  }

  .about-intro {
    grid-template-columns: 1fr;
  }

  .cta-box {
    flex-direction: column;
    align-items: flex-start;
    padding: var(--space-3);
  }

  .footer-cols {
    grid-template-columns: 1fr;
  }
}

Danh sách sản phẩm:
## 1. Dịch vụ (Services)

| Tên dịch vụ | Giá đề xuất (VNĐ) | Đường dẫn hình ảnh (`src`) |
| :--- | :--- | :--- |
| Tắm sấy | 120.000 | images/services/tam-say.jpg |
| Cắt tỉa tạo kiểu | 200.000 | images/services/cat-tia.jpg |
| Vệ sinh tai | 40.000 | images/services/ve-sinh-tai.jpg |
| Cắt móng | 40.000 | images/services/cat-mong.jpg |
| Combo Tắm sấy + Vệ sinh tai + Cắt móng | 170.000 | images/services/combo-tam-tai-mong.jpg |
| Combo Tắm sấy + Cắt tỉa | 280.000 | images/services/combo-tam-cat-tia.jpg |
| Trọn gói | 350.000 | images/services/combo-tron-goi.jpg |

## 2. Sản phẩm bán kèm (Products)

| Tên sản phẩm | Giá đề xuất (VNĐ) | Đường dẫn hình ảnh (`src`) |
| :--- | :--- | :--- |
| Thức ăn hạt cho chó | 150.000 | images/products/thucan-hat-cho.jpg |
| Thức ăn hạt cho mèo | 135.000 | images/products/thucan-hat-meo.jpg |
| Pate cho mèo | 25.000 | images/products/pate-meo.jpg |
| Snack thưởng cho chó | 45.000 | images/products/snack-cho.jpg |
| Đồ gặm cho chó | 35.000 | images/products/do-gam-cho.jpg |
| Vòng cổ và dây dắt | 85.000 | images/products/vongco-daydat.jpg |
| Bát ăn | 50.000 | images/products/bat-an.jpg |
| Lược chải lông | 65.000 | images/products/luoc-chai-long.jpg |

Hãy giúp nhóm hoàn thiện giao diện danh sách sản phẩm.

Yêu cầu:
1. Hiển thị ít nhất 8 sản phẩm.
2. Các thẻ sản phẩm có cấu trúc nhất quán.
3. Hình ảnh, tên và giá được trình bày rõ ràng.
4. Sử dụng CSS Grid hoặc Flexbox phù hợp.
5. Các sản phẩm có khoảng cách hợp lý.
6. Các nút xem chi tiết có liên kết phù hợp.
7. Có hover và focus khi cần thiết.
8. Có thể điều chỉnh số cột theo kích thước màn hình.

Giải thích vì sao chọn Grid hoặc Flexbox.
Chỉ sửa phần cần thiết.
Không dùng JavaScript, framework CSS hoặc dữ liệu backend.
````

- **Kết quả đạt được:**
  - `products.html`: thay khung ảnh giả bằng `<img>` (có `alt`, `width`/`height`, `loading="lazy"`), điền giá, đổi liên kết thành `product-detail.html?id=<slug>`, điền mô tả trang, thêm dòng nạp `css/products.css`.
  - `css/style.css`: giữ nguyên.
- **Giải thích chọn kỹ thuật:** Grid cho lưới thẻ (bố cục 2 chiều, đổi số cột theo breakpoint, `grid-auto-rows: 1fr` cho thẻ cao đều); Flexbox trong thẻ (xếp dọc, `margin-top: auto` đẩy giá và nút xuống đáy).
- **Kiểm tra:** Đã chạy thử bằng trình duyệt với ảnh tạm ở 1366/768/390 px: đúng 4/2/1 cột, thẻ cùng hàng cao bằng nhau, giá và nút thẳng hàng, không tràn ngang. 

#### B3-PBN-01 – Tích hợp tìm kiếm, lọc danh mục và sắp xếp giá

- **Công cụ:** Copilot SDK trong VS Code
- **Bước đề bài:** Buổi 3 – tích hợp chức năng tìm kiếm, lọc và sắp xếp trang danh sách.
- **Mục đích:** Bổ sung tìm kiếm theo tên, lọc danh mục và sắp xếp giá ở `frontend/products.html` mà không thay đổi dữ liệu gốc hoặc chức năng hiện có.

**Prompt (nguyên văn):**

```text
Website nhóm tôi đã có mảng products và hàm renderProducts(list) để hiển thị danh sách sản phẩm.
Hãy giúp nhóm tích hợp chức năng tìm kiếm, lọc và sắp xếp vào giao diện products.html
hiện có.

Yêu cầu:
1. Tìm kiếm theo tên sản phẩm.
2. Lọc theo danh mục.
3. Sắp xếp theo giá tăng dần và giảm dần.
4. Cho phép kết hợp nhiều điều kiện.
5. Cập nhật danh sách sau mỗi thao tác.
6. Hiển thị thông báo khi không có kết quả.
7. Không làm thay đổi dữ liệu products ban đầu.
8. Giữ nguyên phong cách giao diện của website nhóm.

Hãy:
- Kiểm tra các thành phần HTML hiện có.
- Xác định những phần cần bổ sung.
- Viết các hàm JavaScript riêng biệt.
- Giải thích cách các chức năng phối hợp với nhau.
- Đề xuất các trường hợp kiểm thử.

Không tạo trang web mới và không viết lại những phần đang hoạt động tốt.
```

- **Kết quả:** Giữ ô tìm kiếm hiện có; thêm điều khiển danh mục và sắp xếp, nối cả ba tiêu chí qua `applyFilters` và gọi `renderProducts` sau mỗi thao tác. Tạo danh mục từ dữ liệu ban đầu, lọc/sắp xếp trên bản sao; giữ thông báo không có kết quả và bổ sung CSS theo giao diện PawCare. Đã kiểm tra tìm kiếm, lọc danh mục, sắp xếp, kết hợp điều kiện và danh sách gốc.

### Nhật ký của Dương Thành Đạt
#### B2-TD-01 – Hoàn thiện nội dung trang giới thiệu (about.html)

- **Công cụ:** Claude
- **Bước đề bài:** Bước 6 (Mục 7.3–7.4), Phần B – Trang giới thiệu cửa hàng
- **Mục đích:** Viết nội dung 2 đoạn giới thiệu và 3 giá trị cho about.html, dựa trên README.md và bảng 4 điểm khác biệt đã chốt trong docx, không thêm thông tin kinh doanh mới.

**Prompt (nguyên văn):**

````text
Nhóm tôi đang xây dựng trang about.html cho cửa hàng thương mại điện tử.

Thông tin cửa hàng:
- Tên: PawCare
- Lĩnh vực: Spa, grooming chó mèo tại TP.HCM (dịch vụ chính), kèm bán thức ăn và phụ kiện thú cưng (phụ)
- Đối tượng khách hàng: Chủ nuôi chó mèo tại TP.HCM, chủ yếu dưới 45 tuổi, mới nuôi hoặc ít kinh nghiệm, hiện đặt lịch qua tin nhắn hoặc hotline
- Điểm nổi bật: (1) Đặt lịch theo giờ trống và chọn groomer, giữ chỗ 10 phút; (2) Báo giá tự động theo loài, cân nặng, độ dài lông; (3) Lộ trình chăm sóc theo hồ sơ từng bé; (4) Dịch vụ và sản phẩm chung một giỏ hàng
- HTML/CSS hiện tại: [dán mã about.html và phần .about-intro, .feature-box trong style.css]

Hãy giúp nhóm hoàn thiện trang giới thiệu.

Yêu cầu:
1. Nội dung được chia thành các phần rõ ràng.
2. Có tiêu đề, đoạn giới thiệu và hình ảnh phù hợp.
3. Bố cục dễ đọc, khoảng cách hợp lý.
4. Sử dụng HTML semantic khi phù hợp.
5. Phong cách nhất quán với các trang khác.
6. Có thể hiển thị tốt trên điện thoại.

Không tự tạo thông tin kinh doanh không có trong dữ liệu.
Chỉ cung cấp phần mã cần bổ sung hoặc chỉnh sửa.
Không sử dụng JavaScript hoặc framework CSS.
````

**Kết quả & kiểm tra:** AI đề xuất nội dung 2 đoạn giới thiệu và 3 giá trị; đối chiếu lại với README.md và bảng 4 điểm khác biệt trong docx trước khi dùng, không có thông tin bịa thêm ngoài dữ liệu nhóm đã chốt. Thông tin liên hệ giữ nguyên dạng placeholder vì cả nhóm chưa chốt.

#### B2-TD-02 – Rà soát toàn bộ website và đánh giá chất lượng mã nguồn (Bước 9)
 
- **Công cụ:** Claude
- **Bước đề bài:** Bước 9 (Mục 10.2 – Prompt 9A và Mục 10.4 – Prompt 9B)
- **Mục đích:** Lập danh sách kiểm thử cho bốn trang theo bảy tiêu chí của đề, rồi chọn hai vấn đề AI đề xuất để xác minh trong mã nguồn và quyết định có áp dụng hay không.
 
**Prompt 9A (nguyên văn):**
 
````text
Nhóm tôi đã hoàn thiện phiên bản Buổi 2 của website thương mại điện tử.
 
Dự án gồm:
- index.html
- products.html
- product-detail.html
- about.html
- css/style.css
- thư mục images
 
Đây là cấu trúc dự án và các đoạn mã cần kiểm tra:
PawCare/
├── index.html
├── products.html
├── product-detail.html
├── about.html
├── README.md
├── AI_USAGE_LOG.md
├── css/
│   └── style.css
├── images/
│   ├── logo/ (logo-full.png, logo-icon.png)
│   ├── pages/ (banner-trangchu.jpg, gioithieu-cuahang.jpg)
│   ├── products/ (8 ảnh: thucan-hat-cho, thucan-hat-meo, pate-meo, snack-cho, do-gam-cho, vongco-daydat, bat-an, luoc-chai-long)
│   └── services/ (11 ảnh: tam-say, tam-say-buoc-tam, tam-say-buoc-say, tam-say-hoan-thanh, tam-say-chitiet, cat-tia, cat-mong, ve-sinh-tai, combo-tam-tai-mong, combo-tam-cat-tia, combo-tron-goi)
└── docs/
    ├── ui-design.md
    ├── test-report.md
    └── screenshots/
 
Hãy giúp nhóm lập danh sách kiểm thử theo các tiêu chí:
1. Các trang có liên kết đúng không?
2. CSS có được áp dụng nhất quán không?
3. Hình ảnh có đường dẫn phù hợp không?
4. Danh sách sản phẩm có đủ ít nhất 8 sản phẩm không?
5. Các trang có bố cục hợp lý không?
6. Có lỗi responsive nào cần kiểm tra không?
7. Hover và focus có hoạt động phù hợp không?
 
Với mỗi lỗi, hãy nêu cách kiểm tra và hướng khắc phục.
Không khẳng định một lỗi đã tồn tại nếu chưa có bằng chứng.
Không viết lại toàn bộ dự án.
````
 
**Kết quả & kiểm tra (Prompt 9A):** Đối chiếu từng tiêu chí với mã nguồn trên nhánh chính và với kết quả kiểm thử trên Chrome (1366/768/390 px). Tiêu chí 1, 3, 4, 5, 6, 7 đạt: các href đều trỏ tới tệp hoặc vị trí neo có thật; 36 thẻ img dùng 22 tệp ảnh đều tồn tại; products.html có 8 thẻ sản phẩm và 7 thẻ dịch vụ. Tiêu chí 2 không đạt: products.html liên kết tới css/products.css nhưng tệp này chưa có trong repository. Kết quả ghi trong docs/test-report.md, mục 5.
 
**Prompt 9B (nguyên văn):**
 
````text
Tôi muốn đánh giá chất lượng mã HTML/CSS của dự án nhóm.
 
Đây là mã nguồn cần đánh giá:
[products.html, dòng 1-10]
<!DOCTYPE html>
<html lang="vi">
<head>
  <meta charset="UTF-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>Dịch vụ &amp; Sản phẩm – PawCare</title>
  <link rel="stylesheet" href="css/style.css">
  <!-- CSS riêng của trang danh sách: nạp SAU style.css để ghi đè khi cần -->
  <link rel="stylesheet" href="css/products.css">
</head>
 
[css/style.css, dòng 1033-1108]
@media (max-width: 599px) {
  .container {
    padding: 0 var(--space-2);
  }
 
  /* Header 3 hàng: [logo ... Đặt lịch, giỏ] / [tìm kiếm] / [menu] */
  .header-btn {
    margin-left: auto;
  }
 
  .search {
    order: 4;
    flex-basis: 100%;
    margin-left: 0;
  }
 
  .search input {
    flex: 1;
    width: auto;
    min-width: 0;               /* cho phép ô nhập co lại, tránh tràn */
  }
 
  /* Mọi lưới thẻ → 1 cột */
  .grid-4,
  .grid-3 {
    grid-template-columns: 1fr;
  }
 
  .grid-4 {
    grid-auto-rows: auto;       /* 1 cột thì không cần ép cao đều */
  }
 
  /* Banner xếp dọc: chữ trên, ảnh dưới */
  .hero {
    padding: var(--space-6) 0;
  }
 
  .hero-inner {
    grid-template-columns: minmax(0, 1fr);
  }
 
  .hero-title {
    font-size: 28px;
  }
 
  /* Chi tiết: ảnh trên, thông tin dưới */
  .detail {
    grid-template-columns: 1fr;
  }
 
  .btn-large {
    max-width: none;
  }
 
  .about-intro {
    grid-template-columns: 1fr;
  }
 
  .cta-box {
    flex-direction: column;
    align-items: flex-start;
    padding: var(--space-3);
  }
 
  .footer-cols {
    grid-template-columns: 1fr;
  }
    /* Hai nút banner xếp dọc, rộng hết màn hình */
  .hero-actions .btn {
    flex: 1 1 100%;
  }
    /* Banner mobile: khung cao hơn một chút để ảnh không quá nhỏ */
  .hero-img {
    aspect-ratio: 16 / 9;
  }
}
 
[css/style.css, dòng 1114-1173]
@media (max-width: 599px) {
  /* 1. Đảm bảo lề 2 bên của toàn bộ trang không bị chạm sát mép màn hình */
  .container {
    padding: 0 var(--space-2);         /* 16px lề an toàn 2 bên */
  }
 
  /* 2. Khung Header: Tạo khoảng trống lề trên và lề dưới */
  .site-header {
    padding-top: var(--space-2);       /* [THÊM MỚI] 16px lề trên cùng cho Header */
    padding-bottom: var(--space-2);    /* [THÊM MỚI] 16px lề dưới cùng cho Header */
  }
 
  .header-inner {
    padding-top: 0;                    /* [ĐÃ SỬA] Reset padding trong để tránh bị nhân đôi khoảng cách */
    padding-bottom: 0;
    gap: var(--space-2);               /* [THÊM MỚI] Giữ khoảng cách 16px giữa hàng nút, ô tìm kiếm và menu */
  }
 
  /* 3. Ô tìm kiếm: Tạo khoảng cách với hàng Logo */
  .search {
    order: 4;
    flex-basis: 100%;
    width: 100%;
    margin-top: var(--space-1);        /* [THÊM MỚI] Tạo cách 8px với hàng Logo phía trên */
    margin-left: 0;
  }
 
  .search input {
    flex: 1;
    width: 100%;
    min-width: 0;
  }
 
  /* 4. Menu Navigation: Sửa lỗi tràn viền và dính mép dưới */
  .nav-list {
    display: flex;
    flex-wrap: wrap;
    justify-content: flex-start;      /* Căn trái các mục menu */
    gap: var(--space-1);               /* Khoảng cách 8px giữa các ô menu */
    margin-top: var(--space-1);        /* [THÊM MỚI] Tạo cách 8px với ô tìm kiếm phía trên */
    margin-bottom: var(--space-1);     /* [THÊM MỚI] Tạo khoảng đệm 8px trút xuống trước đường kẻ dưới */
  }
 
  .nav-list a {
    padding: 6px 12px;                 /* [ĐÃ SỬA] Thu gọn padding để nút menu gọn gàng, vừa vặn */
    font-size: 14px;
  }
 
  /* 5. Khối tiêu đề trang (Giới thiệu PawCare): Tạo độ thở với Header */
  .page-head {
    padding-top: var(--space-4);       /* [ĐÃ SỬA] Tăng khoảng đệm trên từ 16px lên 32px */
    margin-bottom: var(--space-3);     /* Khoảng cách 24px phía dưới tiêu đề */
  }
 
  /* 6. Thẻ h1 "Giới thiệu PawCare" */
  .page-head h1 {
    margin-top: 0;
    margin-bottom: var(--space-2);     /* Khoảng cách giữa H1 và H2 "Về PawCare" */
  }
}
 
Hãy rà soát:
1. Cấu trúc HTML và việc sử dụng thẻ semantic.
2. Cách tổ chức CSS.
3. Cách dùng Grid/Flexbox.
4. Khả năng responsive.
5. Trạng thái hover/focus.
6. Những đoạn mã khó hiểu hoặc có thể đơn giản hóa.
 
Với mỗi vấn đề, hãy nêu:
- Đoạn mã liên quan.
- Lý do cần xem xét.
- Mức độ ưu tiên.
- Hướng khắc phục.
- Cách kiểm tra kết quả.
 
Không tự động sửa toàn bộ mã nguồn.
Phân biệt lỗi đã xác định được với vấn đề chỉ cần kiểm tra thêm.
Ưu tiên cách giải thích phù hợp với sinh viên mới học CSS3.
````
 
**Kết quả & kiểm tra (Prompt 9B):** Chọn hai vấn đề và xác minh trong mã nguồn:
1. products.html, dòng 9, liên kết tới css/products.css nhưng tệp chưa tồn tại. Mức ưu tiên cao. Quyết định: chưa áp dụng vì trang thuộc phần của Phạm Bảo Ngọc; chỉ ghi nhận.
2. css/style.css có hai khối `@media (max-width: 599px)` khai báo trùng .container, .search, .search input. Khối sau nằm sau nên giao diện vẫn đúng. Mức ưu tiên trung bình. Quyết định: chưa áp dụng vì đã quá hạn nộp, tránh sửa lớn tệp CSS dùng chung; ghi nhận để xử lý sau.
 
Cả hai vấn đề được ghi vào docs/test-report.md (mục 6) và phần "Hạn chế hiện tại" của README.md.

#### B3-TD-01 – Lập kế hoạch, rà soát và kiểm tra phần Đặt lịch khung giờ mô phỏng

- **Công cụ:** Claude
- **Bước đề bài:** Điểm đột phá 2 – Đặt lịch khung giờ mô phỏng (Issue #67); Bước 7 – Tích hợp, kiểm thử; Bước 8 – Hoàn thiện báo cáo (mục 2.9)
- **Mục đích:** Lập kế hoạch các việc được giao, rà soát lỗi bằng cách chạy thử thay vì chỉ đọc, viết dòng trạng thái mở cửa và gợi ý khung sườn mục 2.9 của báo cáo.

**Prompt (tóm lược nội dung yêu cầu, không phải nguyên văn):**

````text
Dựa trên đề bài Buổi 3 (PDF), bảng phân công (Excel) và quy ước của nhóm (file Word), hướng dẫn chi tiết các công việc của Dương Thành Đạt trong Buổi 3 trên repository của nhóm.

Sau đó rà soát kế hoạch qua nhiều vòng cho đến khi không còn lỗi. Ưu tiên mô phỏng code và kiểm tra chéo khi có thể, rồi gửi lại bản kế hoạch chi tiết từ đầu đến cuối.

#### B4-TD-01 – Viết mã cho Issue #111 (_Layout), #93 (F08) và #106 (F21)

- **Công cụ:** Claude
- **Bước đề bài:** Buổi 4 – Chuyển frontend sang MVC (#111); F08 Chọn giờ trống và giữ chỗ (#93); F21 Lập phiếu kết quả grooming (#106)
- **Mục đích:** Lấy mã mới nhất của nhóm, đọc ba issue giao cho Đạt và viết mã theo tiêu chí hoàn thành của từng issue, mỗi issue một nhánh tách từ main. Sau đó sửa theo kết quả chạy thử trên máy của Đạt.

**Prompt (viết lại có cấu trúc từ các yêu cầu thật trong phiên làm việc, không phải nguyên văn):**

````text
Lần 1 – Lấy mã và thực hiện issue
Vai trò: Bạn là lập trình viên ASP.NET Core MVC đang hỗ trợ Dương Thành Đạt (Nhóm 4, dự án PawCare).
Bối cảnh: Repository của nhóm là https://github.com/ngocdoan206/NHOM-4-PTUDTMDT-UEH. Mỗi chức năng là một issue có "Tiêu chí hoàn thành" và hạn riêng; quy ước làm việc nằm trong AGENTS.md và README.md.
Nhiệm vụ:
1. Lấy mã mới nhất của nhóm về.
2. Đọc các issue giao cho Đạt trong mục Issues (#111 bố cục chung, #93 F08, #106 F21).
3. Hỗ trợ viết mã từng issue theo đúng tiêu chí hoàn thành, mỗi issue một nhánh tách từ main.
Ràng buộc: Chỉ làm phần việc của Đạt, không sửa phần của thành viên khác; tính tiền và kiểm tra trùng lịch ở phía máy chủ; không đưa mật khẩu hay chuỗi kết nối vào repo; chú thích trong mã bằng tiếng Việt.
Đầu ra: Danh sách file đã thêm hoặc sửa, cách chạy và kiểm thử từng bước, các giới hạn còn tồn tại.

Lần 2 – Sửa theo kết quả chạy thử #111
Bối cảnh: Đã thực hiện chạy nhánh #111 và so sánh với bản hiện có trên repo (thư mục frontend/).
Vấn đề cần xử lý:
1. Trang chủ trống hơn nhiều so với bản trên repo, thiếu nội dung và trang trí.
2. Trang Giới thiệu bị tràn sang hai bên và còn thiếu so với bản trên repo.
3. Trang Đăng nhập hiển thị tiếng Anh thay vì tiếng Việt.
Nhiệm vụ: Xác định nguyên nhân từng vấn đề, sửa phần thuộc phạm vi #111, và với phần thuộc việc của người khác thì nêu rõ issue nào phụ trách.
Đầu ra: Nguyên nhân, file đã sửa, cách kiểm tra lại.

Lần 3 – Chốt phạm vi #111
Yêu cầu: Giữ nguyên trang trí và toàn bộ nội dung của repo; chỉ thực hiện phần chuyển sang MVC thuộc phạm vi issue #111, không mở rộng sang việc của issue khác.
Đầu ra: Trang chủ và Giới thiệu chuyển nguyên nội dung từ frontend/ sang Razor, kèm danh sách những gì cố ý không làm.
````

**Kết quả & kiểm tra (B4-TD-01):**
- **#111 (nhánh `feat/mvc-layout`):** `_Layout.cshtml` dùng header, footer, menu của frontend; CSS nạp theo thứ tự base → layout → components → pages → trang-tri; số lượng giỏ hàng lấy từ ViewComponent `CartCount`; menu có link tới đặt lịch, cửa hàng, giỏ hàng, tài khoản, Quản trị chỉ hiện với Admin. Trang chủ và trang Giới thiệu được chuyển nguyên nội dung từ `frontend/`.
  - Đã chạy `dotnet build` không lỗi, mở trang chủ, Giới thiệu và Đăng nhập; xem trang chủ ở 1366 / 768 / 390 px, header không vỡ, không tràn ngang.
  - Lỗi của AI được phát hiện khi chạy thử và đã sửa: trang Giới thiệu thiếu khung `container` nên tràn hai bên; thiếu dòng trạng thái mở cửa (`open-status.js`); header có thêm khu tài khoản nên menu bị xuống hàng ở màn hình rộng; trang chủ ban đầu chỉ là khung tạm, sau đó chuyển đủ nội dung từ `frontend/index.html`.
  - Không làm trong #111: việt hóa trang đăng nhập (F02), trang chủ động (F19), hình trang trí (#112).
- **#93 F08 (nhánh `feat/f08-gio-trong`):** `BookingService` tính giờ trống theo ca làm, giờ nghỉ, ngày nghỉ, thời lượng dịch vụ, lịch đã đặt (chừa 5 phút) và lịch đang được giữ; giữ chỗ 10 phút trong giao dịch có `UPDLOCK` trên dòng Groomer; `HoldCleanupService` mở lại giờ quá hạn.
  - Chạy thử bằng hai tài khoản: tài khoản thứ nhất giữ chỗ thành công (có đồng hồ đếm ngược 10 phút); tài khoản thứ hai không còn thấy các giờ trùng khung đã giữ (kể cả 5 phút đệm); sau khi bỏ giữ chỗ, các giờ đó hiện lại.
  - Chưa thử tự nhả chỗ sau 10 phút; giá tạm tính lấy từ giá hiện hành chờ F07.
- **#106 F21 (nhánh `feat/f21-phieu-ket-qua`):** Admin lập phiếu ở `/Admin/GroomingReports`; khách xem lịch sử ở `/GroomingHistory`.
  - Lỗi của AI được phát hiện khi chạy thử và đã sửa: (1) nhánh gọi `BookingRules` của F08 nên không build riêng được; (2) truy vấn nạp `Order.Appointments` bị lỗi vòng tham chiếu của Entity Framework nên trang Admin sập.
  - Thử: đổi trạng thái một lịch sang 5 bằng SQL (vì F15 chưa có), lập phiếu, để trống các ô bắt buộc (hiện lỗi tiếng Việt), lưu phiếu thành công (giờ lập khớp giờ Việt Nam), lịch chuyển sang "Phiếu đã lập gần đây".
  - Chưa thử trên giao diện: trang lịch sử của khách `/GroomingHistory` (cần hồ sơ bé của F03).
- **Quyết định của Đạt:** chỉ chuyển sang MVC đúng phạm vi #111 và giữ nguyên nội dung, trang trí của repo; mỗi PR giữ đúng phạm vi issue được giao; tự chạy `dotnet build` và thử từng bước trước khi mở PR.
- **Giới hạn:** công cụ AI không có .NET nên mọi lần biên dịch và chạy thử do Đạt thực hiện trên máy.

### Nhật ký của Nguyễn Thị Huỳnh Giao

### Nhật ký của Nguyễn Hoàng Bảo Nghi

### Nhật ký hỗ trợ triển khai F04–F06 (Codex)

#### 2026-12-06 – Chuyển danh mục, chi tiết và tìm kiếm sang Razor MVC

- **Công cụ:** OpenAI Codex (GPT-6)
- **Mục đích:** Thực hiện các yêu cầu F04, F05, F06 cho backend ASP.NET Core MVC; giữ nguyên frontend baseline và schema hiện tại.
- **Prompt (nguyên văn):** “vậy nên hãy làm theo các yêu cầu trên viết mã nguồn, bỏ qua file zip đi” (cùng đặc tả F04–F06 ở yêu cầu ngay trước đó).
- **Kết quả:** Bổ sung service truy vấn catalog, chuẩn hóa tìm kiếm tiếng Việt không dấu, view models, controller, danh sách/chi tiết, card dùng chung, trang chủ có dữ liệu nổi bật, bộ lọc kết hợp bằng query string, giá khuyến mãi và trạng thái kho, header/footer tiếng Việt.
- **Kiểm tra:** `dotnet build` thành công (0 lỗi, 0 cảnh báo); chạy ứng dụng với dữ liệu seed xác nhận trang chủ/danh sách/bộ lọc kết hợp/chi tiết/AccessDenied trả 200 và ID không tồn tại trả 404. Bộ lọc “thuc an + sản phẩm + mèo” chỉ trả thức ăn cho mèo.
- **Cập nhật giao diện theo yêu cầu tiếp:** Bỏ ô tìm kiếm khỏi vùng lọc; chuyển loại, danh mục, loài, đánh giá và khoảng giá thành checklist nhiều lựa chọn ở sidebar; đưa sắp xếp lên thanh kết quả với A–Z mặc định và đủ hai chiều giá/đánh giá/tên.
- **Prompt cập nhật (nguyên văn):** “Ở phần Lọc và tìm kiếm bỏ thanh TÌm kiếm; các bộ lọc Loại, Danh mục, Loài thú cưng, Đánh giá, Khoảng giá thành dạng checklist ở bên trái các dịch vụ & sản phẩm như ảnh … thanh sắp xếp bố trí như ảnh vs các option … (Sắp xếp A đến Z là mặc định).”
- **Kiểm tra cập nhật:** Build 0 lỗi/0 cảnh báo; HTTP smoke test danh sách và bốn tổ hợp filter/sort trả 200; xác nhận có 2 lựa chọn loại, 9 danh mục, 2 loài, 5 mức đánh giá, 5 khoảng giá, A–Z được chọn mặc định và không còn ô tìm kiếm trong sidebar.
- **Cập nhật F09 theo yêu cầu:** Thêm form thêm sản phẩm vào CartItem phía máy chủ, kiểm tra sản phẩm/tồn kho/số lượng, trang xem và xóa dòng giỏ, icon header và tính tạm tính bằng giá hiện hành từ database.
- **Prompt cập nhật (nguyên văn):** “Thêm Nút "Thêm vào giỏ hàng" trong các trang Chi tiết của sản phẩm, thêm icon Giỏ hàng vào header”
- **Kiểm tra F09:** Build 0 lỗi/0 cảnh báo; trang chủ và chi tiết trả 200, header có link giỏ, chi tiết sản phẩm khách chưa đăng nhập có liên kết đăng nhập, chi tiết dịch vụ không hiện nút thêm sản phẩm; `/Cart` chuyển khách chưa đăng nhập đến trang đăng nhập.
- **Giới hạn dữ liệu:** Model hiện tại không có trường thành phần sản phẩm hoặc quy trình spa chi tiết; không thêm cột/bảng hay tự tạo nội dung. Bảng tham khảo được dựng từ `SurchargeRule` hiện có.
- **Quyết định của nhóm:** Chưa ghi nhận; chờ nhóm rà soát thay đổi. Nhóm cần bổ sung dữ liệu nội dung sản phẩm/dịch vụ nếu muốn hiển thị thành phần và quy trình riêng cho từng mặt hàng.

# B2-CS-02 – # BỔ SUNG HIỆU ỨNG HOVER CHO WEBSITE PAWCARE

**Công cụ:** Claude

- **Bước đề bài:** Bước bổ sung giao diện (CSS) – Phần B, hoàn thiện trang giới thiệu cửa hàng.
- **Mục đích:** Bổ sung hiệu ứng hover cho các thành phần trên website PawCare, giúp giao diện sinh động hơn, tăng khả năng tương tác và duy trì sự đồng nhất với phong cách thiết kế hiện tại. Không làm thay đổi cấu trúc HTML hoặc các chức năng sẵn có.

## Prompt (nguyên văn):

```text
Nhóm tôi đang hoàn thiện giao diện website thương mại điện tử PawCare và muốn bổ sung hiệu ứng hover bằng CSS cho trang about.html.

Thông tin cửa hàng:
- Tên: PawCare.
- Lĩnh vực: Spa, grooming chó mèo tại TP.HCM (dịch vụ chính), kèm bán thức ăn và phụ kiện thú cưng (phụ).
- Đối tượng khách hàng: Chủ nuôi chó mèo tại TP.HCM, chủ yếu dưới 45 tuổi, mới nuôi hoặc ít kinh nghiệm, hiện đặt lịch qua tin nhắn hoặc hotline.
- Điểm nổi bật:
  (1) Đặt lịch theo giờ trống và chọn groomer, giữ chỗ 10 phút.
  (2) Báo giá tự động theo loài, cân nặng, độ dài lông.
  (3) Lộ trình chăm sóc theo hồ sơ từng bé.
  (4) Dịch vụ và sản phẩm chung một giỏ hàng.

Thông tin HTML/CSS hiện tại:

1. Các class bố cục trang giới thiệu:
- .about-intro: Grid 2 cột, tỷ lệ 3fr 2fr, chữ bên trái và ảnh bên phải, khoảng cách 32px.
- .about-text: Flexbox dạng cột, khoảng cách giữa các nội dung 24px.
- .about-img: Ảnh rộng 100%, tỷ lệ 3:2, object-fit: contain, bo góc 8px.
- .feature-box: Khối nội dung nền trắng, padding 24px, viền 2px, bo góc 8px.
- .cta-box: Khối kêu gọi đặt lịch, sử dụng Flexbox, nền trắng, padding 32px, viền và bo góc 8px.
- .cta-title: Tiêu đề khối kêu gọi đặt lịch, cỡ chữ 20px.

2. Các class dùng chung có thể bổ sung hover:
- .btn: Nút bấm chính và phụ, có hiệu ứng đổi màu khi hover.
- .card: Thẻ nội dung, nền trắng, bo góc 12px.
- .card-img: Hình ảnh trong thẻ, tỷ lệ 4:3.
- .nav-list a: Các liên kết điều hướng trên thanh menu.
- .cart-box: Biểu tượng giỏ hàng.

3. Bảng màu và kiểu chữ CSS:
- Màu chính: #007A6E.
- Màu hover: #00665C.
- Màu nhấn: #FC7060.
- Màu nền: #F8F9FA.
- Màu chữ chính: #212529.
- Màu chữ phụ: #5C6570.
- Font chữ: Nunito.
- Bo góc thông thường: 8px.
- Bo góc thẻ: 12px.

Yêu cầu:
1. Bổ sung hiệu ứng hover cho các thành phần phù hợp như nút bấm, thẻ nội dung, hình ảnh, liên kết và các khối giá trị.
2. Đối với nút bấm, có thể sử dụng hiệu ứng nâng nhẹ khi rê chuột, kết hợp thay đổi màu nền và box-shadow.
3. Đối với các thẻ nội dung và khối giá trị, tạo hiệu ứng nổi nhẹ để tăng khả năng nhận diện.
4. Đối với hình ảnh, có thể sử dụng hiệu ứng phóng to nhẹ nhưng không làm ảnh bị méo hoặc tràn khỏi khung.
5. Hiệu ứng chuyển động cần nhẹ nhàng, mượt mà, không quá nổi bật hoặc gây rối mắt.
6. Sử dụng transition để tạo sự chuyển đổi tự nhiên giữa trạng thái bình thường và hover.
7. Giữ nguyên màu sắc, font chữ, bố cục và phong cách thiết kế hiện tại của website.
8. Không làm thay đổi nội dung, cấu trúc HTML hoặc ảnh hưởng đến chức năng hiện có.
9. Đảm bảo giao diện vẫn hiển thị tốt trên máy tính bảng và điện thoại.
10. Có hỗ trợ prefers-reduced-motion để hạn chế chuyển động đối với người dùng có nhu cầu giảm hiệu ứng.

Không sử dụng JavaScript hoặc framework CSS.
Không tự ý tạo thêm màu sắc hoặc thay đổi thiết kế ban đầu.
Chỉ cung cấp phần mã CSS cần bổ sung hoặc chỉnh sửa, không viết lại toàn bộ file.
```

### [F03] Quản lý hồ sơ bé – Nghi (06/12/2026)
- **Công cụ AI:** ChatGPT
- **Mục đích sử dụng:** Hỗ trợ xây dựng chức năng CRUD hồ sơ thú cưng (`PetsController.cs`), các giao diện Razor Views (`Index.cshtml`, `Create.cshtml`, `Edit.cshtml`, `_PetFormFields.cshtml`), phân quyền theo chủ sở hữu (`OwnerId`) kết hợp xóa mềm (`IsActive = false`), và bộ liên kết `DecimalModelBinder` để nhận số thập phân cả dấu chấm lẫn dấu phẩy (`6.5` / `6,5`) trong môi trường `vi-VN`.
- **Kiểm chứng:** Đã đối chiếu kiểu dữ liệu với `Models/Pet.cs` của dự án, tự kiểm thử các kịch bản thêm, sửa, xóa và chặn truy cập trái phép trên trình duyệt, đồng thời khôi phục cấu hình SQL Server gốc trước khi đẩy lên GitHub.

### [F02] Đăng nhập & Đăng xuất – Nghi (06/12/2026)

* **Công cụ AI:** Claude AI
* **Mục đích sử dụng:** Hỗ trợ thiết lập môi trường .NET 10 để chạy thử trên GitHub Codespaces, xây dựng luồng xử lý đăng nhập và đăng xuất bằng ASP.NET Core Identity kết hợp `Session` (`AccountController.cs`), tạo giao diện trang đăng nhập tiếng Việt (`Login.cshtml`), và cập nhật thanh điều hướng (`_LoginPartial.cshtml`) hiển thị họ tên người dùng (`FullName`).
* **Kiểm chứng:** Đã rà soát toàn bộ mã nguồn, chạy thử nghiệm trực tiếp trên trình duyệt các kịch bản (sai thông tin báo lỗi tiếng Việt, đăng nhập thành công hiển thị lời chào, đăng xuất xóa phiên làm việc), và khôi phục cấu hình SQL Server chuẩn trước khi commit lên nhánh `feat/f02-dang-nhap`.

### [F01] Đăng ký tài khoản khách hàng – Nghi (06/12/2026)
- **Công cụ AI:** ChatGPT
- **Mục đích sử dụng:** Hỗ trợ xây dựng giao diện form đăng ký tiếng Việt (`Register.cshtml`), logic xử lý đăng ký và kiểm tra trùng Email bằng ASP.NET Core Identity (`Register.cshtml.cs`), biểu thức chính quy (Regex) kiểm tra SĐT di động Việt Nam 10 số (`03/05/07/08/09`), và Việt hóa thông báo lỗi.
- **Kiểm chứng:** Đã tự kiểm tra toàn bộ mã nguồn, chạy thử nghiệm trực tiếp các kịch bản kiểm thử trên trình duyệt và xác nhận dữ liệu băm mật khẩu trong cơ sở dữ liệu.


---

# GIAI ĐOẠN 3 – ASP.NET CORE MVC (13/11–14/12/2026)

Mã của giai đoạn này có dạng `B3-<chữ viết tắt>-<số>`. Các mục ghi trước đó trong file (B4-TD-01, B4-TH-01 đến 06, Báo cáo-HH-01 đến 04 và các mục F01–F04) được giữ nguyên; những mục dưới đây tóm lược lại theo một mẫu chung và bổ sung phần còn thiếu. Công việc và người thực hiện xác định theo lịch sử commit và Pull Request.

## Mục lục giai đoạn 3

| Mã | Ngày | Người | Công cụ | Việc | PR |
|---|---|---|---|---|---|
| B3-TN-01 | 20/11–09/12 | Ngọc | | Khung dự án, CSDL, VNPay, mã giảm giá, đánh giá, trang chủ | #83, #85, #124, #144, #146, #147 |
| B3-TN-02 | 12/12 | Ngọc | Claude (chốt quy tắc) → Claude Code | Tính giá theo phụ thu; đặt lịch nhiều bé (Bước 1, 2) | #160, #162 |
| B3-TN-03 | 11–13/12 | Ngọc | Claude → Claude Code | Đặt cọc và lỡ hẹn (Bước 3) | #165 |
| B3-TN-04 | 12–13/12 | Ngọc | Claude Code | Trang nội dung, Trợ lý, trang chủ mới (Bước 6, 7) | #166, #167, #168 |
| B3-TN-05 | 13/12 | Ngọc | | Sửa lỗi và gợi ý mã giảm giá | #169, #170 |
| B3-TN-06 | 13/12 | Ngọc | Claude (chẩn đoán, chốt phương án) → Claude Code (đóng gói, tối ưu) | Triển khai Somee và tối ưu tải | #171, #172, #173 |
| B3-TN-07 | 14/12 | Ngọc | Claude Code | Giỏ hàng trên điện thoại, khóa tài khoản, gợi ý tìm kiếm | |
| B3-TN-08 | 14/12 | Ngọc | Copilot SDK trong VS Code | Đối chiếu source code và sửa tài liệu thiết kế CSDL | |
| B4-TD-01 | 05–06/12 | Đạt | Claude Code | Khung giao diện MVC, F08, F21 (mục đã ghi ở trên) | #116, #117, #118 |
| B3-TD-02 | 12/12 | Đạt | | Giao diện quản trị, ảnh groomer | #156, #157, #159, #161 |
| B3-TD-03 | 12–13/12 | Đạt | | Mua hàng (Bước 5) | #163 |
| B3-BN-01 | 05–12/12 | Nghi | ChatGPT, Claude | F01, F02, F03, F23 | #114, #119, #121, #134 |
| B3-BN-02 | 12–13/12 | Nghi | Claude Code | Xác thực email bằng OTP (Bước 4) | #164 |
| B3-HH-01 | 07–09/12 | Hạnh | Claude | F09, F10, F12, F22 | #131, #132, #135 |
| B3-TH-01 | 09/11 | Hà | Gemini | Hàm tính giá dịch vụ bản frontend (price-calculator.js) | #76 |
| B3-TH-02 | 08–12/12 | Hà | ChatGPT | Hiệu ứng và responsive trên bản MVC | #139 |
| B3-TH-03 | 14/12 | Hà | ChatGPT | Rà soát tài liệu UI và chú thích mã nguồn | |
| B4-TH-01 | 08–09/12 | Hà | ChatGPT | Phân tích yêu cầu và triển khai hiệu ứng giao diện | #139 |
| B4-TH-02 | 08–09/12 | Hà | ChatGPT, công cụ tạo hình ảnh AI | Hình ảnh và thành phần trang trí giao diện | #139 |
| B4-TH-03 | 08–09/12 | Hà | ChatGPT | Rà soát và khắc phục lỗi giao diện | #139 |
| B4-TH-04 | 08–09/12 | Hà | ChatGPT | Kiểm thử responsive và giảm chuyển động | #139 |
| B4-TH-05 | 08–09/12 | Hà | ChatGPT | Rà soát repository và phương án tích hợp MVC | #139 |
| B4-TH-06 | 09/12 | Hà | ChatGPT | Tích hợp hiệu ứng vào MVC và kiểm thử theo góp ý PR | #139 |
| B3-PBN-02 | 06–09/12 | Phạm Bảo Ngọc | OpenAI Codex | F04, F05, F06 | #115 |
| B3-HG-01 | 07–09/12 | Giao | | F07, F13, F14, F15, F20 | #145 |

## Đoàn Thị Thu Ngọc

### B3-TN-01 – Nền tảng dự án, VNPay, mã giảm giá, đánh giá và trang chủ
Người thực hiện: Đoàn Thị Thu Ngọc · Thời gian: 20/11–09/12/2026 · PR: #83, #85, #124, #144, #146, #147

**Mục đích:** Dựng khung ASP.NET Core MVC, model và dữ liệu mẫu để cả nhóm làm song song, sau đó viết F11, F16, F18 và F19.

**Cách nhóm kiểm chứng:** PR #124 liệt kê bảy trường hợp tự thử VNPay (thành công, khách hủy, sửa dữ liệu trên đường dẫn, đơn đã thanh toán, khách khác truy cập…) kèm ảnh. F16 và F17 đạt 18/18 bước Playwright ngày 09/12 ([ket-qua.md](docs/testing/F16/ket-qua.md)).

### B3-TN-02 – Tính giá theo phụ thu và đặt lịch nhiều bé (Bước 1, 2)
Người thực hiện: Đoàn Thị Thu Ngọc · Thời gian: 12/12/2026 · Công cụ: Claude (chốt quy tắc) → Claude Code · PR: #160, #162

**Mục đích:** Dùng một cách tính giá cho báo giá, đặt lịch và lịch tại quầy; cho một lần đặt tối đa ba bé.

| AI đề xuất | Nhóm quyết định | Lý do |
|---|---|---|
| Chỉnh lại bảng giá | Giữ bảng giá hiện tại | Giá đã công bố, chỉ cần tính đúng |

**Cách nhóm kiểm chứng:** Test case TC02 và TC03 chạy ngày 14/12 cho giá báo đúng với bảng phụ thu ([TEST_PLAN.md](TEST_PLAN.md)).

### B3-TN-03 – Luồng đặt cọc và lỡ hẹn (Bước 3)
Người thực hiện: Đoàn Thị Thu Ngọc · Thời gian: 11–13/12/2026 · Công cụ: Claude (phân tích, chốt quy tắc) → Claude Code (lập trình) · PR: #165

**Mục đích:** Khách được đặt lịch ngay mà không cần tiệm xác nhận, nên cần cơ chế hạn chế khách giữ chỗ rồi không đến mà không làm khó khách đặt lần đầu.

**Yêu cầu gửi AI (tóm lược, đã biên tập cho rõ):** Phân tích cách các tiệm grooming xử lý khách không đến; đề xuất cơ chế hạn mức và đặt cọc theo số lần lỡ hẹn của tài khoản, tỷ lệ hoàn tiền theo thời điểm hủy; vẽ luồng để nhóm duyệt trước khi lập trình. Sau đó lập trình theo quy tắc đã chốt, dùng lại PricingService và BookingRules, chú thích tiếng Việt, chạy build và kiểm thử các trường hợp hủy trước khi báo xong.

| AI đề xuất | Nhóm quyết định | Lý do |
|---|---|---|
| Làm tròn tiền cọc lên nghìn | Không làm tròn | Giá dịch vụ là số tròn nghìn nên 20% luôn ra số nguyên |
| Gửi email để khách xác nhận lịch | Bỏ | Trái với mục tiêu đặt xong ngay, không chờ |
| Admin đánh dấu khách không đến bằng tay | Tự nhả lịch sau 15 phút chưa check-in | Giờ trống được trả lại cho khách khác kịp lúc |
| Đổi bảng giá cho dễ tính cọc | Giữ bảng giá hiện tại | Chỉ cần tính tiền đúng, không đổi giá đã công bố |

**Cách nhóm kiểm chứng:** Build 0 lỗi (còn cảnh báo NU1902 có từ trước). Kiểm thử bằng script có đối chiếu CSDL: đơn 810.000 ₫ thu cọc đúng 162.000 ₫; hủy trước khoảng 25 giờ, 5 giờ và 1 giờ lần lượt hoàn 100%, 50% và 0%; quá 15 phút chưa check-in thì tự chuyển Không đến; hoàn tác được; lịch kéo thả từ chối giờ trùng; URL VNPay sandbox mang đúng số tiền cọc.

### B3-TN-04 – Trang nội dung, Trợ lý PawCare và trang chủ mới (Bước 6, 7)
Người thực hiện: Đoàn Thị Thu Ngọc · Thời gian: 12–13/12/2026 · Công cụ: Claude Code · PR: #166, #167, #168

**Mục đích:** Trả lời sẵn các câu khách hay hỏi và hoàn thiện trang chủ, chân trang, trang chính sách.

**Yêu cầu gửi AI (tóm lược, đã biên tập cho rõ):** Dựng trang Hỏi đáp, bảy trang chính sách và chân trang mới, số liệu phải khớp trang Báo giá và Thanh toán. Viết Trợ lý trả lời theo giá và lịch thật bằng cách gọi lại service sẵn có, không dùng mô hình AI, giới hạn số yêu cầu và không để khách xem đơn của người khác.

| AI đề xuất | Nhóm quyết định | Lý do |
|---|---|---|
| Chỉ đưa FAQ và chính sách lên khi chức năng cọc đã gộp, vì trang đang mô tả điều hệ thống chưa làm | Cập nhật nội dung FAQ, chính sách và trang giữ chỗ cho khớp sau Bước 3–5 | Không hứa với khách điều web chưa làm |

**Cách nhóm kiểm chứng:** Kiểm tra bằng Chrome ở bước 6a: 21 liên kết menu và chân trang không lỗi 404, không tràn ngang trên 12 trang ở ba khổ, 8/8 ô phụ thu khớp trang Báo giá. Bước 7: giá Trợ lý trả lời khớp trang Báo giá 6/6, yêu cầu thứ 31 trong một phút bị chặn, tài khoản này không xem được đơn của tài khoản khác.

### B3-TN-05 – Sửa lỗi và gợi ý mã giảm giá
Người thực hiện: Đoàn Thị Thu Ngọc · Thời gian: 13/12/2026 · PR: #169, #170

**Mục đích:** Sửa các lỗi phát hiện sau đợt hoàn thiện và cho khách biết mã nào dùng được.

### B3-TN-06 – Triển khai Somee và tối ưu tải trang
Người thực hiện: Đoàn Thị Thu Ngọc · Thời gian: 13/12/2026 · Công cụ: Claude (chẩn đoán, chốt phương án) → Claude Code (đóng gói, tối ưu) · PR: #171, #172, #173

**Mục đích:** Đưa website chạy công khai và giảm dung lượng tải.

**Yêu cầu gửi AI (tóm lược, đã biên tập cho rõ):** Chuẩn bị bản publish lên Somee mà không lộ khóa bí mật; chẩn đoán lỗi khởi động và tốc độ tải trên máy chủ thật; đề xuất cách giảm dung lượng trang mà không đổi giao diện.

| AI đề xuất | Nhóm quyết định | Lý do |
|---|---|---|
| Cập nhật CSDL Somee bằng kết nối từ máy nhóm | Tự áp migration khi web khởi động ở Production | Mạng của nhóm chặn cổng 1433 |
| Nén cả HTML để tải nhanh hơn | Không nén HTML | Nén HTML làm mất phần quảng cáo Somee chèn vào trang |

**Cách nhóm kiểm chứng:** Chạy thử trên Somee sau mỗi lần tải lên; đo dung lượng tải trang chủ trước và sau tối ưu (3.374 KB → 593 KB); thử ô OTP và nút Trợ lý trên điện thoại khi có quảng cáo.

### B3-TN-07 – Sửa giỏ hàng trên điện thoại, khóa tài khoản và gợi ý tìm kiếm
Người thực hiện: Đoàn Thị Thu Ngọc · Thời gian: 14/12/2026 · Công cụ: Claude Code

**Mục đích:** Sửa lỗi giỏ hàng trên màn hình nhỏ, chặn dò mật khẩu và giúp khách tìm nhanh.

**Yêu cầu gửi AI (tóm lược, đã biên tập cho rõ):** Sửa lỗi giỏ hàng trên điện thoại; khóa tài khoản 15 phút sau 5 lần đăng nhập sai liên tiếp; gợi ý khi gõ ở ô tìm kiếm, tối đa 6 mục, từ 2 ký tự, tìm được khi không dấu.

**Cách nhóm kiểm chứng:** Build 0 lỗi, 25/25 unit test, kiểm tra 5 khổ màn hình, TC19 đạt.

### B3-TN-08 – Đồng bộ tài liệu thiết kế CSDL với source code
Người thực hiện: Đoàn Thị Thu Ngọc · Thời gian: 14/12/2026 · Công cụ: Copilot SDK trong VS Code

**Mục đích:** Xác định nội dung cần cập nhật trong `docs/database-design.md` để mô tả đúng hai nguồn dữ liệu và cách tính lộ trình chăm sóc hiện tại.

**Yêu cầu gửi AI (tóm lược, đã biên tập cho rõ):** So sánh tài liệu CSDL với model `BreedCareCycle`, seed `breed-care.json`, `CareBreeds.cs`, `CareService.cs` và luồng nạp dữ liệu; đề xuất và áp dụng sửa đổi chỉ trong tài liệu CSDL.

| AI đề xuất | Nhóm quyết định | Lý do |
|---|---|---|
| Ghi rõ bảng `BreedCareCycles` chỉ seed Poodle và chưa phải nguồn tính lộ trình hiện tại | Đồng ý sửa tài liệu | Phản ánh đúng trạng thái code, không giả định bảng đang được `CareService` sử dụng |
| Ghi rõ danh sách giống và chu kỳ theo nhóm lông nằm trong `CareBreeds.cs`, cách tính lộ trình nằm trong `CareService.cs` | Đồng ý sửa tài liệu | Tránh hiểu nhầm rằng rất nhiều giống trên giao diện đều có chu kỳ riêng trong seed |

**Cách nhóm kiểm chứng:** Đối chiếu trực tiếp `breed-care.json`, `SeedData.cs`, `Models/Pet.cs`, `Services/CareBreeds.cs` và `Services/CareService.cs`; xác nhận phần mô tả bảng và dữ liệu seed đã nêu đúng nguồn dữ liệu thực tế.

## Dương Thành Đạt

### B3-TD-02 – Giao diện quản trị và ảnh groomer
Người thực hiện: Dương Thành Đạt · Thời gian: 12/12/2026 · PR: #156, #157, #159, #161

**Mục đích:** Chỉnh giao diện trang quản trị, trang đăng nhập Admin, thêm ảnh ba groomer và sửa nút yêu thích.

**Cách nhóm kiểm chứng:** Phát hiện file `_FavButton` bị ghi đè nhầm bằng mã thẻ sản phẩm và khôi phục (commit 85f4063).

### B3-TD-03 – Mua hàng (Bước 5)
Người thực hiện: Dương Thành Đạt · Thời gian: 12–13/12/2026 · PR: #163

**Mục đích:** Làm thẻ sản phẩm mới, flash sale, thêm giỏ không tải lại trang, thanh toán một trang và lấy tại tiệm.

**Cách nhóm kiểm chứng:** PR #163 và #164 cùng sửa `ApplicationDbContext.cs` và `Orders/Details.cshtml`; khi gộp, nhóm giữ cả hai phần và thêm lại `table-responsive`. Snapshot migration được kiểm tra bằng `has-pending-model-changes` thay vì `migrations remove`, vì lệnh sau ghi đè snapshot.

## Nguyễn Hoàng Bảo Nghi

### B3-BN-01 – Đăng ký, đăng nhập, hồ sơ bé và yêu thích
Người thực hiện: Nguyễn Hoàng Bảo Nghi · Thời gian: 05–12/12/2026 · Công cụ: ChatGPT, Claude · PR: #114, #119, #121, #134

**Mục đích:** Làm F01, F02, F03 và F23.

**Yêu cầu gửi AI (tóm lược, đã biên tập cho rõ):** Viết form đăng ký, đăng nhập tiếng Việt bằng ASP.NET Core Identity; hồ sơ bé thêm, sửa, xóa mềm, chỉ chủ tài khoản truy cập được, nhận số thập phân cả dấu chấm và dấu phẩy; danh sách yêu thích và tám mục đã xem gần đây, chạy được cả khi tắt JavaScript.

| AI đề xuất | Nhóm quyết định | Lý do |
|---|---|---|
| Khung mã F23 với tên lớp và thuộc tính riêng | Đổi tên cho khớp `ApplicationDbContext` | Dùng model chung của nhóm |

**Cách nhóm kiểm chứng:** Trưởng nhóm review: yêu cầu chuyển Admin về `/Admin` sau đăng nhập, sửa lỗi XSS từ tên bé trong hộp xác nhận xóa, thống nhất giới hạn cân nặng và bỏ các file F23 trùng với F04. F01–F02 đạt 8/8 trường hợp ngày 04/12 ([kết quả](tests/e2e/f01-f02-result.json)); ảnh minh chứng ở [docs/testing/F01/](docs/testing/F01/).

### B3-BN-02 – Xác thực email bằng OTP (Bước 4)
Người thực hiện: Nguyễn Hoàng Bảo Nghi · Thời gian: 12–13/12/2026 · Công cụ: Claude Code (Claude Haiku 5.5) · PR: #164

**Mục đích:** Chặn tài khoản rác bằng cách bắt xác thực email khi đăng ký.

**Yêu cầu gửi AI (tóm lược, đã biên tập cho rõ):** Lập kế hoạch cho OTP 6 số gửi qua Gmail SMTP để nhóm duyệt, rồi mới viết mã: mã lưu dạng băm, hết hạn sau 10 phút, giới hạn số lần nhập sai và gửi lại, không thêm package gửi mail, có unit test.

| AI đề xuất | Nhóm quyết định | Lý do |
|---|---|---|
| Lưu OTP ở bảng riêng thay vì token của Identity | Đồng ý | Kiểm soát được hạn dùng, số lần sai và giới hạn gửi |
| Không tiết lộ email đã tồn tại khi đăng ký | Đồng ý, sửa lại F01 | Tránh dò tài khoản |

**Cách nhóm kiểm chứng:** 16/16 unit test đạt; chạy thử đăng ký, nhập đúng và sai, khóa sau 5 lần, chờ 60 giây, giới hạn 5 lần mỗi giờ; dùng `git grep` xác nhận không có mật khẩu SMTP trong mã. Xung đột với PR #163 ở `ApplicationDbContext.cs` và `Orders/Details.cshtml` được xử lý bằng cách giữ cả hai phần và thêm lại `table-responsive`; snapshot kiểm tra bằng `has-pending-model-changes`.

## Nguyễn Hồng Hạnh
Người thực hiện: Nguyễn Hồng Hạnh · Thời gian: 07–09/12/2026 · Công cụ: Claude · PR: #131, #132, #135

### B3-HH-01 – Quản lý giỏ hàng
- **Mục đích:** Viết code chức năng F09 (giỏ hàng lưu trên máy chủ theo tài khoản, sửa số lượng 1–99, xóa, giá khuyến mãi, tạm tính, gợi ý sản phẩm) và hướng dẫn dựng môi trường Codespaces để chạy dự án .NET 10.
- **Yêu cầu gửi AI (tóm lược, đã biên tập cho rõ):** Cấu hình máy (MacBook 2013 không chạy được .NET 10, dùng Codespaces). Gửi kết quả terminal, cấu trúc repo, Models (Order.cs, Catalog.cs), Program.cs, ApplicationDbContext.cs, tài liệu bàn giao F09-F10-F16-F17.md,
và giao diện giỏ hàng gốc trong frontend (cart.html, cart-page.js, cart.css). Yêu cầu: viết code F09 theo đúng Model và quy ước trong AGENTS.md.
- **Kết quả:** Claude hướng dẫn dựng Codespace (.NET 10, SQL Server) và viết CartService, CartController, CartCountViewComponent, CartViewModels, view Cart/Index, sửa Program.cs và _Layout.cshtml.
- **Cách nhóm kiểm chứng:** Tự đọc code để giải thích được, build không lỗi, tự test theo checklist và chụp ảnh đính vào PR. 

#### B3-HH-02 – Hoàn thiện F10 (Đặt hàng, phần đơn sản phẩm)
- **Mục đích:** Viết code F10 phần đơn sản phẩm: form giao hàng, phí giao theo khu vực, COD/VNPay, trừ kho có điều kiện trong transaction, snapshot giá, mã đơn duy nhất, tự hủy đơn hết hạn giữ chỗ.
- **Yêu cầu gửi AI (tóm lược, đã biên tập cho rõ):** "Làm f10". Gửi Promotion.cs, Groomer.cs, ThanhToanController.cs, VnPayService.cs, KetQua.cshtml, tài liệu F08-F10.md và F11-F12.md. Yêu cầu: viết F10 nối với luồng VNPay (F11) đã có trong main.
- **Kết quả:** Claude viết CheckoutService, CheckoutController, CheckoutViewModels, ProductHoldExpiryService, view Checkout/Index và Done, đăng ký service trong Program.cs.
- **Cách nhóm kiểm chứng:** Tự test (COD, VNPay, trừ kho, đơn hết hạn) và chụp ảnh đính vào PR.

#### B3-HH-03 – Hoàn thiện F12 (Theo dõi & Hủy đơn)
- **Mục đích:** Viết code F12: danh sách "Đơn của tôi", lọc theo trạng thái, chi tiết đơn, hủy đơn (trước giờ hẹn tối thiểu 12 tiếng, trả kho, mở lại khung giờ groomer, trả lượt voucher); hướng dẫn kết nối DB để test; hỗ trợ xử lý conflict `_LoginPartial.cshtml`.
- **Yêu cầu gửi AI (tóm lược, đã biên tập cho rõ):** Gửi issue F12 (#97) và phần F12 trong tài liệu F11-F12.md. Yêu cầu: viết F12 theo quy tắc hủy trong tài liệu. Sau đó hỏi cách test trạng thái "Đang giao", cách vào DB, gửi ảnh kết quả truy vấn và ảnh conflict của PR #131.
- **Kết quả:** Claude viết OrderService, OrdersController, OrderViewModels, view Orders/Index và Details, sửa Program.cs, _LoginPartial.cshtml, CheckoutController (Done chuyển sang trang chi tiết đơn). Hướng dẫn kết nối SQL Server bằng extension mssql và cách xử lý conflict.
- **Cách nhóm kiểm chứng:** Tự test hủy đơn sản phẩm, trả kho, đơn đang giao không hủy được, người khác nhận 404. Giữ cả hai thay đổi khi resolve conflict.

#### B3-HH-04 – Hoàn thiện F22 (Lộ trình chăm sóc cá nhân hóa)
- **Mục đích:** Viết code F22: gợi ý chu kỳ grooming theo loài/giống từ bảng BreedCareCycle, mốc nhắc lịch trong 90 ngày tới, giá dự kiến theo công thức F07, chi phí theo tháng; hỗ trợ chỉnh khoảng cân nặng theo thống nhất của nhóm.
- **Yêu cầu gửi AI (tóm lược, đã biên tập cho rõ):** Gửi tài liệu F18-F22-F23.md, Pet.cs (có BreedCareCycle), seed breed-care.json, surcharges.json, products.json và F03-F07.md. Yêu cầu: viết F22 (chu kỳ lấy từ BreedCareCycle, giống chưa có dữ liệu thì báo "chưa có", không tự đặt chu kỳ). Hỏi thêm về lỗi console và khoảng cân nặng 0,1–100 kg; sau khi leader trả lời "range lấy (1,70)" thì hỏi cách sửa chỉ CareService.css.
- **Kết quả:** Claude viết CareService, CareController, CareViewModels, view Care/Index, thêm mục menu "Lộ trình", đăng ký service trong Program.cs; sau đó hướng dẫn đổi khoảng cân nặng sang 1–70 kg.
- **Cách nhóm kiểm chứng:** Lỗi console "Could not establish connection" do extension trình duyệt, không phải lỗi của web. Cân nặng 1–70 kg theo trả lời của leader.

## Nguyễn Thanh Hà

### B3-TH-02 – Đưa hiệu ứng vào bản MVC
Người thực hiện: Nguyễn Thanh Hà · Thời gian: 08–12/12/2026 · Công cụ: ChatGPT · PR: #139

**Mục đích:** Đưa hiệu ứng, trang trí và responsive từ bản thử nghiệm vào website thật (chi tiết ở các mục B4-TH).

**Yêu cầu gửi AI (tóm lược, đã biên tập cho rõ):** Tích hợp hiệu ứng cuộn, banner tự chuyển và thanh bước đặt lịch vào Razor View; không sửa Controller, Service hay CSDL; giữ nguyên thư mục `frontend/`; tôn trọng chế độ giảm chuyển động; kiểm tra ở 1366, 768 và 390 px.

| AI đề xuất | Nhóm quyết định | Lý do |
|---|---|---|
| Rút thanh bước đặt lịch từ 4 xuống 3 bước | Giữ 4 bước | Nhất quán với thiết kế ban đầu |
| Đầu trang hai hàng để hết chồng menu | Một hàng kèm menu tài khoản | Theo đầu trang mới của nhóm |
| Carousel riêng từ bản thử nghiệm | Dùng carousel banner có sẵn | Tránh hai cơ chế trùng nhau |

**Cách nhóm kiểm chứng:** Trưởng nhóm review và yêu cầu đưa hiệu ứng vào `backend/PawCare.Web/`, đồng thời khôi phục thư mục `frontend/` về baseline. Thành viên trực tiếp chạy build trên .NET 10, kết quả 0 lỗi và 7 cảnh báo cũ ngoài phạm vi Issue #112. Kiểm thử trang chủ MVC tại localhost ở ba kích thước 1366px, 768px và 390px, không phát hiện tràn ngang. Kiểm tra hoạt động của nút chuyển banner và tạm dừng/tiếp tục carousel. Các kết quả kiểm thử chi tiết và giới hạn kiểm chứng được ghi tại mục B4-TH-06.

### B3-TH-03 – Rà soát tài liệu UI và chú thích mã nguồn

Người thực hiện: Nguyễn Thanh Hà · Thời gian: 14/12/2026 · Công cụ: ChatGPT

**Mục đích:** Rà soát tài liệu `docs/ui-design.md` sau khi nhóm cập nhật mã nguồn, đảm bảo nội dung mô tả phù hợp với phiên bản ASP.NET Core MVC hiện tại.

**Yêu cầu gửi AI (tóm lược, đã biên tập cho rõ):** Đối chiếu tài liệu thiết kế với mã nguồn CSS, JavaScript và Razor Views; xác định các nội dung chưa chính xác, trùng lặp hoặc chưa cập nhật; đề xuất chỉnh sửa trong phạm vi được giao. Kiểm tra chú thích tiếng Việt và nhật ký sử dụng AI của thành viên.

| AI đề xuất | Thành viên quyết định | Lý do |
|---|---|---|
| Cập nhật đường dẫn và phạm vi sử dụng biến CSS | Áp dụng vào tài liệu | Phù hợp với cấu trúc MVC hiện tại |
| Chuẩn hóa bảng màu, typography và breakpoint | Điều chỉnh tài liệu theo code | Tránh sai lệch giữa tài liệu và triển khai |
| Cập nhật quy định về nút, biểu tượng, Header và hiệu ứng | Áp dụng vào tài liệu | Phản ánh các thành phần đã được triển khai |
| Chuẩn hóa chú thích trong `trang-tri.css` | Chỉnh chú thích và định dạng | Tăng khả năng đọc và bảo trì |
| Thay đổi CSS chức năng để khớp quy định cũ | Không thực hiện | Ưu tiên phản ánh đúng hệ thống hiện tại và tránh ảnh hưởng công việc của thành viên khác |

**Cách kiểm chứng:** Thành viên trực tiếp cập nhật repository, sử dụng PowerShell, Git Grep và đọc nội dung mã nguồn để đối chiếu từng nội dung tài liệu. Các chỉnh sửa được thực hiện trong VS Code và kiểm tra lại bằng Git Diff trước khi gửi Pull Request.

**Giới hạn:** Việc đọc mã nguồn không thay thế kiểm thử thực tế trên Somee. Kết quả kiểm thử được ghi riêng tại `docs/testing/ket-qua-somee-14-12.md` sau khi thực hiện.

## Phạm Bảo Ngọc

### B3-PBN-02 – Danh sách, chi tiết, tìm kiếm và lọc
Người thực hiện: Phạm Bảo Ngọc · Thời gian: 06–09/12/2026 · Công cụ: OpenAI Codex · PR: #115

**Mục đích:** Chuyển F04, F05, F06 sang Razor MVC.

**Yêu cầu gửi AI (tóm lược, đã biên tập cho rõ):** Viết truy vấn danh mục, tìm kiếm không dấu, bộ lọc kết hợp và trang chi tiết; giữ nguyên bản frontend và cấu trúc CSDL; đưa bộ lọc thành danh sách ô chọn ở cột bên.

| AI đề xuất | Nhóm quyết định | Lý do |
|---|---|---|
| Kèm phần giỏ hàng và trang chủ trong cùng thay đổi | Bỏ phần ngoài F04–F06 | Trùng F09, khung giao diện và F19 do người khác làm |
| Giờ khuyến mãi theo giờ máy chủ | Dùng giờ Việt Nam (`BookingRules.Now()`) | Máy chủ triển khai có thể khác múi giờ |

**Cách nhóm kiểm chứng:** Build 0 lỗi; gọi thử trang danh sách, chi tiết và các tổ hợp lọc trả mã 200, mã không tồn tại trả 404; trưởng nhóm review PR trước khi gộp.

## Nguyễn Thị Huỳnh Giao

### B3-HG-01 – Báo giá, quản trị và Dashboard
Người thực hiện: Nguyễn Thị Huỳnh Giao · Thời gian: 07–09/12/2026 · PR: #145

**Mục đích:** Làm F07, F13, F14, F15 và F20.

**Nội dung AI hỗ trợ**

**F07 – Xem báo giá tự động**
- Phân tích yêu cầu xây dựng chức năng báo giá dịch vụ tại `/BaoGia`.
- Hỗ trợ thiết kế logic tính giá dựa trên dịch vụ, loài thú cưng, cân nặng và độ dài lông.
- Đề xuất xây dựng `PricingService` để tập trung xử lý công thức tính giá.
- Hỗ trợ xử lý giá khuyến mãi, phụ thu cân nặng, độ dài lông, phụ thu mèo và hệ số dịch vụ combo.
- Đề xuất truy vấn phụ thu từ bảng `SurchargeRule`, không viết cứng dữ liệu trong code.
- Hỗ trợ xây dựng API `/BaoGia/Tinh` trả về kết quả báo giá dạng JSON.
- Hỗ trợ cập nhật giá tức thì bằng JavaScript và hiển thị chi tiết các khoản cấu thành giá.
- Đề xuất khối báo giá nhanh tại trang chủ và khả năng tái sử dụng `PricingService` khi đặt lịch.

**F13 – Quản lý sản phẩm và dịch vụ**
- Phân tích nghiệp vụ quản lý sản phẩm và dịch vụ dành cho Admin.
- Hỗ trợ xây dựng chức năng thêm, xem, chỉnh sửa và ẩn/hiện sản phẩm, dịch vụ.
- Đề xuất xử lý thông tin SKU, tên, danh mục, giá bán, giá khuyến mãi, mô tả và hình ảnh.
- Hỗ trợ xây dựng quy tắc giá dịch vụ: giá cố định, giá cơ bản kèm phụ thu và dịch vụ combo.
- Đề xuất kiểm tra dữ liệu đầu vào, SKU trùng lặp, thời lượng dịch vụ và định dạng hình ảnh.
- Hỗ trợ xử lý tồn kho và cảnh báo sản phẩm sắp hết hàng.
- Quy định xóa bằng cách chuyển `IsActive = false`, không xóa cứng để bảo toàn dữ liệu lịch sử.
- Định hướng tích hợp dữ liệu danh mục với các chức năng báo giá, đặt lịch và Dashboard.

**F14 – Quản lý Groomer và lịch làm việc**
- Phân tích nghiệp vụ quản lý thông tin Groomer, ca làm việc và ngày nghỉ.
- Hỗ trợ xây dựng chức năng quản lý thông tin Groomer và dịch vụ đảm nhận.
- Đề xuất kiểm tra thời gian làm việc, thời lượng ca, thời gian nghỉ giữa ca và các mốc thời gian hợp lệ.
- Hỗ trợ kiểm tra ca làm việc trùng lặp và ngày nghỉ không hợp lệ.
- Đề xuất ngăn thay đổi lịch làm việc nếu gây ảnh hưởng đến các lịch hẹn đã được xác nhận.
- Hỗ trợ cung cấp khung giờ trống cho chức năng đặt lịch F08.
- Đảm bảo không đặt lịch ngoài ca làm việc, trong giờ nghỉ hoặc vào ngày Groomer nghỉ.
- Xác định Groomer không phải tài khoản đăng nhập; Admin là người quản lý thông tin và lịch làm việc.

**F15 – Quản lý đơn hàng và lịch hẹn**
- Phân tích nghiệp vụ quản lý đơn hàng và lịch hẹn tại `/Admin/Orders`.
- Hỗ trợ xây dựng chức năng danh sách, tìm kiếm và lọc đơn hàng theo trạng thái, ngày đặt, loại đơn và thông tin khách hàng.
- Đề xuất quy trình chuyển trạng thái lịch hẹn: Đã xác nhận → Đã check-in → Đang thực hiện → Sẵn sàng đón → Hoàn tất.
- Hỗ trợ xử lý các trạng thái Không đến và Đã hủy.
- Đề xuất kiểm tra thứ tự chuyển trạng thái ở máy chủ và hạn chế cập nhật đồng thời gây sai lệch dữ liệu.
- Hỗ trợ nghiệp vụ điều chỉnh giá dịch vụ khi tình trạng thực tế của thú cưng khác thông tin khai báo, yêu cầu khách hàng xác nhận trước khi thực hiện.
- Hỗ trợ xử lý quy trình giao hàng đối với đơn sản phẩm.
- Đề xuất giao diện lịch làm việc theo ngày/tuần và chức năng tạo lịch hẹn trực tiếp tại cửa hàng (Walk-in).
- Định hướng tái sử dụng quy trình đặt lịch hiện có, kiểm tra trùng khung giờ và xử lý dữ liệu an toàn bằng transaction.
- Đảm bảo việc hủy đơn xử lý đồng bộ khung giờ, tồn kho và mã giảm giá liên quan.

**F20 – Dashboard quản trị**
- Phân tích yêu cầu xây dựng Dashboard tổng quan dành cho Admin.
- Hỗ trợ xác định và hiển thị 5 chỉ số chính:
  1. Tổng doanh thu.
  2. Tổng số đơn hàng.
  3. Sản phẩm bán chạy nhất.
  4. Sản phẩm đang chờ giao.
  5. Tổng số khách hàng.
- Đề xuất xây dựng biểu đồ doanh thu bằng Chart.js.
- Hỗ trợ lọc và thống kê doanh thu theo ngày, tuần và tháng.
- Quy định doanh thu chỉ tính từ các đơn hàng đã hoàn tất, dựa trên ngày hoàn tất đơn.
- Đề xuất xây dựng `DashboardService` để tập trung truy vấn và tổng hợp dữ liệu thống kê.
- Hỗ trợ tối ưu truy vấn database và hiển thị dữ liệu trực quan.
- Đảm bảo các chỉ số thống kê phản ánh dữ liệu thực tế của hệ thống.

**Cách nhóm kiểm chứng:** PR #145 giữ nguyên 10 commit của Giao và do Ngọc gộp; khi gộp đã xử lý xung đột, chuyển sang giờ Việt Nam, thay thư viện biểu đồ tự viết bằng Chart.js và chỉnh luồng phiếu kết quả (commit 9949a46).

### B3-HH-05 – Cho phép nhập số lượng trực tiếp trong giỏ hàng
Người thực hiện: Nguyễn Hồng Hạnh · Thời gian: 15/12/2026 · Công cụ: Copilot SDK trong VS Code

**Mục đích:** Bổ sung ô nhập số lượng trực tiếp trong giỏ hàng F09, giữ đồng thời hai nút +/- và cập nhật tổng tiền, số lượng trên header bằng luồng fetch hiện có.

**Yêu cầu gửi AI (tóm lược):** Thêm ô nhập `<input type="number">` giữa hai nút +/-; gửi số lượng mới khi nhập xong hoặc nhấn Enter; không tính tổng ở trình duyệt; tiếp tục dùng `CartController.Update` và `CartService.UpdateAsync` để kiểm tra 1–99 và tồn kho.

| AI đề xuất | Thành viên quyết định | Lý do |
|---|---|---|
| Thay hoàn toàn cụm +/- bằng ô nhập | Không áp dụng | Giữ hành vi tăng/giảm hiện tại để tương thích |
| Nhận số lượng và tính tổng ở JavaScript | Không áp dụng | Vi phạm quy định máy chủ tính tổng và kiểm tra tồn kho |
| Giới hạn giao diện theo số lượng 1–99 và tồn kho | Áp dụng | Số nhập vượt giới hạn được điều chỉnh theo tồn kho/99, máy chủ vẫn xác thực lại |

**Cập nhật quy tắc số lượng:** Nhập `0` được máy chủ xử lý như yêu cầu xóa dòng khỏi giỏ; nhập số âm được trả về số lượng cũ; nhập số lớn hơn tồn kho được đặt về `1`, lưu trên máy chủ và trả thông báo “Quá số lượng tồn kho, còn X sản phẩm.” Nếu tồn kho lớn hơn 99 thì số lượng vẫn bị giới hạn tối đa 99.

**Sửa lỗi sau kiểm thử:** Khi ô nhập số lượng được `disabled` trước khi tạo `FormData`, ô không được gửi kèm yêu cầu và số lượng mặc định trở thành `0`, làm dòng bị xóa. Đã chuyển sang `readOnly` trong lúc gửi để giữ giá trị nhập và mở lại ô ngay sau kết quả.

**Cách nhóm kiểm chứng:** Chạy `dotnet build backend/PawCare.slnx`: build thành công với 0 lỗi; các cảnh báo hiện có gồm cảnh báo gói Identity NU1902 và cảnh báo nullable tại các file khác. Chạy `dotnet test backend/PawCare.Tests/PawCare.Tests.csproj --no-build`: 25/25 test đạt. Chưa có kiểm thử trình duyệt tự động riêng cho ô nhập số lượng trong phiên làm việc này.

### Lộ trình: tra nguồn và soạn chu kỳ chăm sóc bằng AI (19/12/2026)

**Công cụ:** Claude Code. **Người duyệt:** nhóm (nhóm trưởng xác nhận kế hoạch ngày 19/12/2026).

**Mục đích:** Tra nguồn cho chu kỳ tắm và cắt tỉa, cập nhật số ngày theo bảng nhóm thống nhất, thêm mục "Nguồn tham khảo" trên trang Lộ trình.

**Kết quả:** Mở được 3 nguồn (AKC, VCA Animal Hospitals, Cats Protection) và đưa vào `Services/CareSources.cs`. Rover, Adoptapet, Catster trả lỗi 403 và Chewy chuyển hướng sang trang chung nên bỏ. Các trang giống của AKC không đọc được phần chăm sóc lông nên không ghi ngoại lệ theo giống nào. Số ngày của nhóm lông do nhóm chọn làm mức tham khảo; chỉ chó xoăn có AKC nêu tắm và cắt tỉa mỗi 4 đến 8 tuần.

**Quyết định của nhóm:** Giữ số theo bảng của nhóm, không thêm ngoại lệ theo giống khi chưa kiểm chứng được.

### Lộ trình và Đặt lịch: kiểm thử, dữ liệu demo, chạy thử thật (19/12/2026)

**Công cụ:** Claude Code. **Người duyệt:** nhóm (nhóm trưởng duyệt báo cáo và phạm vi ngày 19/12/2026).

**Mục đích:** Tìm nguyên nhân cảnh báo model khi Migrate, viết test tích hợp (giá, quyền sở hữu, đua giờ, hết hạn giữ giờ), dữ liệu demo có lịch sử và điểm, chạy thử thật bằng Playwright và axe.

**Kết quả:** Cảnh báo model do test dựng DbContext không qua DI (độ dài khóa Identity khác snapshot), production không bị; đã sửa test và thêm test Migrate trên database trống và có dữ liệu cũ. Chạy thử thật bắt được một lỗi cú pháp trong `booking-wizard.js` do chính lần sửa của AI (test đơn vị không chạy JavaScript), đã sửa.

**Quyết định của nhóm:** Cho phép chèn trực tiếp dữ liệu lịch sử demo (điểm vẫn do `LoyaltyService` tính); bỏ chia hai nhóm ở mục nguồn tham khảo; chờ nhóm tự mở và báo lại các nguồn bị chặn.

### Cập nhật tài liệu và dọn repo (19/12/2026)

**Công cụ:** Claude Code. **Người duyệt:** nhóm.

**Mục đích:** Đối chiếu tài liệu với mã nguồn, chụp ảnh hướng dẫn sử dụng, rà các đường dẫn cần giữ nguyên.

**Kết quả:** Mục "Cập nhật sau 16/12/2026" ở cuối các tài liệu thiết kế, bản tổng hợp cập nhật, tài liệu kiểm thử, ghi chép dọn repo; ảnh hướng dẫn trong `docs/images`. Không đổi mã chạy, không đổi gói; các tài liệu đã nộp giữ nguyên tên và nội dung, chỉ thêm cuối file.

**Quyết định của nhóm:** Nhóm xem diff rồi mới commit.
### Cập nhật tài liệu liền mạch, ảnh hướng dẫn mới, dọn repo (20/12/2026)

**Công cụ:** Claude Code. **Người duyệt:** nhóm (từng quyết định được hỏi và trả lời trực tiếp trong phiên).

**Mục đích:** Đưa nội dung "Cập nhật sau 16/12/2026" vào đúng mục của từng tài liệu rồi bỏ mục cuối file; viết lại `docs/HuongDanSuDung.md` và chụp lại ảnh bằng Playwright trên LocalDB tạm với dữ liệu `@pawcare.test`; dọn các file không còn dùng; kiểm tra skill `skills/lam-web-thuong-mai-dien-tu/SKILL.md` với mã nguồn.

**Kết quả:** Đã sửa các tài liệu thiết kế, README, AGENTS, TEST_PLAN, CHANGELOG, bản tổng hợp cập nhật, hướng dẫn sử dụng (thêm A14 và B10), 16 ảnh trong `docs/images/hdsd` (4 ảnh thay cùng tên, 12 ảnh mới); xóa `docs/giao-viec/`, `backend/db/`, 13 ảnh `.webp` ở `docs/images/` và ghi chép dọn repo; `.devcontainer/docker-compose.yml` đọc mật khẩu dev từ biến `MSSQL_SA_PASSWORD`. Không đổi mã chạy, không đổi gói. `dotnet build` 0 lỗi, `dotnet test` 216/216.

**Quyết định của nhóm:** Không đánh mã F27 cho phần bổ sung mà thêm mục riêng trong `requirements.md`; xóa ba mục dọn repo đã báo; nhóm xem diff rồi mới commit.
### Sửa các phát hiện rà soát web, SEO, gộp tài liệu (20/12/2026)

**Công cụ:** Claude Code. **Người duyệt:** nhóm (nhóm trưởng chốt phạm vi: không nâng gói, không đổi quy tắc nghiệp vụ, không đổi đường dẫn bất biến).

**Mục đích:** Xử lý các phát hiện trong bản rà soát web ngày 19/12/2026: một thẻ h1 ở trang tài khoản, lỗi tương phản, SEO cơ bản (mô tả, Open Graph, canonical, robots, sitemap, noindex), khóa giới hạn bé, xác nhận trả tại tiệm có điều kiện, cảnh báo biên dịch, chính tả; gộp bốn tài liệu phụ vào tài liệu nhà phát triển.

**Kết quả:** Thêm `SiteSeo`, `SeoController` và các thẻ SEO ở layout; địa chỉ gốc lấy từ khóa `Site:BaseUrl`, không dùng header Host. Lỗi tương phản thật là nhãn Flash sale (chữ trắng trên `#FC7060`), đổi sang `#C93F2A`; lỗi này chỉ hiện khi có sản phẩm đang flash sale nên bản rà soát cũ không chỉ ra được phần tử. Thêm 12 ca test (tổng 228 ca, đạt hết); axe 0 lỗi ở 20 trang công khai ở khổ 1280 và 390 px kể cả khi có flash sale; kịch bản `f4` đạt 32/32. Không sửa: nâng gói NU1902, ý tưởng 3D, nhóm lông giống lai (cần migration), dọn dữ liệu demo trên production.

**Quyết định của nhóm:** Giữ nguyên cỡ chữ của tiêu đề trang tài khoản khi đổi thành h1 (thêm lớp CSS riêng thay vì dùng lớp `h3` của Bootstrap, vì lớp này làm chữ to hơn). `robots.txt` không chặn đường dẫn nào, trang riêng tư dùng `noindex` để không lộ danh sách đường dẫn quản trị.
### Khách demo chính, mã giảm giá demo, cờ Seed:KhachDemo (20/12/2026)

**Công cụ:** Claude Code. **Người duyệt:** nhóm.

**Mục đích:** Để `khachdemo@pawcare.vn` chạy demo đầy đủ (mã giảm giá áp được, 2 bé, hạng Bạc ổn định, điểm, voucher đổi sẵn) trên máy local và, qua một cờ riêng, trên môi trường thật.

**Kết quả:** Thêm `Data/SeedKhachDemo.cs`, mở rộng `SeedDemo.cs`, gọi từ `SeedData.cs`; thêm `SeedKhachDemoTests` và bốn ca trong `SeedDemoTests`; cập nhật `TaiLieuChoNhaPhatTrien.md`, `CHANGELOG.md`, `TEST_PLAN.md`. Không đổi Model, không migration, không đổi quy tắc nghiệp vụ. `dotnet test` 240/240.

**Quyết định của nhóm:** Hạng Bạc dựa trên chi tiêu 12 tháng nên dùng một bút toán Cộng không gắn đơn thay vì đơn giả; nhóm xem diff rồi mới commit.
