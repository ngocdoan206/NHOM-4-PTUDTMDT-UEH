# Cập nhật sau 16/12/2026

Cập nhật: 20/12/2026. Báo cáo nộp ngày 15/12/2026 là bản tham chiếu; tài liệu này chỉ bổ sung, không viết lại hay đính chính báo cáo. Ngày và tác giả lấy theo lịch sử Git (`git log`).

## Mục lục

- [A. Đã vào main sau 16/12/2026](#a-đã-vào-main-sau-16122026)
- [B. Cải tiến Lộ trình, demo và kiểm thử (đã vào main ngày 20/12/2026)](#b-cải-tiến-lộ-trình-demo-và-kiểm-thử-đã-vào-main-ngày-20122026)
- [C. Báo cáo ghi gì và hiện tại là gì](#c-báo-cáo-ghi-gì-và-hiện-tại-là-gì)
- [D. Hạn chế còn lại](#d-hạn-chế-còn-lại)

## A. Đã vào main sau 16/12/2026

| Ngày | Tác giả | Commit | Nội dung |
|---|---|---|---|
| 16/12 | Phạm Bảo Ngọc | `49a4b14` (PR #189) | Xóa `backend/PawCare.Web/appsettings.json` |
| 16/12 | Dat-906 | `97f307c` (PR #190) | Khách hàng thân thiết: điểm, hạng, đổi voucher, quản lý điểm; migration `ThanhVienThanThiet`; thêm `LoyaltyService`, `LoyaltyRules`, `LoyaltyBackgroundService` |
| 16/12 | Dat-906 | `dc4b4ab` (PR #191) | Căn lại nút tìm ở trang Admin điểm thân thiết |
| 16/12 | Dat-906 | `0a9495e` (PR #192) | Thêm lại `appsettings.json` mẫu, không chứa thông tin bí mật |
| 19/12 | Dat-906 | `5a0c446` | Ảnh linh vật và ảnh nền cho trang Thành viên, Hồ sơ bé, Lộ trình |
| 19/12 | Dat-906 | `3be0f3a` | Siết luồng điểm thưởng: ngày tặng quà hạng Vàng, thu hồi một phần, giới hạn điều chỉnh tay; bổ sung kịch bản đồng thời điểm |
| 19/12 | Dat-906 | `0bacbde` | Thiết kế lại Hồ sơ bé; đổi Ngày sinh thành Tuổi (migration `PetTuoiThayNgaySinh`) |
| 19/12 | Dat-906 | `320f93a` | Thiết kế lại trang Thành viên |
| 19/12 | Dat-906 | `a5a0cf2` | Thiết kế lại trang Lộ trình chăm sóc với bản đồ 3 chặng (`CareMapLayout`, `lo-trinh-ban-do.js`) |
| 19/12 | Dat-906 | `6aac816` | Cập nhật CHANGELOG |
| 19/12 | ngocdoan206 | PR #193 (`dbacace`) | Gộp các thay đổi giao diện, tuổi, điểm ở trên vào main |

## B. Cải tiến Lộ trình, demo và kiểm thử (đã vào main ngày 20/12/2026)

Nhánh `fix/lo-trinh-dat-lich-giong-chu-ky`, commit `9b5fe08` ngày 19/12/2026 của Đoàn Thị Thu Ngọc "fix bổ sung lộ trình", đã gộp vào main ngày 20/12/2026 (PR #194, `120a9e6`):

- Lộ trình tính chu kỳ theo nhóm lông (`CareBreeds`) và có mục nguồn tham khảo (`CareSources`); giống là bắt buộc ở trang Lộ trình.
- Nút "Đặt lịch ngày này" mang dịch vụ và ngày sang Đặt lịch; "Thêm nhanh bé" được điền sẵn; bé lấy từ hồ sơ được kiểm tra thuộc tài khoản.
- Dữ liệu demo `SeedDemo`, chỉ chạy ở Development hoặc khi `Seed:Demo:Enabled = true`.
- Giới hạn bé trong `PetService`; test tích hợp (`TestApp`, LocalDB riêng), `MigrateTests`, `TestDbOptions`; kịch bản Playwright `tests/e2e/f4-lo-trinh-dat-lich.js` và kết quả `docs/testing/f4-lo-trinh-dat-lich-ket-qua.json`.
- Tài liệu `docs/DEMO.md` và `docs/RA_SOAT_WEB.md`.

Nhánh `docs/cap-nhat-tai-lieu-don-repo` đã gộp vào main ngày 20/12/2026 (PR #195, `d184bf3`): bổ sung mục cập nhật cuối các tài liệu thiết kế và thêm `docs/KIEM_THU.md`.

Nhánh `docs/cap-nhat-lien-mach` (đang làm, chưa gộp): đưa nội dung cập nhật vào đúng mục của từng tài liệu, bỏ các mục "Cập nhật sau 16/12/2026" ở cuối file, viết lại hướng dẫn sử dụng kèm ảnh mới, dọn các file không còn dùng.

## C. Báo cáo ghi gì và hiện tại là gì

| Nội dung | Báo cáo ghi / bản ngày 15/12 | Hiện tại |
|---|---|---|
| Chu kỳ Poodle | Tắm 14 ngày, cắt tỉa 28 ngày (`TEST_PLAN.md`, F22) | Tắm 28 ngày, cắt tỉa 42 ngày (nhóm lông xoăn); đã vào main (mục B) |
| Chu kỳ các nhóm khác | Chó lông dài tắm 14 ngày; chó lông kép 28 ngày; mèo lông dài tắm 28 ngày | Chó lông dài 28; chó lông kép 35; mèo lông dài 35, cắt tỉa không đổi; đã vào main (mục B) |
| Tuổi của bé | Lưu ngày sinh (`Pets.BirthDate`) | Lưu tuổi theo tháng và ngày ghi (`AgeMonthsAtRecord`, `AgeRecordedOn`), tự tăng theo thời gian; đã vào main (mục A) |
| Giống ở Lộ trình | Không bắt buộc | Bắt buộc chọn giống ở trang Lộ trình; đã vào main (mục B) |
| Lộ trình | Danh sách mốc 90 ngày | Bản đồ 3 chặng (đã vào main, mục A); mỗi mốc có "Đặt lịch ngày này" nối sang Đặt lịch, bé và dịch vụ được mang sang; đã vào main (mục B) |
| Khách hàng thân thiết | Chưa có | Điểm, hạng Bạc và Vàng, đổi điểm lấy voucher, Admin thu hồi và điều chỉnh điểm; đã vào main (mục A) |
| Số test | 25 test (`TEST_PLAN.md`) | 133 phương thức kiểm thử, 216 ca (đã chạy ngày 20/12/2026, đạt 216/216; gồm test tích hợp ở mục B) |
| Số bé mỗi tài khoản | Không giới hạn | Tối đa 10 bé đang dùng, 5 bé tạo trong 1 phút (`PetLimits`, đã vào main, mục B) |
| Dữ liệu demo | Tài khoản `khachdemo@pawcare.vn` kèm đánh giá mẫu | Thêm tài khoản `@pawcare.test` (đã vào main, mục B); chỉ chạy ở Development hoặc khi `Seed:Demo:Enabled = true` |
| Cấu hình | `appsettings.json` bị xóa rồi thêm lại (16/12) | Chỉ có giá trị giữ chỗ; khóa thật đặt bằng user-secrets hoặc biến môi trường |

Cột "Báo cáo ghi / bản ngày 15/12" đối chiếu từ `TEST_PLAN.md` và mã nguồn trước commit `9b5fe08`.

## D. Hạn chế còn lại

Chi tiết và trạng thái từng mục ở [RA_SOAT_WEB.md](RA_SOAT_WEB.md). Tóm tắt:

- Cảnh báo bảo mật NU1902 của gói Identity chưa xử lý; `dotnet build` còn 16 cảnh báo (CS8632, CS9113, CS0105).
- Nhóm lông của "Giống khác / giống lai" không được lưu vào hồ sơ bé (cần thêm cột và migration, chờ nhóm quyết).
- Seed khi khởi động chưa được bọc để tránh làm sập ứng dụng khi lệch schema.
- Giới hạn số bé và tạo nhanh bé chưa khóa dòng, có thể vượt nhẹ khi nhiều yêu cầu cùng lúc.
- Xác nhận trả tại tiệm chưa khóa dòng đơn hàng.
- SEO cơ bản (meta description, robots) và khả năng truy cập toàn web chưa rà hết.
- Hoàn tiền làm thủ công vì dùng VNPay sandbox (đã ghi trong README).
