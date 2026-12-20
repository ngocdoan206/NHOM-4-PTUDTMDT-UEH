# Kiểm thử PawCare

Hướng dẫn chạy kiểm thử tự động, mô tả cách bộ test dựng CSDL riêng, ma trận kiểm thử lấy từ các test thật và kết quả chạy gần nhất. Phạm vi, mức ưu tiên và test case thủ công ở [TEST_PLAN.md](../TEST_PLAN.md); cài đặt môi trường ở [TaiLieuChoNhaPhatTrien.md](TaiLieuChoNhaPhatTrien.md).

Cập nhật: 19/12/2026.

## Mục lục

1. [Chạy test tự động](#1-chạy-test-tự-động)
2. [TestApp và CSDL LocalDB riêng](#2-testapp-và-csdl-localdb-riêng)
3. [Ma trận kiểm thử](#3-ma-trận-kiểm-thử)
4. [Kịch bản Playwright](#4-kịch-bản-playwright)
5. [Kết quả gần nhất](#5-kết-quả-gần-nhất)
6. [Giới hạn](#6-giới-hạn)

## 1. Chạy test tự động

Từ thư mục gốc repo, cần SQL Server LocalDB (instance `MSSQLLocalDB`):

```bash
dotnet test backend/PawCare.slnx
```

Chỉ build hoặc chỉ chạy một nhóm:

```bash
dotnet build backend/PawCare.slnx
dotnet test backend/PawCare.slnx --filter "FullyQualifiedName~LoyaltyRulesTests"
```

Bộ test dùng xUnit và `Microsoft.AspNetCore.Mvc.Testing`; đồng hồ giả lập bằng `FakeTimeProvider` nên không phải chờ thật. Một số test cũ (`EmailOtpServiceTests`, `GoiYTimKiemTests`, `KhoaDangNhapTests`) đọc biến môi trường `PAWCARE_TEST_CHUOI_KET_NOI` để đổi máy chủ SQL (mặc định LocalDB); `TestApp` luôn dùng LocalDB.

## 2. TestApp và CSDL LocalDB riêng

`backend/PawCare.Tests/TichHop/TestApp.cs` dựng cả ứng dụng thật trong bộ nhớ (`WebApplicationFactory`), môi trường Development, với:

- **CSDL riêng, tên ngẫu nhiên:** `PawCareTest_<guid>` trên `(localdb)\MSSQLLocalDB`, tạo bằng `Database.Migrate()` trước khi ứng dụng khởi động và xóa khi bộ test kết thúc. Không bao giờ chạm CSDL phát triển hay CSDL triển khai. Các test cũ dùng CSDL tạm `PawCare_Test_<guid>`, test migration dùng `PawCareTest_mig_<guid>`; tất cả đều tự xóa.
- **Đăng nhập giả:** gửi header `X-Test-User` chứa id người dùng; thiếu header thì coi như chưa đăng nhập và chuyển về trang Đăng nhập, giống ứng dụng thật.
- **Mật khẩu tài khoản thử** sinh ngẫu nhiên mỗi lần chạy, không có giá trị cố định trong mã.
- **Một ứng dụng cho cả bộ test:** các lớp dùng chung `[Collection("app")]`.
- **`TestDbOptions`:** mọi test dựng `ApplicationDbContext` qua lớp này để model giống ứng dụng thật (độ dài khóa Identity 128), tránh cảnh báo model chập chờn. Giải thích ở [RA_SOAT_WEB.md](RA_SOAT_WEB.md), mục 4.

## 3. Ma trận kiểm thử

Bộ test có 133 phương thức kiểm thử (`[Fact]`, `[Theory]`), chạy thành 216 ca. Bảng dưới lấy từ tên và nội dung các test trong `backend/PawCare.Tests`.

### Test hàm thuần và dịch vụ (không dựng ứng dụng)

| Nhóm | Tệp | Số test | Kiểm tra |
|---|---|---|---|
| Điểm thành viên: quy tắc | `LoyaltyRulesTests` | 10 | Công thức điểm (ví dụ 1.250.000 ₫), làm tròn xuống, giá trị voucher và đơn tối thiểu, mức giảm không quá 20%, miễn phí giao từ hạng Bạc, hạng kế tiếp, năm hạng, mã voucher ngẫu nhiên |
| Điểm thành viên: siết luồng | `LoyaltyHardeningTests` | 13 | Ngày tặng quà Vàng sau 7 ngày, thu hồi điểm (trả đủ, một phần, nhiều lần, điểm nợ), kiểm tra điều chỉnh tay (hợp lệ, tự chỉnh, vượt hạn mức 24 giờ), điểm cộng tay dùng ngay |
| Lộ trình: chu kỳ | `CareCycleTests` | 4 | Chó xoăn: ngày cắt tỉa gộp mốc tắm, không lặp ngày; tính lại từ hôm nay khi quá 90 ngày |
| Lộ trình: biểu mẫu | `CareFormTests` | 11 | Giống bắt buộc, giống của loài khác bị từ chối, loài hoặc lông ngoài enum không gây lỗi 500, ngày làm đẹp ở tương lai bị từ chối, đường dẫn Đặt lịch có hồ sơ hoặc nhập tay |
| Lộ trình: bản đồ | `CareMapLayoutTests` | 11 | Bố cục bản đồ 3 chặng: cờ và quà ở đầu cuối, mốc kế tiếp, bỏ mốc ngoài khung 90 ngày, tổng giá mỗi chặng, nhãn khoảng ngày |
| Tuổi của bé | `PetTuoiTests` | 13 | Tính tuổi theo tháng tròn, ngày ghi ở tương lai, ghi tuổi và giữ hoặc đặt lại mốc ghi, kiểm tra biểu mẫu (tổng trên 360 tháng báo lỗi) |
| OTP xác thực email | `EmailOtpServiceTests` | 11 | Nhập đúng, sai 5 lần, hết hạn 10 phút, gửi lại sau 60 giây, giới hạn 5 lần mỗi giờ (cửa sổ trượt), không lưu mã gốc, mã cũ vô hiệu khi có mã mới |
| Gửi email | `EmailSenderTests` | 5 | Cấu hình thiếu hoặc đủ, Production thiếu cấu hình trả lỗi, Development vẫn coi như đã gửi, nội dung email |
| Khóa đăng nhập | `KhoaDangNhapTests` | 4 | Sai 5 lần thì khóa, hết hạn khóa, thông báo giống nhau cho email không tồn tại, làm tròn lên số phút còn lại |
| Gợi ý tìm kiếm | `GoiYTimKiemTests` | 2 | Gõ không dấu ra tên có dấu, tối đa 6 mục, bỏ hàng đã ẩn |

### Test tích hợp (dựng ứng dụng bằng TestApp)

| Nhóm | Tệp | Số test | Kiểm tra |
|---|---|---|---|
| Bảo mật | `TichHop/BaoMatTests` | 11 | Sửa, xóa bé của người khác trả 404; xem đơn của người khác trả 404; tên bé chứa script được mã hóa khi in; `ReturnUrl` nội bộ giữ chuỗi truy vấn; giới hạn 10 bé; thêm nhanh bé chỉ nhận 5 lần mỗi phút; giống lai có nhóm lưu vào hồ sơ |
| Đặt lịch | `TichHop/DatLichFTests` | 12 | Từ chối: bé của người khác, bé đã xóa, dịch vụ không tồn tại hoặc sai loài, quá hạn đặt trước, quá 3 bé hoặc 4 dịch vụ; thiếu token chống giả mạo bị từ chối; đua giờ (hai tab cùng bé cùng giờ, hai khách cùng groomer cùng giờ) chỉ một người giữ được; hết hạn giữ thì xác nhận thất bại và giờ được trả lại |
| Giá và quyền sở hữu | `TichHop/GiaVaSoHuuTests` | 10 | Giá gửi từ trình duyệt bị bỏ qua, giá lấy từ CSDL; áp mã do máy chủ tính giảm giá; áp mã vào đơn người khác không đổi đơn và không tiêu lượt; voucher đổi điểm của người khác bị từ chối; khách không có điểm không đổi được; khách thường không vào được trang quản trị; hủy đơn người khác phản hồi như đơn không tồn tại; đua giờ một groomer; hết hạn giữ giờ thì khách khác giữ được đúng giờ đó |
| Lộ trình và Đặt lịch | `TichHop/LoTrinhDatLichTests` | 10 | Bé của người khác bị bỏ qua, không lộ dữ liệu; nút Đặt lịch mang `petId`, dịch vụ, ngày; cân nặng lệch hồ sơ thì bỏ `petId`; giống ngoài danh sách báo lỗi dưới ô; cân nặng `6,5` và `6.5` đều ra lộ trình; chưa đăng nhập chuyển về đăng nhập giữ chuỗi truy vấn; nhập tay mở sẵn Thêm nhanh bé; ngày quá khứ không chọn sẵn; khối nguồn tham khảo |
| Migration | `TichHop/MigrateTests` | 2 | `Migrate()` trên CSDL trống không cảnh báo model; trên CSDL có dữ liệu cũ vẫn giữ dữ liệu và đổi ngày sinh thành tuổi |
| Dữ liệu demo | `TichHop/SeedDemoTests` | 4 | Điều kiện chạy (môi trường và `Seed:Demo:Enabled`); chạy hai lần không trùng tài khoản và bé; lịch sử demo: hạng Bạc có điểm dùng được và voucher chưa dùng, hạng Vàng có quà và điểm bị thu hồi |

### Chưa có test tự động

Các phần sau được kiểm thử thủ công theo [TEST_PLAN.md](../TEST_PLAN.md): thanh toán VNPay (chữ ký, kết quả trả về), hoàn tiền khi hủy lịch và lỡ hẹn tự động, giỏ hàng và tồn kho, Dashboard, kéo thả lịch, đánh giá. Kịch bản tranh chấp điểm thành viên chạy tay ở [tests/e2e/kich-ban-dong-thoi-diem.md](../tests/e2e/kich-ban-dong-thoi-diem.md).

## 4. Kịch bản Playwright

Các kịch bản trong `tests/e2e/` thao tác như khách thật trên một web đang chạy, đối chiếu CSDL bằng `sqlcmd`. Chuẩn bị chung: Node.js, `sqlcmd`, và trong `tests/e2e`:

```bash
npm install --no-save playwright
npx playwright install chromium
```

### `f4-lo-trinh-dat-lich.js`: Lộ trình, Đặt lịch, dữ liệu demo

Chạy luồng Lộ trình sang Đặt lịch bằng các tài khoản demo `@pawcare.test`: nhập tay và thêm nhanh bé, lấy bé từ hồ sơ, chưa đăng nhập rồi quay lại, bé của người khác bị bỏ qua, đặt lịch có voucher rồi hủy đơn (lượt voucher được trả lại), mở từng liên kết nguồn tham khảo. Kịch bản **ghi dữ liệu** (tạo bé, đơn) nên phải chạy trên CSDL riêng.

1. Tạo CSDL riêng và đặt tên, ví dụ `PawCare_F4_<số>`:

   ```bash
   dotnet ef database update --project backend/PawCare.Web --connection "Server=(localdb)\MSSQLLocalDB;Database=<tên CSDL>;Trusted_Connection=True;TrustServerCertificate=True"
   ```

2. Chạy web với CSDL đó, bật dữ liệu demo và mật khẩu demo ngẫu nhiên (đặt bằng biến môi trường, không ghi vào file, không in ra):

   ```bash
   ConnectionStrings__DefaultConnection="Server=(localdb)\MSSQLLocalDB;Database=<tên CSDL>;Trusted_Connection=True;TrustServerCertificate=True" \
   Seed__Demo__Enabled=true Seed__DemoCustomerPassword=<đặt riêng> \
   ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5199 \
   dotnet run --project backend/PawCare.Web --no-launch-profile
   ```

3. Chạy kịch bản (mật khẩu trùng với `Seed__DemoCustomerPassword`):

   ```bash
   cd tests/e2e
   F4_PASSWORD=<đặt riêng> F4_DB=<tên CSDL> OUT_DIR=<thư mục ảnh> node f4-lo-trinh-dat-lich.js
   ```

   Biến tùy chọn: `BASE` (mặc định `http://localhost:5199`), `AXE_PATH` (đường dẫn `axe.min.js`, nếu có thì chạy thêm kiểm tra WCAG A/AA), `OUT_DIR` (nơi lưu ảnh và `f4-ket-qua.json`).

Kết quả mẫu đã lưu ở [docs/testing/f4-lo-trinh-dat-lich-ket-qua.json](testing/f4-lo-trinh-dat-lich-ket-qua.json).

### `f16-f17.js`: mã giảm giá và phí giao hàng

Kiểm thử F16 (mã giảm giá) và F17 (phí giao hàng) trên web chạy ở cổng 5211. Lưu ý: kịch bản dùng **CSDL LocalDB chính của dự án** (tên ghi trong hằng `SQL_DB` đầu tệp), giả định CSDL chưa có dữ liệu thử cũ và **ghi đè** ảnh, `ket-qua.md` trong `docs/testing/`. Chỉ chạy khi chấp nhận hai điều đó.

1. Bật web ở Development, để trống `Smtp__User`, `Smtp__Password` và ghi đầu ra ra tệp: `dotnet run > web.log 2>&1`.
2. Đặt biến môi trường `ADMIN_EMAIL`, `ADMIN_PASSWORD` (tài khoản Admin đã seed) và `WEB_LOG` (đường dẫn `web.log`, để đọc mã OTP khi đăng ký).
3. Chạy:

   ```bash
   cd tests/e2e
   node f16-f17.js
   ```

Kết quả ghi ở `tests/e2e/f16-f17-result.json` và `docs/testing/`. Theo ghi chú đầu tệp, ngày 14/12/2026 mới chạy lại các bước TC05, TC08, TC09; các bước còn lại chưa chạy lại trên bản web hiện tại.

### Kịch bản chạy tay

[tests/e2e/kich-ban-dong-thoi-diem.md](../tests/e2e/kich-ban-dong-thoi-diem.md): tranh chấp điểm thành viên bằng hai tab trình duyệt.

## 5. Kết quả gần nhất

Chạy ngày 19/12/2026 trên máy phát triển (Windows, .NET 10, SQL Server LocalDB 2019).

| Hạng mục | Kết quả |
|---|---|
| `dotnet build backend/PawCare.slnx` | 0 lỗi, 16 cảnh báo (đã biết: `CS8632`, `CS9113`, `CS0105`) |
| `dotnet test backend/PawCare.slnx` | Đạt 216/216 ca, 0 lỗi, 0 bỏ qua |
| `f4-lo-trinh-dat-lich.js` (không bật axe) | Đạt 24/24 bước, gồm cả 3 liên kết nguồn tham khảo trả HTTP 200 |

Bản ghi các lần kiểm thử thủ công và trên môi trường triển khai trước đó: [docs/testing/test-report-buoi2.md](testing/test-report-buoi2.md), [docs/testing/ket-qua-somee-14-12.md](testing/ket-qua-somee-14-12.md), [docs/testing/F16/ket-qua.md](testing/F16/ket-qua.md).

## 6. Giới hạn

- Bộ test cần SQL Server LocalDB nên chưa chạy được trên Linux hoặc CI thông thường; muốn chạy cần máy chủ SQL Server riêng (các test cũ hỗ trợ `PAWCARE_TEST_CHUOI_KET_NOI`, `TestApp` chưa đọc biến này).
- Chưa có test tự động cho VNPay, tác vụ nền (nhả giữ chỗ, không đến, điểm hết hạn) và hoàn tiền.
- Không kiểm thử tải lớn và không kiểm thử giao dịch tiền thật.
