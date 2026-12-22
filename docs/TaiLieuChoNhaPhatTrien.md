# Tài liệu cho nhà phát triển

Tài liệu này hướng dẫn cài đặt, cấu hình, chạy, kiểm thử và triển khai PawCare. Công nghệ sử dụng và quy ước đặt tên nhánh, commit ghi ở [README](../README.md).

## Yêu cầu cài đặt

- Git.
- .NET 10 SDK.
- SQL Server LocalDB (đi kèm Visual Studio, hoặc cài riêng cùng SQL Server Express).
- Công cụ `dotnet-ef`: `dotnet tool install --global dotnet-ef`.
- VS Code với extension C# Dev Kit, hoặc Visual Studio.
- Chỉ khi chạy kịch bản Playwright: Node.js và `sqlcmd`.

Máy không cài được .NET 10 có thể dùng GitHub Codespaces: trên trang repo chọn **Code → Codespaces → Create codespace on main**. Thư mục `.devcontainer/` dựng sẵn .NET 10, `dotnet-ef`, SQL Server và chuỗi kết nối, nên chỉ cần làm tiếp từ bước cấu hình bí mật. Xong việc thì dừng Codespace để không tốn giờ miễn phí.

Mật khẩu tài khoản `sa` của SQL Server trong Codespaces đọc từ biến môi trường `MSSQL_SA_PASSWORD`. Nếu không đặt biến, `.devcontainer/docker-compose.yml` dùng giá trị mặc định dành riêng cho môi trường phát triển (cơ sở dữ liệu chỉ chạy trong container, không mở ra ngoài); muốn đổi, đặt biến này trước khi dựng container. Không dùng giá trị mặc định này cho bất kỳ máy chủ thật nào. Chưa kiểm chạy lại cấu hình này trên Docker ở đợt cập nhật 20/12/2026.

## Lấy mã nguồn

```bash
git clone https://github.com/ngocdoan206/NHOM-4-PTUDTMDT-UEH.git
cd NHOM-4-PTUDTMDT-UEH/backend/PawCare.Web
```

## Cấu hình bí mật

Khóa bí mật và mật khẩu đặt bằng `dotnet user-secrets`, không ghi vào file trong repo.

| Tên khóa | Dùng để | Khi để trống |
|---|---|---|
| `Seed:AdminEmail`, `Seed:AdminPassword` | Tạo tài khoản Admin lúc nạp dữ liệu mẫu | Không có tài khoản Admin |
| `Seed:DemoCustomerPassword` | Tạo tài khoản khách demo và các đánh giá mẫu; từ 12/2026 còn nạp các tài khoản `@pawcare.test` (xem mục "Dữ liệu demo cục bộ") | Bỏ qua phần này |
| `Seed:Demo:Enabled` (bổ sung 12/2026) | Đặt `true` để chạy dữ liệu demo ngoài Development; ở Development dữ liệu demo luôn được phép chạy | Production không chạy dữ liệu demo |
| `Seed:KhachDemo:Enabled` (bổ sung 12/2026) | Đặt `true` để bổ sung dữ liệu cho tài khoản `khachdemo@pawcare.vn` đã có sẵn (xem mục "Dữ liệu demo cục bộ"); bật một lần rồi tắt | Tắt, không nạp gì |
| `Site:SomeeAds` (bổ sung 22/12/2026) | `true` (mặc định): gói Somee có quảng cáo ở đáy trang nên nút Trợ lý ≥ 88px và chân trang đệm 72px. Đặt `false` khi nâng gói / hết quảng cáo: nút Trợ lý hạ xuống, chân trang không đệm thêm (class `no-host-ads` trên `<body>`) | Coi như `true` |
| `Site:Phone` (bổ sung 22/12/2026) | Số điện thoại hiển thị ở chân trang, Hỏi đáp, Chính sách, Trợ lý, Thanh toán, Chi tiết đơn. Đổi số thật chỉ cần sửa khóa này, không sửa view | Dùng `BookingRules.ShopPhone` (số giả hiện tại) |
| `ConnectionStrings:DefaultConnection` (bổ sung 12/2026) | Chuỗi kết nối CSDL; trong repo chỉ có giá trị giữ chỗ | Web không kết nối được CSDL |
| `Smtp:Host`, `Smtp:Port`, `Smtp:FromName` (bổ sung 12/2026) | Máy chủ, cổng và tên người gửi của email OTP; `appsettings.json` có giá trị mẫu cho Gmail | Dùng giá trị mẫu |
| `VnPay:BaseUrl`, `VnPay:ReturnPath`, `VnPay:Version` (bổ sung 12/2026) | Địa chỉ cổng sandbox, đường dẫn nhận kết quả, phiên bản API; `appsettings.json` có giá trị mẫu | Dùng giá trị mẫu |
| `VnPay:TmnCode`, `VnPay:HashSecret` | Thanh toán VNPay sandbox | Ẩn lựa chọn VNPay |
| `Smtp:User`, `Smtp:Password` | Gửi mã OTP qua Gmail (dùng App Password) | Ở Development, mã in ra cửa sổ chạy web |
| `Media:IntroVideoYouTubeId` | Video giới thiệu trên YouTube | Không bắt buộc |

