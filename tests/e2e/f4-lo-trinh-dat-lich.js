// F4: chạy thử thật luồng Lộ trình -> Đặt lịch bằng tài khoản demo (@pawcare.test) trên web đang chạy ở Development.
// Chuẩn bị: tạo database riêng (dotnet ef database update --connection ...), bật web với biến môi trường
//   ConnectionStrings__DefaultConnection, Seed__DemoCustomerPassword, ASPNETCORE_URLS=http://localhost:5199
// Chạy: F4_PASSWORD=<mật khẩu demo> F4_DB=<tên database> AXE_PATH=<axe.min.js> OUT_DIR=<thư mục ảnh> node f4-lo-trinh-dat-lich.js
// Mật khẩu chỉ đọc từ biến môi trường, không ghi vào file và không in ra.
const { chromium } = require('playwright');
const { execFileSync } = require('child_process');
const fs = require('fs');
const path = require('path');

const BASE = process.env.BASE || 'http://localhost:5199';
const PASSWORD = process.env.F4_PASSWORD;
const DB = process.env.F4_DB;
const OUT = process.env.OUT_DIR || __dirname;
const AXE = process.env.AXE_PATH;
if (!PASSWORD || !DB) throw new Error('Thiếu F4_PASSWORD hoặc F4_DB');
fs.mkdirSync(OUT, { recursive: true });
const results = [];
const ghi = (buoc, ok, chiTiet) => { results.push({ buoc, ok, chiTiet }); console.log((ok ? 'DAT   ' : 'LOI   ') + buoc + (chiTiet ? ' | ' + chiTiet : '')); };
const sql = (q) => execFileSync('sqlcmd', ['-S', '(localdb)\\MSSQLLocalDB', '-d', DB, '-h', '-1', '-W', '-Q', 'SET NOCOUNT ON; ' + q], { encoding: 'utf8' }).trim();

async function dangNhap(page, email) {
  await page.goto(BASE + '/Account/Login');
  await page.fill('input[type=email]', email);
  await page.fill('input[type=password]', PASSWORD);
  await Promise.all([page.waitForURL(u => !u.pathname.includes('/Account/Login')), page.click('button[type=submit].btn-primary')]);
}

async function axe(page, ten) {
  if (!AXE) return;
  await page.addScriptTag({ path: AXE });
  const kq = await page.evaluate(async () => (await axe.run(document, { runOnly: ['wcag2a', 'wcag2aa'] })).violations
    .map(v => ({ id: v.id, tacDong: v.impact, soNut: v.nodes.length, vd: v.nodes.slice(0, 2).map(n => n.target.join(' ')) })));
  const tuongPhan = kq.filter(v => v.id === 'color-contrast');
  ghi('axe ' + ten + ': không có lỗi tương phản', tuongPhan.length === 0, JSON.stringify(tuongPhan));
  ghi('axe ' + ten + ': tổng số nhóm lỗi WCAG A/AA', kq.length === 0, JSON.stringify(kq));
}

