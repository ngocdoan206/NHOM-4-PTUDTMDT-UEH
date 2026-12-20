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
| `Seed:DemoCustomerPassword` | Tạo tài khoản khách demo và các đánh giá mẫu; từ 12/2026 còn nạp các tài khoản `@pawcare.test` (xem [DEMO.md](DEMO.md)) | Bỏ qua phần này |
| `Seed:Demo:Enabled` (bổ sung 12/2026) | Đặt `true` để chạy dữ liệu demo ngoài Development; ở Development dữ liệu demo luôn được phép chạy | Production không chạy dữ liệu demo |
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

**Dữ liệu demo** (bổ sung 12/2026): đặt `Seed:DemoCustomerPassword` để nạp tài khoản `@pawcare.test`, bé, đơn và điểm mẫu. Dữ liệu này chỉ chạy ở Development hoặc khi `Seed:Demo:Enabled = true`.

## Chạy web

```bash
dotnet run
```

Web mở tại `http://localhost:5211`. Cấu hình `https` trong `Properties/launchSettings.json` dùng thêm cổng 7036.

## Kiểm thử

Phạm vi, mức ưu tiên và danh sách test case nằm ở [TEST_PLAN.md](../TEST_PLAN.md). Cách chạy test, bộ test tích hợp và kịch bản Playwright mới (bổ sung 12/2026) ghi ở [KIEM_THU.md](KIEM_THU.md).

**Unit test** (chạy từ thư mục gốc repo):

```bash
dotnet test backend/PawCare.Tests
```

Từ 12/2026 bộ test có thêm test tích hợp dựng ứng dụng thật trên LocalDB riêng, tự tạo và tự xóa CSDL `PawCareTest_<mã ngẫu nhiên>`, nên cần SQL Server LocalDB; chạy toàn bộ bằng `dotnet test backend/PawCare.slnx` (216 ca ở bản ngày 19/12/2026; bản ngày 15/12/2026 có 25 test).

**Kịch bản Playwright** `tests/e2e/f16-f17.js` kiểm thử mã giảm giá và phí giao hàng. Script cần web đang chạy ở cổng 5211, CSDL LocalDB còn sạch, biến môi trường `ADMIN_EMAIL` và `ADMIN_PASSWORD` trùng với tài khoản Admin đã seed.

```bash
cd tests/e2e
npm install --no-save playwright
npx playwright install chromium
node f16-f17.js
```

Kết quả ghi vào `tests/e2e/` và `docs/testing/`.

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