Cách đặt một khóa:

```bash
dotnet user-secrets set "Seed:AdminEmail" "<email>"
```

Mật khẩu cần tối thiểu 8 ký tự, có chữ và số. Bản ngày 15/12/2026: chuỗi kết nối mặc định trong `appsettings.json` trỏ tới LocalDB; muốn dùng máy chủ khác thì đặt `ConnectionStrings:DefaultConnection` trong user-secrets. Từ 16/12/2026 `appsettings.json` chỉ chứa giá trị giữ chỗ (`YOUR_...`), nên mọi máy đều phải đặt `ConnectionStrings:DefaultConnection` trong user-secrets, ví dụ với LocalDB: `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=<tên CSDL>;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"`.

## Tạo CSDL và dữ liệu mẫu

```bash
dotnet ef database update
```

Dữ liệu mẫu trong `Data/Seed/*.json` được nạp khi web khởi động. Mỗi phần chỉ nạp vào bảng còn trống, nên khởi động lại nhiều lần không bị nhân đôi. Muốn làm lại từ đầu trên máy mình: `dotnet ef database drop -f` rồi `dotnet ef database update`. Lệnh này xóa toàn bộ dữ liệu LocalDB của dự án.

**Mỗi lần `git pull`** (bổ sung 12/2026): chạy `git pull`, rồi `dotnet ef database update`, rồi `dotnet run`. Môi trường Development không tự áp migration; quên bước giữa thì web báo lỗi `Invalid column name` hoặc `Invalid object name`.

### Dữ liệu demo cục bộ

Bổ sung 12/2026. Dữ liệu demo gồm tài khoản `@pawcare.test` kèm bé, đơn, lịch và điểm thành viên để thử Lộ trình, Đặt lịch và Thành viên thân thiết. Chỉ chạy khi môi trường là Development hoặc cấu hình `Seed:Demo:Enabled = true`; Production mặc định không chạy, không bật dữ liệu demo ở môi trường thật.

| Khóa cấu hình | Dùng để |
|---|---|
| `Seed:DemoCustomerPassword` | Mật khẩu chung của các tài khoản demo (tự đặt, không ghi vào repo) |
| `Seed:Demo:Enabled` | Đặt `true` nếu muốn chạy demo ngoài Development |

Đặt bằng `dotnet user-secrets set "Seed:DemoCustomerPassword" "<mật khẩu>"` trong `backend/PawCare.Web`, chạy `dotnet ef database update` rồi khởi động web. Chạy lại nhiều lần không tạo trùng (nhận biết bằng email đuôi `@pawcare.test` và mã đơn `DEMO-...`).

| Email | Có gì |
|---|---|
| `khachmoi@pawcare.test` | Khách mới: chưa có bé, chưa có điểm |
| `khachbac@pawcare.test` | Hạng Bạc: 3 bé (Mochi Poodle, Miu mèo lông ngắn, Bơ Corgi), đơn hàng, lịch đã hoàn thành, đã hủy và sắp tới, điểm dùng được và điểm đang chờ 7 ngày, một voucher đổi từ điểm chưa dùng |
| `khachvang@pawcare.test` | Hạng Vàng: 2 bé (Đậu Shih Tzu, Xám mèo lông dài), một đơn đã hoàn trả để thấy điểm bị thu hồi, có mã quà hạng Vàng |