(async () => {
  const browser = await chromium.launch();
  const ctx = await browser.newContext({ viewport: { width: 1280, height: 900 }, locale: 'vi-VN' });
  const page = await ctx.newPage();
  page.on('pageerror', e => ghi('Lỗi JavaScript trên trang ' + page.url(), false, e.message + ' ' + (e.stack || '').split('\n')[1]));

  // ---- Kịch bản 1: khách mới nhập tay giống lai rồi Thêm nhanh bé
  await dangNhap(page, 'khachmoi@pawcare.test');
  await page.goto(BASE + '/LoTrinh');
  ghi('Lộ trình: cân nặng để trống, gợi ý "VD: 6,5"', (await page.inputValue('#WeightText')) === '' && (await page.getAttribute('#WeightText', 'placeholder')) === 'VD: 6,5');
  await page.click('button:has-text("Xem lộ trình")');
  ghi('Lộ trình: thiếu giống và cân nặng thì báo lỗi dưới từng ô', (await page.textContent('#Breed-err')).includes('Chọn giống') && (await page.textContent('#WeightText-err')).includes('1 đến 70'));
  await page.fill('#Breed', 'Con rồng');
  await page.fill('#WeightText', '6,5');
  await page.click('button:has-text("Xem lộ trình")');
  ghi('Lộ trình: giống ngoài danh sách bị từ chối', (await page.textContent('#Breed-err')).includes('Chọn giống trong danh sách'));
  await page.fill('#Breed', 'Giống khác / giống lai');
  await page.dispatchEvent('#Breed', 'change');
  await page.selectOption('#Group', 'cho-xoan');
  await Promise.all([page.waitForURL(/go=1/), page.click('button:has-text("Xem lộ trình")')]);
  ghi('Lộ trình: giống lai + nhóm xoăn ra bản đồ, có dòng khoảng', (await page.locator('#ban-do').count()) > 0 && (await page.textContent('.lt-khoang')).includes('Tắm mỗi 4 đến 8 tuần'));
  await page.screenshot({ path: path.join(OUT, 'lo-trinh-ket-qua.png'), fullPage: true });
  await axe(page, 'Lộ trình (có kết quả)');
  const nut = page.locator('a[href^="/Booking?"]').first();
  const href = await nut.getAttribute('href');
  ghi('Nút Đặt lịch mang loài, giống, cân nặng, lông, nhóm, ngày, dịch vụ', /species=1/.test(href) && /weightKg=6.5/.test(href) && /group=cho-xoan/.test(href) && /ngay=/.test(href) && /serviceIds=/.test(href), href);
  await Promise.all([page.waitForURL(/\/Booking/), nut.click()]);
  await page.waitForSelector('#quick-add:not([hidden])');
  ghi('Đặt lịch: "Thêm nhanh bé" mở sẵn, điền sẵn cân nặng, giống, nhóm', (await page.inputValue('#qa-weight')) === '6.5' && (await page.inputValue('#qa-breed')) === 'Giống khác / giống lai' && (await page.inputValue('#qa-group')) === 'cho-xoan');
  await axe(page, 'Đặt lịch bước 1 (thêm nhanh bé)');
  await page.fill('#qa-name', 'Lai demo');
  await page.click('#qa-save');
  await page.waitForSelector('#pet-list :text("Lai demo")');
  ghi('Đặt lịch: lưu bé và chọn ngay (có khối dịch vụ của bé)', (await page.locator('#pet-services').innerText()).includes('Lai demo'));
  const luu = sql("SELECT Breed + '|' + CAST(WeightKg AS varchar(10)) FROM Pets p JOIN AspNetUsers u ON u.Id=p.OwnerId WHERE u.Email='khachmoi@pawcare.test' AND p.Name=N'Lai demo'");
  ghi('Hồ sơ bé lưu Giống khác và cân nặng 6,5', luu.includes('6.50'), luu);
  await page.screenshot({ path: path.join(OUT, 'dat-lich-them-nhanh.png'), fullPage: true });

  // ---- Kịch bản 2: khách Bạc lấy Miu từ hồ sơ rồi Đặt lịch
  await ctx.clearCookies();
  await dangNhap(page, 'khachbac@pawcare.test');
  await page.goto(BASE + '/LoTrinh');
  await page.click('summary:has-text("Lấy từ hồ sơ bé")');
  await Promise.all([page.waitForURL(/go=1/), page.click('.lt-lay a:has-text("Miu")')]);
  const hrefMiu = await page.locator('a[href^="/Booking?"]').first().getAttribute('href');
  const miuId = sql("SELECT p.Id FROM Pets p JOIN AspNetUsers u ON u.Id=p.OwnerId WHERE u.Email='khachbac@pawcare.test' AND p.Name=N'Miu'");
  ghi('Lấy Miu: nút Đặt lịch mang đúng petId của Miu', hrefMiu.includes('petId=' + miuId), hrefMiu);
  const giaMoc = (await page.locator('.lt-ban-do-khu').first().textContent()).match(/\d{1,3}(\.\d{3})* ₫/g);
  await Promise.all([page.waitForURL(/\/Booking/), page.locator('a[href^="/Booking?"]').first().click()]);
  await page.waitForSelector('#pet-list');
  const chon = await page.locator('#pet-list').innerText();
  ghi('Đặt lịch bước 1: Miu đã chọn sẵn và dịch vụ chọn sẵn', chon.includes('Miu') && (await page.locator('#pet-services').innerText()).length > 0);
  await page.screenshot({ path: path.join(OUT, 'dat-lich-chon-san-miu.png'), fullPage: true });
  await axe(page, 'Đặt lịch bước 1 (Miu chọn sẵn)');

  // ---- Bé của người khác: bỏ qua
  const idNguoiKhac = sql("SELECT TOP 1 p.Id FROM Pets p JOIN AspNetUsers u ON u.Id=p.OwnerId WHERE u.Email='khachvang@pawcare.test'");
  await page.goto(BASE + '/Booking?petId=' + idNguoiKhac + '&serviceIds=1');
  ghi('Đặt lịch với petId của khách khác: không chọn sẵn', !(await page.locator('#pet-services').innerText()).includes('Đậu'));
  const htmlKhac = await page.content();
  ghi('Đặt lịch với petId của khách khác: không lộ tên bé', !htmlKhac.includes('Đậu') && !htmlKhac.includes('Xám'));

  // ---- Lộ trình chưa đăng nhập, nút Đặt lịch quay lại đúng chỗ sau đăng nhập
  await ctx.clearCookies();
  await page.goto(BASE + '/LoTrinh?go=1&Species=2&Breed=M%C3%A8o%20ta&WeightText=4&Coat=1');
  const hrefAnon = await page.locator('a[href^="/Booking?"]').first().getAttribute('href');
  await page.goto(BASE + hrefAnon);
  ghi('Chưa đăng nhập: chuyển về đăng nhập, giữ nguyên chuỗi truy vấn', page.url().includes('ReturnUrl') && decodeURIComponent(page.url()).includes('species=2'));
  await page.fill('input[type=email]', 'khachmoi@pawcare.test');
  await page.fill('input[type=password]', PASSWORD);
  await Promise.all([page.waitForURL(/\/Booking/), page.click('button[type=submit].btn-primary')]);
  ghi('Sau đăng nhập quay lại đúng bước Đặt lịch với dữ liệu', page.url().includes('species=2') && (await page.inputValue('#qa-weight')) === '4');


  // ---- Kịch bản 3: đặt lịch có voucher rồi hủy đơn (khách Bạc, bé Mochi)
  await ctx.clearCookies();
  await dangNhap(page, 'khachbac@pawcare.test');
  page.on('dialog', d => d.accept());
  const mochiId = sql("SELECT p.Id FROM Pets p JOIN AspNetUsers u ON u.Id=p.OwnerId WHERE u.Email='khachbac@pawcare.test' AND p.Name=N'Mochi'");
  const maVoucher = sql("SELECT TOP 1 Code FROM Vouchers WHERE OwnerUserId=(SELECT Id FROM AspNetUsers WHERE Email='khachbac@pawcare.test') AND UsedCount=0 AND Source=1");
  ghi('Voucher chưa dùng của khách Bạc có sẵn trong demo', maVoucher.length > 0);
  await page.goto(BASE + '/Booking?petId=' + mochiId + '&serviceIds=1');
  await page.click('#go-2');
  await page.waitForSelector('#slot-area button', { timeout: 20000 });
  await page.locator('#slot-area button').first().click();
  await page.click('#hold-btn');
  await page.waitForURL(/\/Booking\/Held\//, { timeout: 20000 });
  ghi('Giữ chỗ 10 phút thành công, sang trang xác nhận', true, page.url());
  const tongTruoc = await page.locator('body').innerText();
  await page.fill('#voucherCode', maVoucher);
  await page.click('.bk-voucher button[type=submit]');
  await page.waitForLoadState();
  const sau = await page.locator('body').innerText();
  ghi('Áp voucher: báo đã áp mã và có dòng giảm giá', /Đã áp mã/.test(sau));
  const donMoi = sql("SELECT TOP 1 Code + '|' + CAST(Subtotal AS varchar(20)) + '|' + CAST(Discount AS varchar(20)) + '|' + CAST(Total AS varchar(20)) FROM Orders WHERE UserId=(SELECT Id FROM AspNetUsers WHERE Email='khachbac@pawcare.test') ORDER BY Id DESC").split('|');
  ghi('Server tính giảm giá: Tổng = Tạm tính - Giảm', Number(donMoi[3]) === Number(donMoi[1]) - Number(donMoi[2]) && Number(donMoi[2]) > 0, donMoi.join(' / '));
  await page.screenshot({ path: path.join(OUT, 'dat-lich-co-voucher.png'), fullPage: true });
  await page.check('input[name=cach][value=TraTaiTiem]');
  await page.check('#dong-y');
  await page.click('#confirm-btn');
  await page.waitForLoadState();
  const tt = sql("SELECT Status FROM Orders WHERE Code=N'" + donMoi[0] + "'");
  ghi('Xác nhận trả tại tiệm: đơn Đã xác nhận (Status=2)', tt === '2', 'Status=' + tt);
  await page.goto(BASE + '/Orders/Details?code=' + donMoi[0]);
  await page.click('#mo-huy');
  await page.click('#huy-dialog button[type=submit]');
  await page.waitForLoadState();
  const tt2 = sql("SELECT Status FROM Orders WHERE Code=N'" + donMoi[0] + "'");
  ghi('Hủy đơn: trạng thái Đã hủy (Status=7)', tt2 === '7', 'Status=' + tt2);
  const luot = sql("SELECT UsedCount FROM Vouchers WHERE Code=N'" + maVoucher + "'");
  ghi('Hủy đơn trả lại lượt dùng voucher', luot === '0', 'UsedCount=' + luot);
  // ---- Nguồn tham khảo: mở từng liên kết
  await page.goto(BASE + '/LoTrinh');
  await page.click('summary:has-text("Nguồn tham khảo")');
  const links = await page.locator('.lt-nguon__ds a').evaluateAll(a => a.map(x => x.href));
  for (const u of links) {
    try { const r = await ctx.request.get(u, { timeout: 20000 }); ghi('Liên kết nguồn ' + u, r.status() === 200, 'HTTP ' + r.status()); }
    catch (e) { ghi('Liên kết nguồn ' + u, false, e.message.split('\n')[0]); }
  }
  await axe(page, 'Lộ trình (form, khối nguồn mở)');
  await page.screenshot({ path: path.join(OUT, 'lo-trinh-nguon.png'), fullPage: true });

  fs.writeFileSync(path.join(OUT, 'f4-ket-qua.json'), JSON.stringify(results, null, 1));
  await browser.close();
  console.log('TỔNG: ' + results.filter(r => r.ok).length + '/' + results.length + ' đạt');
})().catch(e => { console.error('LỖI SCRIPT', e.message); process.exit(1); });
