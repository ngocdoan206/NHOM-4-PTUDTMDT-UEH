# PawCare – Website spa, grooming và cửa hàng thú cưng tại TP.HCM

Đồ án Nhóm 4, học phần Phát triển ứng dụng Thương mại điện tử. Giảng viên hướng dẫn: TS. Nguyễn Mạnh Tuấn.

## Mô tả và mục tiêu

PawCare là website của một tiệm spa và grooming chó mèo tại TP.HCM. Khách xem giá dự kiến theo đặc điểm của bé, chọn groomer và giờ còn trống để đặt lịch, mua thức ăn và phụ kiện trực tuyến. Khách hàng mục tiêu là chủ nuôi chó mèo tại TP.HCM, chủ yếu dưới 45 tuổi, mới nuôi hoặc ít kinh nghiệm, đang đặt lịch qua tin nhắn hoặc hotline.

**Vấn đề.** Khảo sát sáu website spa thú cưng ([kết quả khảo sát](docs/competitor-analytics.md)) cho thấy phần lớn đã có biểu mẫu đặt lịch nhưng khách vẫn phải chờ tiệm gọi điện xác nhận; ba website phân tích sâu đều chưa cho chọn groomer; bảng giá chủ yếu là bảng tĩnh, khách tự tra theo cân nặng. Phía tiệm, nếu lịch được ghi nhận thủ công thì dễ xếp trùng giờ.

**Giải pháp.**

- Đặt lịch theo giờ trống của từng groomer cho 1–3 bé, giữ chỗ 10 phút, máy chủ chặn trùng lịch.
- Báo giá tự động theo loài, cân nặng và độ dài lông trước khi đặt.
- Cửa hàng trực tuyến có giá khuyến mãi, thanh tồn kho, mã giảm giá, giao tận nơi hoặc lấy tại tiệm.
- Thanh toán qua VNPay sandbox, trả tại tiệm hoặc khi nhận hàng; đặt cọc chỉ áp dụng với khách từng không đến.
- Trang quản trị có lịch kéo thả, check-in, quản lý đơn, danh mục và Dashboard.
- Điểm sáng tạo là Lộ trình chăm sóc theo hồ sơ của bé.

Mục tiêu của đồ án là hoàn thành 26 chức năng [F01–F26](docs/requirements.md) và đưa website lên chạy công khai.

## Tác giả