**Tài khoản khách demo chính `khachdemo@pawcare.vn`** (tài khoản có trong báo cáo đã nộp, do phần đánh giá mẫu tạo). Khi chạy demo cục bộ, tài khoản này được bổ sung: 2 bé (Mochi Poodle, Xám mèo Anh lông ngắn), hạng Bạc, điểm dùng được, điểm đang chờ, một lần thu hồi điểm, một voucher đổi sẵn chưa dùng, 4 đơn hàng đã giao, một lịch đã hoàn thành và một lịch sắp tới. Không đổi mật khẩu, không tạo lại tài khoản đã có.

**Mã giảm giá công khai để trình diễn** (tạo cùng dữ liệu demo, hạn tính từ ngày chạy; mọi mã dùng được cho cả đơn hàng lẫn đặt lịch vì hệ thống không giới hạn mã theo loại đơn):

| Mã | Loại | Điều kiện |
|---|---|---|
| `DEMO10` | Giảm 10%, tối đa 50.000 ₫ | Không đòi đơn tối thiểu |
| `DEMO50K` | Giảm 50.000 ₫ | Đơn từ 100.000 ₫ |
| `DEMODON500` | Giảm 15%, tối đa 100.000 ₫ | Đơn từ 500.000 ₫ (đơn nhỏ hơn thấy lỗi chưa đủ đơn) |
| `DEMOHETHAN` | Mã đã hết hạn từ hôm qua | Để thấy lỗi hết hạn |
| `DEMOHETLUOT` | Mã đã dùng hết lượt | Để thấy lỗi hết lượt |

**Hạng Bạc ổn định.** Hạng tính theo chi tiêu 12 tháng (không theo điểm) và tác vụ định kỳ hạ hạng sau ân hạn 30 ngày nếu chi tiêu không đủ, nên điều chỉnh điểm của quản trị không giữ được hạng Bạc. Dữ liệu demo đưa khachdemo lên Bạc bằng một bút toán Cộng có tiền tính điểm đúng ngưỡng Bạc, không gắn đơn, ghi chú bắt đầu bằng "Dữ liệu demo khachdemo", không chèn đơn giả. Hạng giữ ổn định trong 12 tháng kể từ lần nạp; sau đó tụt theo đúng luật. Chỉ mục duy nhất (đơn, Cộng) chỉ cho một bút toán Cộng không gắn đơn trong cả CSDL, nên cách này chỉ dùng cho một tài khoản.

**Cờ `Seed:KhachDemo:Enabled` (môi trường thật).** Dùng để khachdemo trên máy chủ thật cũng có bé, hạng Bạc, điểm và voucher đổi sẵn mà không bật dữ liệu demo đầy đủ. Mặc định tắt và không có trong `appsettings.json` hay `appsettings.Production.json` của repo. Bật một lần (biến môi trường hoặc cấu hình riêng của máy chủ), khởi động web, kiểm tra rồi tắt. Khi bật: chỉ khi `khachdemo@pawcare.vn` đã tồn tại (không có thì ghi cảnh báo và bỏ qua, không bao giờ tạo tài khoản); chỉ nạp 2 bé, điểm và hạng Bạc, một voucher gắn riêng cho tài khoản này, lịch sử điểm có cộng và thu hồi; không nạp đơn, lịch, mã giảm giá công khai, không đổi mật khẩu, không chạm tài khoản khác. Chạy lại không nhân đôi (khóa là ghi chú cố định trong sổ điểm); dữ liệu đã bị xóa sau lần đầu không được tạo lại. Không bật `Seed:Demo:Enabled` ở môi trường thật.

Dữ liệu demo không có tài khoản quản trị; tài khoản quản trị do người triển khai tự tạo và giữ bí mật. Điểm và hạng do `LoyaltyService` tính (hằng số trong `LoyaltyRules`); các đơn `DEMO-...` không tính vào doanh thu Dashboard. Một số việc thử nhanh: đăng nhập `khachmoi`, vào Lộ trình, chọn "Giống khác / giống lai", xem lộ trình rồi bấm "Đặt lịch ngày này" (bước 1 mở sẵn "Thêm nhanh bé" đã điền); đăng nhập `khachbac`, mở "Lấy từ hồ sơ bé", chọn Miu rồi đặt lịch (bé và dịch vụ chọn sẵn); đăng nhập `khachvang`, vào Thành viên để thấy điểm đã bị thu hồi một phần mà hạng Vàng vẫn giữ.

## Chạy web

```bash
dotnet run
```

Web mở tại `http://localhost:5211`. Cấu hình `https` trong `Properties/launchSettings.json` dùng thêm cổng 7036.

## Kiểm thử

