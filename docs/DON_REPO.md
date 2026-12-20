# Ghi chép dọn repo

Cập nhật: 20/12/2026. Báo cáo đồ án đã nộp ghi nhiều đường dẫn tới repo nên mọi tài liệu, thư mục ảnh, thư mục kiểm thử và mã nguồn mà báo cáo có thể trích đều được giữ nguyên tên và vị trí. Chỉ ứng viên nằm ngoài các đường dẫn đó mới được nêu để nhóm quyết định.

## 1. Đã xóa

Không có. Đợt này không xóa file nào trong repo.

## 2. Chờ nhóm quyết định (ngoài các đường dẫn cần giữ)

| Đường dẫn | Vì sao nghi thừa | Vì sao chưa xóa |
|---|---|---|
| `docs/giao-viec/*.md` | Phiếu giao việc đầu dự án, không còn dùng để làm việc | Có giá trị lịch sử phân công; cần hỏi nhóm xem báo cáo có trích không |
| `backend/db/deploy.sql`, `backend/db/flash-sale-gia-han-4-ngay.sql` | Script chạy một lần; hiện migration tự áp dụng | Chỉ còn tài liệu cũ nhắc; flash sale có thể cần chạy lại |

## 3. Giữ nguyên dù trông thừa

| Đường dẫn | Lý do giữ |
|---|---|
| `README.md`, `CHANGELOG.md`, `TEST_PLAN.md`, `AGENTS.md`, `AI_USAGE_LOG.md` | Báo cáo đã nộp ghi đường dẫn tới các file này |
| `docs/architecture.md`, `docs/database-design.md`, `docs/business-workflow.md`, `docs/requirements.md`, `docs/ui-design.md`, `docs/project-plan.md`, `docs/competitor-analytics.md`, `docs/HuongDanSuDung.md`, `docs/TaiLieuChoNhaPhatTrien.md` | Báo cáo đã nộp ghi đường dẫn; nội dung gốc giữ nguyên, chỉ thêm mục "Cập nhật sau 16/12/2026" ở cuối |
| `docs/images/hdsd/` (mọi ảnh, gồm `kh03-1.png`, `kh03-3.png`, `kh12-1.png` không còn được hướng dẫn nhắc tới ở phần cập nhật) | Đường dẫn cần giữ; hướng dẫn gốc vẫn dùng |
| `docs/screenshots/` (mọi ảnh, hai file không đuôi "Xem chi tiết dv", "Xem chi tiết sp", thư mục `responsive-va-effect`, `README.md` gần như rỗng) | Đường dẫn cần giữ; có thể là bằng chứng nộp báo cáo |
| `docs/testing/` (ảnh kiểm thử, `test-booking.js`, `test-report-buoi2.md`, `ket-qua-somee-14-12.md`) | Đường dẫn cần giữ; `f16-f17.js` còn ghi đè thư mục này |
| `tests/e2e/` (kể cả `f16-f17.js`) | Đường dẫn cần giữ, không sửa |
| `backend/PawCare.Web/`, `backend/PawCare.Tests/`, `.devcontainer/` | Đường dẫn cần giữ |
| `frontend/`, `.github/workflows/pages.yml` | Bản frontend tĩnh làm baseline, GitHub Pages đang dùng |
| `backend/PawCare.Web/wwwroot/images/logo/logo-full.png`, `lo-trinh/icon-*.webp` | Có trong bảng ảnh; trang Lộ trình ghép tên ảnh khi chạy |
| Các file `.gitkeep` | Giữ thư mục rỗng trong Git |

## 4. Cấu hình `.gitignore`

Đã bổ sung vào `.gitignore` gốc: `.vs/`, `*.user`, `*.pfx`, `*.mdf`, `*.ldf`, `test-results/`, `TestResults/`, `playwright-report/`. Các mục `bin/`, `obj/`, `appsettings.Production.json`, `.env` đã có sẵn.

## 5. Quét bí mật trong file đã được Git theo dõi

Không có `appsettings.Production.json`, `.pfx`, `.env`, `.pubxml` nằm trong Git; `appsettings.json` chỉ chứa giá trị giữ chỗ. Ba chỗ cần nhóm xem (không in giá trị ở đây, không sửa lịch sử Git, không sửa các file thuộc danh sách cần giữ):

| Vị trí | Nội dung |
|---|---|
| `.devcontainer/docker-compose.yml` dòng 8 và 17 | Mật khẩu SQL Server của container phát triển |
| `tests/e2e/f16-f17.js` dòng 21 | Hằng mật khẩu của tài khoản thử tự tạo |
| `README.md` mục "Triển khai" | Tài khoản dùng thử kèm mật khẩu, giữ nguyên như bản nộp; mật khẩu này nên được đổi hoặc tài khoản được vô hiệu hóa sau khi chấm điểm |