| Họ tên | Vai trò | GitHub |
|---|---|---|
| Đoàn Thị Thu Ngọc | Trưởng nhóm; khung dự án, CSDL, thanh toán, mã giảm giá, đặt lịch, cọc và lỡ hẹn, đánh giá, trang chủ, trang nội dung, Trợ lý PawCare, triển khai, tài liệu | [ngocdoan206](https://github.com/ngocdoan206) |
| Dương Thành Đạt | Quy trình nghiệp vụ; trang giới thiệu, luồng đặt lịch và báo cáo kiểm thử bản frontend; chuyển giao diện sang MVC, giữ chỗ, phiếu kết quả, giao diện quản trị, mua hàng | [Dat-906](https://github.com/Dat-906) |
| Nguyễn Hoàng Bảo Nghi | Phân tích đối thủ cạnh tranh; trang danh sách, giỏ hàng và hiệu ứng hover bản frontend; đăng ký, đăng nhập, xác thực email, hồ sơ bé, yêu thích; unit test OTP và gửi email | [Nghii1506](https://github.com/Nghii1506) |
| Nguyễn Hồng Hạnh | Kế hoạch dự án; trang chủ, header, footer và giỏ hàng bản frontend; giỏ hàng, đặt hàng, theo dõi đơn, lộ trình chăm sóc | [nguyenhanh131](https://github.com/nguyenhanh131) |
| Nguyễn Thanh Hà | Hệ thống nhận diện UI (bảng màu, logo, font, khoảng cách – docs/ui-design.md); hàm tính giá dịch vụ bản frontend (price-calculator.js); phản biện bằng AI (lần 2); hiệu ứng giao diện, hình trang trí (mép gợn sóng, nền dấu chân), kiểm thử responsive và giảm chuyển động (#112, #139); triển khai bản cập nhật 14/12 lên Somee và kiểm thử trên điện thoại; slide thuyết trình | [hanguyen31241027418-tech](https://github.com/hanguyen31241027418-tech) |
| Phạm Bảo Ngọc | Phân tích yêu cầu bằng AI (lần 1); trang danh sách, tìm kiếm và lọc bản frontend; danh sách, chi tiết, tìm kiếm và lọc | [Ngoc-Pham-0212](https://github.com/Ngoc-Pham-0212) |
| Nguyễn Thị Huỳnh Giao | Vai trò người dùng và chức năng; kho ảnh, dữ liệu sản phẩm và kiểm tra kích thước bản frontend; báo giá, quản lý dịch vụ, sản phẩm, groomer, đơn hàng, Dashboard | [huynhgiao305](https://github.com/huynhgiao305) |

Cột vai trò ghi theo lịch sử commit; kế hoạch phân công ban đầu nằm ở [docs/project-plan.md](docs/project-plan.md).

## Kiến thức áp dụng

- ASP.NET Core MVC: Controller, Service, Razor View, Area, View Component, tiêm phụ thuộc.
- Entity Framework Core theo hướng code-first: model, migration, dữ liệu mẫu.
- ASP.NET Core Identity: tài khoản, phân quyền Chủ nuôi và Admin, xác thực email bằng OTP.
- Giao dịch CSDL và khóa dòng để chống đặt trùng lịch, bán quá tồn kho, dùng quá lượt mã giảm giá.
- Tác vụ nền (hosted service) tự nhả giữ chỗ, đơn quá hạn và lịch không đến.
- Tích hợp cổng thanh toán VNPay (chữ ký HMAC SHA512), Gmail SMTP, Chart.js, Google Maps.
- Bảo mật web: chống giả mạo yêu cầu (antiforgery), kiểm tra quyền sở hữu dữ liệu, không nhận giá từ trình duyệt.
- Giao diện đáp ứng nhiều màn hình và chú ý độ tương phản, giảm chuyển động.
- Kiểm thử bằng xUnit, Playwright và thủ công ([TEST_PLAN.md](TEST_PLAN.md)).

## Triển khai

Website chạy tại **http://pawcarenhom04.somee.com**.

Tài khoản khách dùng thử: `khachdemo@pawcare.vn` / `Khach@Local2026`. Thanh toán trực tuyến dùng VNPay sandbox nên không phát sinh tiền thật.

## Nền tảng xây dựng

| Phần | Công nghệ | Dùng để |
|---|---|---|
| Ứng dụng | C#, ASP.NET Core MVC (.NET 10) | Controller, Service, Razor View |
| Truy cập dữ liệu | Entity Framework Core 10 | Model, migration, truy vấn |
| Cơ sở dữ liệu | SQL Server: LocalDB khi phát triển, Somee khi triển khai | Lưu dữ liệu, khóa chống tranh chấp |
| Đăng nhập | ASP.NET Core Identity | Tài khoản và phân quyền |
| Giao diện | Razor View, Bootstrap 5, CSS kế thừa từ bản frontend | Giao diện đáp ứng |
| Biểu đồ | Chart.js | Dashboard quản trị |
| Thanh toán | VNPay sandbox, trả tại tiệm, COD | Thanh toán đơn và tiền cọc |
| Email | Gmail SMTP | Gửi mã OTP |
| Kiểm thử | xUnit, Playwright | Unit test và kịch bản trình duyệt |
| Môi trường | VS Code, GitHub Codespaces | Máy không cài được .NET 10 làm qua trình duyệt |
| Quản lý mã nguồn | GitHub Issues, Pull Request | Phối hợp nhóm |

Bản frontend tĩnh làm trước (HTML5, CSS3, JavaScript, `localStorage`) vẫn xem được tại [GitHub Pages](https://ngocdoan206.github.io/NHOM-4-PTUDTMDT-UEH/).

## Chuẩn lập trình

Quy ước viết mã và quy ước cho công cụ AI nằm ở [AGENTS.md](AGENTS.md).

- **Nhánh:** `loại/tên-việc`, ví dụ `feat/f07-bao-gia`, `fix/can-nang-1-70`.
- **Commit:** `loại: việc đã làm`, với loại là `feat`, `fix`, `style`, `perf`, `docs`, `images` hoặc `chore`.
- **Gộp mã:** không commit thẳng vào `main`; mở Pull Request theo mẫu, người duyệt khác người viết.

## Tài liệu thiết kế

- [Thiết kế cơ sở dữ liệu](docs/database-design.md)
- [Kiến trúc hệ thống](docs/architecture.md)
- [Thiết kế giao diện](docs/ui-design.md)
- [Quy trình nghiệp vụ](docs/business-workflow.md)

Tài liệu dự án khác: [yêu cầu chức năng](docs/requirements.md), [kế hoạch](docs/project-plan.md), [khảo sát website tương tự](docs/competitor-analytics.md), [lịch sử thay đổi](CHANGELOG.md), [kế hoạch kiểm thử](TEST_PLAN.md), [nhật ký sử dụng AI](AI_USAGE_LOG.md).

## Tài liệu cho nhà phát triển

Cài đặt, cấu hình, chạy, kiểm thử và triển khai: [docs/TaiLieuChoNhaPhatTrien.md](docs/TaiLieuChoNhaPhatTrien.md).

## Hướng dẫn sử dụng

Dành cho khách hàng và người quản trị tiệm: [docs/HuongDanSuDung.md](docs/HuongDanSuDung.md).

## Kênh liên hệ

Email: pawcare.nhom04.ueh@gmail.com

## Đóng góp ý kiến

Góp ý hoặc báo lỗi tại [GitHub Issues](https://github.com/ngocdoan206/NHOM-4-PTUDTMDT-UEH/issues), hoặc gửi email theo địa chỉ ở trên. Khi báo lỗi, ghi rõ trang đang dùng, các bước đã làm, kết quả nhận được và ảnh chụp màn hình nếu có.

## Lời cảm ơn

Nhóm cảm ơn TS. Nguyễn Mạnh Tuấn đã hướng dẫn và góp ý trong suốt học phần, đặc biệt là góp ý chọn mẫu khảo sát bằng công cụ kiểm chứng được.

## Danh sách lỗi và hạn chế đã biết

- `dotnet build` còn cảnh báo bảo mật NU1902 của gói Identity.
- Hoàn tiền làm thủ công vì dùng VNPay sandbox: hệ thống chỉ ghi trạng thái "Chờ hoàn" và "Đã hoàn".
- Trang ca làm của groomer: ở bề rộng 1280 px, thẻ ngày nghỉ đè lên bảng ca.
- Form lịch tại quầy xóa tên, số điện thoại đã nhập khi đổi loài, cân nặng, dịch vụ hoặc groomer.
- Thông báo lỗi phiếu kết quả không nhắc trạng thái "Đang thực hiện", dù trạng thái này đã lập được phiếu.
- Buổi nhiều bé hoặc nhiều dịch vụ chỉ lập được một phiếu kết quả ở dịch vụ cuối.
- Trang chi tiết chưa có nội dung quy trình spa và thành phần sản phẩm.