Phạm vi, mức ưu tiên và danh sách test case nằm ở [TEST_PLAN.md](../TEST_PLAN.md).

**Test tự động (xUnit).** Từ thư mục gốc repo, cần SQL Server LocalDB (instance `MSSQLLocalDB`):

```bash
dotnet test backend/PawCare.slnx
dotnet test backend/PawCare.slnx --filter "FullyQualifiedName~LoyaltyRulesTests"   # chỉ một nhóm
```

Bản ngày 15/12/2026 có 25 test; từ 12/2026 bộ test có 156 phương thức kiểm thử, chạy thành 240 ca (20/12/2026: đạt hết); sau đợt giao diện Trang chủ, Giỏ hàng, Thành viên và Admin Điểm (22/12/2026) chạy thành 296 ca, đạt hết; sau đợt hoàn thiện giao diện (22/12/2026, đợt 3: lấp lánh, khối số liệu, Cam kết, thẻ hạng, chân trang, `Site:SomeeAds`, `Site:Phone`, seed demo theo ngày tương đối) chạy thành 339 ca, đạt hết (22/12/2026, thêm test chân trang và test Trang chủ không còn thanh "Đặt lịch" dính đáy). Đồng hồ giả lập bằng `FakeTimeProvider` nên không phải chờ thật.

- **Test hàm thuần và dịch vụ:** điểm và hạng thành viên (`LoyaltyRulesTests`, `LoyaltyHardeningTests`), chu kỳ và bản đồ Lộ trình (`CareCycleTests`, `CareFormTests`, `CareMapLayoutTests`), tuổi của bé (`PetTuoiTests`), OTP, gửi email, khóa đăng nhập, gợi ý tìm kiếm.
- **Test tích hợp** (`backend/PawCare.Tests/TichHop`): bảo mật và quyền sở hữu, đặt lịch và đua giờ, giá và voucher, Lộ trình sang Đặt lịch, Migrate trên CSDL trống và có dữ liệu cũ, dữ liệu demo, SEO (robots, sitemap, noindex, canonical, một thẻ h1 ở trang tài khoản).
- **`TestApp`** dựng cả ứng dụng trong bộ nhớ (môi trường Development) trên CSDL riêng `PawCareTest_<mã ngẫu nhiên>`, tự tạo bằng `Migrate()` và tự xóa khi xong, không chạm CSDL phát triển hay triển khai. Đăng nhập giả bằng header `X-Test-User` (thêm `X-Test-Role` để gán vai trò); mật khẩu tài khoản thử sinh ngẫu nhiên mỗi lần chạy. Mọi test dựng `ApplicationDbContext` qua `TestDbOptions` để model giống ứng dụng thật.
- **Máy chủ SQL khác LocalDB** (ví dụ container khi chạy CI): đặt biến môi trường `PAWCARE_TEST_CHUOI_KET_NOI` là chuỗi kết nối không có `Database=` (chỉ máy chủ và cách đăng nhập); mọi test, kể cả `TestApp`, tự thêm tên CSDL tạm.
- Chưa có test tự động cho VNPay, tác vụ nền (nhả giữ chỗ, không đến, điểm hết hạn) và hoàn tiền; các phần này kiểm thử thủ công theo TEST_PLAN.md. Không kiểm thử tải lớn và không kiểm thử giao dịch tiền thật.

**Kịch bản Playwright** thao tác như khách thật trên một web đang chạy, đối chiếu CSDL bằng `sqlcmd`. Chuẩn bị chung: Node.js, `sqlcmd`, và trong `tests/e2e`:

```bash
cd tests/e2e
npm install --no-save playwright
npx playwright install chromium
```

- **`f4-lo-trinh-dat-lich.js`** (bổ sung 12/2026): luồng Lộ trình sang Đặt lịch bằng tài khoản demo; kịch bản **ghi dữ liệu** nên chỉ chạy trên CSDL riêng. Tạo CSDL (`dotnet ef database update --project backend/PawCare.Web --connection "<chuỗi kết nối tới CSDL mới>"`), chạy web với CSDL đó và `Seed__Demo__Enabled=true`, `Seed__DemoCustomerPassword=<đặt riêng>`, `ASPNETCORE_ENVIRONMENT=Development`, `ASPNETCORE_URLS=http://localhost:5199`, rồi:

  ```bash
  F4_PASSWORD=<trùng Seed__DemoCustomerPassword> F4_DB=<tên CSDL> OUT_DIR=<thư mục ảnh> node f4-lo-trinh-dat-lich.js
  ```

  Biến tùy chọn: `BASE` (mặc định `http://localhost:5199`), `AXE_PATH` (đường dẫn `axe.min.js`, nếu có thì chạy thêm kiểm tra WCAG A/AA), `OUT_DIR` (nơi lưu ảnh và `f4-ket-qua.json`). Kết quả mẫu: `docs/testing/f4-lo-trinh-dat-lich-ket-qua.json`.

- **`trang-chu-thanh-vien.js`** (bổ sung 22/12/2026): khách chưa đăng nhập và `khachdemo` xem Trang chủ, thêm vào giỏ (ảnh bay, số lượng), khối điểm ở giỏ và thanh toán, đổi điểm, Admin > Điểm thân thiết thấy khách mới, Lộ trình 375 px. Ghi dữ liệu nên chỉ chạy trên CSDL riêng như kịch bản trên; Admin dùng tài khoản của CSDL đó. Chạy: `E2E_PASSWORD=<mật khẩu> E2E_ADMIN=<email admin> BROWSER=chromium node trang-chu-thanh-vien.js` (`BROWSER` có thể là `firefox` hoặc `webkit` sau `npx playwright install firefox webkit`).
- **`f16-f17.js`**: mã giảm giá và phí giao hàng, nhắm `http://localhost:5211` (máy local, không phải Somee). Script cần web đang chạy ở cổng 5211, dùng **CSDL LocalDB chính của dự án** (tên trong hằng `SQL_DB` đầu tệp), giả định CSDL còn sạch, và **ghi đè** ảnh cùng `ket-qua.md` trong `docs/testing/`. Cần `ADMIN_EMAIL`, `ADMIN_PASSWORD` (tài khoản quản trị đã seed, tự đặt) và `WEB_LOG` (đường dẫn `web.log` để đọc mã OTP khi đăng ký; chạy web bằng `dotnet run > web.log 2>&1`, để trống `Smtp__User` và `Smtp__Password`). Ngày 14/12/2026 mới chạy lại các bước TC05, TC08, TC09. Chạy: `node f16-f17.js`; kết quả ghi vào `tests/e2e/f16-f17-result.json` và `docs/testing/`.
- **Kịch bản chạy tay:** [tests/e2e/kich-ban-dong-thoi-diem.md](../tests/e2e/kich-ban-dong-thoi-diem.md), tranh chấp điểm thành viên bằng hai tab trình duyệt.

## Cấu trúc thư mục

```
backend/
  PawCare.Web/
    Areas/Identity/   Trang đăng ký, xác thực email
    Controllers/      Nhận yêu cầu, kiểm tra quyền và dữ liệu, gọi Service
    Services/         Quy tắc nghiệp vụ, tính giá, tác vụ nền, tích hợp ngoài
    Models/           Lớp dữ liệu
    ViewModels/       Dữ liệu cho trang
    ViewComponents/   Khối giao diện dùng lại
    Views/            Razor View
    Helpers/          Hàm hỗ trợ hiển thị
    Data/             ApplicationDbContext, Migrations, SeedData, Seed/*.json
    wwwroot/          CSS, JavaScript, ảnh
  PawCare.Tests/      Unit test xUnit
  PawCare.slnx
tests/e2e/            Kịch bản Playwright
docs/                 Tài liệu
frontend/             Bản frontend tĩnh (baseline, không sửa)
```

## Quy ước khi đóng góp

Quy ước nhánh và commit ghi ở [README](../README.md); quy ước viết mã ghi ở [AGENTS.md](../AGENTS.md).

- Trước khi làm việc mới: `git switch main` rồi `git pull`, sau đó tạo nhánh.
- Cần thêm hoặc sửa bảng thì báo nhóm trước. Kéo `main` mới nhất rồi mới chạy `dotnet ef migrations add <TenRoRang>`.
- Khi Pull Request xung đột ở `ApplicationDbContextModelSnapshot.cs`, giữ thay đổi của cả hai bên, sau đó chạy `dotnet ef migrations has-pending-model-changes` để kiểm tra snapshot khớp model. Lưu ý `dotnet ef migrations remove` ghi đè snapshot.
- Pull Request viết theo [mẫu](../.github/pull_request_template.md), có người duyệt khác người viết.
- Trước mỗi commit, xem `git status` và `git diff --cached`; không đưa lên `appsettings.Production.json`, file nén, thư mục `bin/`, `obj/` hay thư mục publish.
- Lỡ đẩy mật khẩu lên GitHub thì đổi mật khẩu ngay, rồi báo trưởng nhóm.

## Triển khai lên Somee

1. Đặt cấu hình thật trong `appsettings.Production.json`: chuỗi kết nối Somee và các khóa ở bảng trên. File này đã có trong `.gitignore`.
2. Publish ra một thư mục nằm ngoài repo:

   ```bash
   dotnet publish -c Release -o <thư-mục-publish>
   ```

3. Trong thư mục publish, chỉ giữ các runtime Windows (`runtimes/win`, `runtimes/win-x64`, `runtimes/win-x86`), xóa các thư mục runtime còn lại để giảm dung lượng.
4. Tải thư mục publish lên Somee.

Ở môi trường Production, ứng dụng tự áp migration khi khởi động, vì mạng của nhóm chặn cổng 1433 nên không chạy được lệnh từ máy tới CSDL Somee. Nếu áp migration lỗi, ứng dụng ghi log và dừng, không nạp dữ liệu vào CSDL thiếu bảng.

Ứng dụng nén phản hồi nhưng không nén HTML, vì nén HTML làm Somee không chèn được mã quảng cáo của gói miễn phí.

## Hạn chế đã biết

Các việc chưa làm sau đợt rà soát web ngày 19–20/12/2026:

- Cảnh báo gói NU1902 của `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15 chưa xử lý: nhóm giữ .NET 10 và không nhảy lên 11.x.
- Các ý tưởng không gian 3D (bước đặt lịch, trang trống, thẻ sản phẩm, trang chủ) chưa triển khai.
- Không bật dữ liệu demo ở môi trường production (`Seed:Demo:Enabled` chỉ đặt `true` ở máy phát triển).
- Dữ liệu demo cũ (tài khoản `khachdemo@pawcare.vn`, đơn `DEMO-DANHGIA`) có thể còn trên production từ trước khi seed bị chặn; nhóm tự quyết định có dọn hay không.
- Chưa chạy thử `.devcontainer/docker-compose.yml` sau khi đọc mật khẩu SQL từ biến `MSSQL_SA_PASSWORD` vì máy kiểm tra thiếu Docker.
- Nhóm lông chọn ở Lộ trình ("Giống khác / giống lai") chưa lưu vào hồ sơ bé; cần thêm cột và migration nên chờ nhóm quyết định.
- Bộ test cần SQL Server (LocalDB hoặc máy chủ khác qua `PAWCARE_TEST_CHUOI_KET_NOI`), chưa chạy được trên CI Linux không có SQL Server.
- Chưa đo hiệu năng trên Somee và chưa quét khả năng truy cập các trang quản trị cùng bước 2, 3 của Đặt lịch.

## Giao diện và dữ liệu demo (đợt 22/12/2026)

- **Dải chào Trang chủ** (`Services/LoiChaoChamSoc.cs`): 6 trạng thái (còn 1–7 ngày, hôm nay, quá hạn 1–30 ngày, quá hạn trên 30 ngày nói theo tháng/năm, chưa có lịch sử); ẩn khi còn hơn `NgayNhacTruoc = 7` ngày hoặc không tính được. Dùng nhóm lông `CareBreeds` và cách sinh mốc `CareService.SinhNgay` như trang Lộ trình, nên một bé chỉ có một "lần chăm sóc gần nhất": sau 36 ngày kể từ lần cắt tỉa thì mốc kế tiếp là quá hạn tắm chứ không phải sắp đến hạn cắt tỉa.
- **Tóm tắt điểm ở giỏ/thanh toán:** partial `_TomTatDiem`, số do `LoyaltyRules.GoiY` / `LoyaltyService.GoiYDonAsync` tính ở máy chủ; trình duyệt chỉ đổi chữ. Hạng Bạc/Vàng miễn phí giao theo `LoyaltyRules.CacHang`.
- **Đổi điểm:** thẻ thông báo thành công/lỗi ở trang Thành viên, nút "Chép mã" dùng clipboard API và có phương án dự phòng.
- **Admin > Điểm thân thiết:** `LoyaltyService.TimKhachAsync` liệt kê mọi khách trừ Admin (khách chưa có tài khoản điểm hiện hạng Thành viên, 0 điểm, không tạo dòng khi xem), lọc/sắp xếp/phân trang 20 dòng, có cột "Chờ đến" và "Chi tiêu 12 tháng". Lọc và sắp xếp làm trong bộ nhớ sau một truy vấn khách và một truy vấn gộp sổ điểm, đủ cho quy mô tiệm.
- **Dữ liệu demo theo ngày tương đối:** đơn `DEMO-DANHGIA` của khachdemo (`SeedData.SeedDemoReviewsAsync`): Đậu cắt tỉa cách `NgayCatTiaGanNhatDemo = 36` ngày và tắm cách `NgayTamGanNhatDemo = 22` ngày, các bé còn lại cách 12–20 ngày; đơn `DEMO-KD-05` / `DEMO-KD-06` theo `SeedDemo.NgayCatTiaGanNhatKhachDemo` và `NgayLichSapToiKhachDemo`. Chạy lại tự dời ngày cũ về đúng, không nhân đôi, chỉ đụng đơn mã `DEMO-` của khachdemo. Production vẫn tắt `Seed:Demo:Enabled`.
- **Số điện thoại:** `Site:Phone` do `SiteSeo.Phone` đọc và dùng cho footer, Hỏi đáp, Chính sách, Trợ lý, Thanh toán, Chi tiết đơn, Giới thiệu, trang Giữ chỗ. Ngoại lệ: `BookingRules.LockedMessage` (thông báo tài khoản bị khóa đặt online) là chuỗi tĩnh trong service nên vẫn in số mặc định `BookingRules.ShopPhone`; đổi số thật thì sửa cả hằng này.
- **`Site:SomeeAds`:** `true` (mặc định) chừa chỗ quảng cáo của Somee, `false` hạ nút Trợ lý và bỏ đệm chân trang; đọc qua `SiteSeo.SomeeAds` vào class `has-host-ads` / `no-host-ads` của `<body>`.

## Quy tắc khối "PawCare trong vài con số" (Trang chủ)

Ngưỡng nằm ở `Services/ThongKeTrangChu.cs`: dịch vụ ≥ 1, groomer ≥ 1, giống có lộ trình ≥ 1 (số giống lấy từ `CareBreeds`), điểm đánh giá chỉ hiện khi từ 5 lượt (`NguongDanhGia`), số bé đã chăm chỉ hiện khi từ 30 (`NguongBe`, không tính lịch hẹn mẫu `DEMO-`). Khối chỉ hiện khi có từ 3 ô đạt (`ToiThieuMuc`). Muốn đổi ngưỡng chỉ sửa các hằng số ở file này và test `ThongKeTrangChuTests`.

## Kiểm thử giao diện (22/12/2026)

- `tests/e2e/trang-chu-thanh-vien.js`: ma trận Trang chủ, Thành viên, Giỏ, Thanh toán, Lộ trình ở 320/375/768/1024/1440 px (bình thường và `reducedMotion`): không tràn ngang, một h1, không lỗi console, sao lấp lánh không đè chữ, hiệu ứng dừng khi giảm chuyển động; phần 9 kiểm Trang chủ điện thoại (320/375/430 px) không còn phần tử dính ở đáy, không tràn ngang, Trợ lý không che dòng bản quyền; phần 8 kiểm chân trang (cùng chiều rộng container ở 1024/1440, bản quyền căn giữa, đủ cún và mèo ở 320/375/430, không bị nút Trợ lý che, cả `has-host-ads` và `no-host-ads`). Chạy: `E2E_PASSWORD=<mật khẩu> E2E_ADMIN=<email admin> [BROWSER=chromium|firefox|webkit] [OUT_DIR=<thư mục ảnh>] node trang-chu-thanh-vien.js`. Ảnh chụp mới nhất: `D:\pawcare\05_KiemThu_hoan_thien\bo-sung-22-12-v3b\`.
- `tests/e2e/tuong-phan.js`: in bảng tỉ lệ tương phản (chữ thường ≥ 4,5:1, chữ lớn và biểu tượng ≥ 3:1), tính cặp xấu nhất trên nền gradient. Chạy: `E2E_PASSWORD=<mật khẩu> [OUT_FILE=<.md>] node tuong-phan.js`.

## Hạn chế bổ sung (22/12/2026)

- Ảnh minh họa trong `HuongDanSuDung.md` chưa chụp lại sau đợt giao diện mới (danh sách ảnh cũ nằm ở báo cáo của đợt này).
- `BookingRules.LockedMessage` chưa đọc `Site:Phone` (xem trên).
