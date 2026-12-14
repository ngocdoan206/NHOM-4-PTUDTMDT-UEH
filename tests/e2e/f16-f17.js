// Kiểm thử F16 (Voucher) và F17 (Phí giao hàng) bằng Playwright trên web đang chạy ở http://localhost:5211.
// Chạy (Git Bash): bật web ở Development, để trống Smtp__User và Smtp__Password, ghi log ra file (dotnet run > web.log 2>&1);
// rồi cd tests/e2e && npm install --no-save playwright && WEB_LOG=<đường dẫn web.log> node f16-f17.js (mã OTP đăng ký được đọc từ log này).
// CSDL: LocalDB chính của dự án (hằng SQL_DB), chưa có dữ liệu thử cũ. Chạy xong script ghi đè ảnh và ket-qua.md trong docs/testing/.
// Trạng thái 14/12/2026: đã kiểm chứng các bước của TC05, TC08, TC09 với web hiện tại; các bước còn lại (F16-07, F16-14…) chưa chạy lại; cần CSDL chưa có dữ liệu thử ngày 09/12.
// Tài khoản Admin đọc từ biến môi trường ADMIN_EMAIL, ADMIN_PASSWORD (lấy từ user-secrets Seed:AdminEmail, Seed:AdminPassword).
// CSDL chỉ dùng sqlcmd trên LocalDB để đọc UsedCount, chuyển đơn sang Hoàn tất (bước 10) và đặt HoldExpiresAt về quá khứ (bước 13).
// Lưu ý: script giả định CSDL sạch (tài khoản test-f16-*, mã TET2027/HETHAN/MOTLUOT chưa có, PAWCARE10 chưa được các khách này dùng).

const { chromium } = require('playwright');
const { execFileSync } = require('child_process');
const fs = require('fs');
const path = require('path');

const BASE = 'http://localhost:5211';
const SQL_SERVER = '(localdb)\\mssqllocaldb';
const SQL_DB = 'aspnet-PawCare.Web-d862f842-6d25-4c9b-abe1-79c8529d2a1b';
const ROOT = path.resolve(__dirname, '..', '..');
const DIR16 = path.join(ROOT, 'docs', 'testing', 'F16');
const DIR17 = path.join(ROOT, 'docs', 'testing', 'F17');
const PASSWORD = 'Test@1234';   // Mật khẩu của tài khoản thử nghiệm tự tạo (không phải tài khoản thật)
const PRODUCT_FOOD = 8;          // Thức ăn hạt cho chó (129.000 ₫ khuyến mãi)
const PRODUCT_PATE = 10;         // Pate cho mèo (25.000 ₫)
const SERVICE_COMBO = 6;         // Combo Tắm sấy + Cắt tỉa (giá gốc 280.000 ₫, hệ số phụ thu 2)

fs.mkdirSync(DIR16, { recursive: true });
fs.mkdirSync(DIR17, { recursive: true });

const results = [];   // { feature, step, action, expected, actual, ok, image }

// ---------------------------------------------------------------- CSDL (chỉ LocalDB)

function sql(query) {
  const out = execFileSync('sqlcmd', ['-S', SQL_SERVER, '-d', SQL_DB, '-h', '-1', '-W', '-b', '-Q', 'SET NOCOUNT ON; ' + query],
    { encoding: 'utf8' });
  return out.trim();
}
const usedCount = code => Number(sql(`SELECT UsedCount FROM Vouchers WHERE Code = '${code}'`));

// ---------------------------------------------------------------- tiện ích

const money = n => n.toLocaleString('vi-VN') + ' ₫';

// Bấm nút gửi form và chờ trang mới tải xong
async function clickNav(page, selector) {
  await Promise.all([page.waitForNavigation({ waitUntil: 'load', timeout: 30000 }), page.click(selector)]);
}
const sleep = ms => new Promise(r => setTimeout(r, ms));

function shotPath(file) {
  return path.join(file.startsWith('F17') ? DIR17 : DIR16, file);
}
function failName(file) {
  return file.replace(/-(dat|loi)\.png$/, '') + '-loi-thuc-te.png';
}

// Chèn một dải ghi chú vào trang trước khi chụp (dùng cho số liệu đọc từ CSDL, không có trên giao diện)
async function note(page, text) {
  await page.evaluate(t => {
    const d = document.createElement('div');
    d.textContent = t;
    d.style.cssText = 'position:relative;z-index:9999;background:#fff3cd;color:#664d03;border:2px solid #ffc107;padding:10px 14px;font:14px/1.4 monospace;white-space:pre-wrap';
    document.body.prepend(d);
  }, '[Minh chứng do script kiểm thử chèn vào – đọc từ CSDL bằng sqlcmd]\n' + text);
}

// Chạy một bước: fn trả về { ok, actual }; lỗi hoặc không đạt thì chụp ảnh hậu tố -loi-thuc-te.png
async function step(feature, no, action, expected, file, page, fn) {
  let ok = false, actual = '';
  try {
    const r = await fn();
    ok = r.ok; actual = r.actual;
  } catch (e) {
    ok = false; actual = 'Lỗi khi chạy: ' + e.message.split('\n')[0];
  }
  const image = ok ? file : failName(file);
  try { await page.screenshot({ path: shotPath(image), fullPage: true }); } catch (e) { actual += ' (không chụp được ảnh: ' + e.message.split('\n')[0] + ')'; }
  results.push({ feature, step: no, action, expected, actual, ok, image });
  console.log(`${ok ? 'ĐẠT     ' : 'KHÔNG ĐẠT'} ${feature}-${no} ${actual}`);
  return ok;
}

// ---------------------------------------------------------------- thao tác trên web

async function newCustomer(browser, key, name, phone) {
  const ctx = await browser.newContext({ viewport: { width: 1366, height: 768 }, locale: 'vi-VN' });
  const page = await ctx.newPage();
  const email = `test-f16-${key}@pawcare.test`;
  await page.goto(BASE + '/Identity/Account/Register');
  await page.fill('#Input_FullName', name);
  await page.fill('#Input_Email', email);
  await page.fill('#Input_PhoneNumber', phone);
  await page.fill('#Input_Password', PASSWORD);
  await page.fill('#Input_ConfirmPassword', PASSWORD);
  await clickNav(page, '#registerSubmit');
  if (page.url().includes('/Register')) {
    // Đã có tài khoản (chạy lại) thì đăng nhập
    await login(page, email, PASSWORD);
  } else if (page.url().includes('XacThucEmail')) {
    await enterOtp(page);
  }
  return { ctx, page, email };
}

async function enterOtp(page) {
  await sleep(1500);   // chờ web ghi mã ra log
  const buf = fs.readFileSync(process.env.WEB_LOG);
  const log = buf.toString(buf[0] === 0xff && buf[1] === 0xfe ? 'utf16le' : 'utf8');   // PowerShell ghi log dạng UTF-16
  const found = [...log.matchAll(/chỉ dùng để test\): (\d{6})/g)].pop();
  if (!found) throw new Error('Không thấy mã OTP trong ' + process.env.WEB_LOG);
  await page.locator('input[inputmode=numeric]').first().fill(found[1]);
  await sleep(1000);
  if (page.url().includes('XacThucEmail')) await clickNav(page, 'main form button[type=submit] >> nth=0');
}

async function login(page, email, password) {
  await page.goto(BASE + '/Account/Login');
  await page.fill('#Email', email);
  await page.fill('#Password', password);
  await clickNav(page, 'form button[type=submit]:has-text("Đăng nhập")');
}

async function addToCart(page, productId, qty) {
  await page.goto(`${BASE}/Products/Details/${productId}`);
  await page.fill('#quantity', String(qty));
  await clickNav(page, 'form.add-to-cart-form button[type=submit]');
}

async function openCheckout(page) {
  await page.goto(BASE + '/Checkout');
  await page.waitForSelector('#zone');
}

async function chooseZone(page, zoneId) {
  await Promise.all([
    page.waitForResponse(r => r.url().includes('/Checkout/Fee')),
    page.selectOption('#zone', String(zoneId))
  ]);
  await sleep(200);
}

async function applyVoucher(page, code) {
  await page.fill('#voucher', code);
  await Promise.all([
    page.waitForResponse(r => r.url().includes('/Checkout/Fee')),
    page.click('#apply-voucher')
  ]);
  await sleep(200);
  return {
    msg: (await page.textContent('#voucher-msg')).trim(),
    discount: (await page.textContent('#discount')).trim(),
    fee: (await page.textContent('#fee')).trim(),
    total: (await page.textContent('#total')).trim()
  };
}

async function placeOrder(page, method) {
  await page.fill('#Form_ShippingAddress', '12 Nguyễn Huệ, Quận 1');
  await page.check(`input[name="Form.PaymentMethod"][value="${method === 'VNPay' ? 'VNPay' : 'COD'}"]`);
  await clickNav(page, 'form button[type=submit]:has-text("Đặt hàng")');
}

// Giữ chỗ lịch hẹn (luồng Bước 2): bé Mochi (Mèo, 5 kg, lông dài) chọn từ hồ sơ – chưa có thì thêm bằng ô "Thêm nhanh bé" –,
// dịch vụ Combo, cách xếp Nối tiếp, groomer Bất kỳ, ngày mai, giờ trống đầu tiên. Giá do máy chủ tính nên các số kỳ vọng không đổi.
async function holdBooking(page) {
  await page.goto(`${BASE}/Booking`);
  const mochi = page.locator('#pet-list .bk-pet', { hasText: 'Mochi' });
  if (await mochi.count() === 0) {
    await page.click('#qa-open');
    await page.fill('#qa-name', 'Mochi');
    await page.check('input[name=qa-species][value="2"]');
    await page.fill('#qa-weight', '5');
    await page.check('input[name=qa-coat][value="2"]');
    await page.click('#qa-save');                       // Bé vừa thêm được chọn ngay
    await page.waitForSelector('#pet-services .bk-petcard');
  } else {
    await mochi.first().locator('input').check();
  }
  const petId = await page.$eval('#pet-services input[data-pet]', e => e.dataset.pet);
  await Promise.all([
    page.waitForResponse(r => r.url().includes('/Booking/Gia')),
    page.check(`#pet-services input[data-pet="${petId}"][value="${SERVICE_COMBO}"]`)
  ]);
  await page.click('#go-2');
  const d = new Date(Date.now() + 24 * 3600 * 1000);
  const day = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
  await page.waitForSelector(`#day-list [data-date="${day}"]`);
  await Promise.all([
    page.waitForResponse(r => r.url().includes('/Booking/Slots')),
    page.click(`#day-list [data-date="${day}"]`)
  ]);
  await page.waitForSelector('#slot-area .bk-slot');
  await page.click('#slot-area .bk-slot >> nth=0');
  await Promise.all([page.waitForURL(/\/Booking\/Held\//), page.click('#hold-btn')]);
  return Number(page.url().split('/').pop());
}

async function applyOnHeld(page, code) {
  await page.fill('#voucherCode', code);
  await clickNav(page, 'form[action*="ApDungMa"] button[type=submit]');
}

async function adminCreateVoucher(page, f) {
  await page.goto(BASE + '/Admin/Vouchers');
  await page.fill('#Form_Code', f.code);
  await page.selectOption('#Form_DiscountType', f.type);
  await page.fill('#Form_Value', String(f.value));
  await page.fill('#Form_MaxDiscount', f.max != null ? String(f.max) : '');
  await page.fill('#Form_MinOrder', String(f.min));
  await page.fill('#Form_UsageLimit', f.limit != null ? String(f.limit) : '');
  await page.fill('#Form_PerUserLimit', '1');
  await page.fill('#Form_StartDate', f.start);
  await page.fill('#Form_EndDate', f.end);
  await clickNav(page, 'form button[type=submit]:has-text("Tạo mã")');
  const ok = await page.$('.adm-alert-ok[role=status]');
  const err = await page.$('.adm-alert-bad');
  return {
    success: ok ? (await ok.textContent()).trim() : '',
    error: err ? (await err.textContent()).trim() : ''
  };
}

const ymd = d => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
const dayOffset = n => ymd(new Date(Date.now() + n * 24 * 3600 * 1000));

// ---------------------------------------------------------------- kịch bản

(async () => {
  if (!process.env.ADMIN_EMAIL || !process.env.ADMIN_PASSWORD) {
    console.error('Thiếu biến môi trường ADMIN_EMAIL / ADMIN_PASSWORD.');
    process.exit(1);
  }
  if (!process.env.WEB_LOG || !fs.existsSync(process.env.WEB_LOG)) {
    console.error('Thiếu biến môi trường WEB_LOG (đường dẫn file log của web, để đọc mã OTP).');
    process.exit(1);
  }
  const browser = await chromium.launch();

  // Chạy lại riêng bước F16-14, giữ nguyên kết quả các bước khác của lần chạy trước
  if (process.argv.includes('--only=F16-14')) {
    results.push(...loadPrevious().filter(r => !(r.feature === 'F16' && r.step === '14')));
    const C = await newCustomer(browser, 'c', 'Khách Thử C', '0901000003');
    await step14(C.page, true);
    const r14 = results.pop();
    results.splice(results.findIndex(r => r.feature === 'F16' && r.step === '13') + 1, 0, r14);
    r14.actual = 'Chạy lại riêng bước này (lần chạy đầu script chưa đọc được số tiền vì trang đầu của VNPay sandbox không hiện số tiền): ' + r14.actual;
    if (r14.ok) fs.rmSync(shotPath(failName('F16-14-vnpay-dung-so-tien-dat.png')), { force: true });
    await finish(browser);
    return;
  }

  const A = await newCustomer(browser, 'a', 'Khách Thử A', '0901000001');
  const B = await newCustomer(browser, 'b', 'Khách Thử B', '0901000002');
  const C = await newCustomer(browser, 'c', 'Khách Thử C', '0901000003');
  const D = await newCustomer(browser, 'd', 'Khách Thử D', '0901000004');
  const adminCtx = await browser.newContext({ viewport: { width: 1366, height: 768 }, locale: 'vi-VN' });
  const admin = await adminCtx.newPage();
  await login(admin, process.env.ADMIN_EMAIL, process.env.ADMIN_PASSWORD);

  const pawStart = usedCount('PAWCARE10');
  let orderA = null;

  // ----- F17-01, F17-02 và F16-01: khách A, Thức ăn hạt × 3
  await addToCart(A.page, PRODUCT_FOOD, 3);
  await openCheckout(A.page);
  await chooseZone(A.page, 1);
  await step('F17', '01', 'Khách A ở trang Đặt hàng chọn khu vực Nội thành',
    'Phí giao 20.000 ₫, tổng 407.000 ₫ (387.000 + 20.000)', 'F17-01-noi-thanh-20000-dat.png', A.page, async () => {
      const fee = (await A.page.textContent('#fee')).trim();
      const total = (await A.page.textContent('#total')).trim();
      return { ok: fee === money(20000) && total === money(407000), actual: `Phí giao ${fee}, tổng ${total}` };
    });

  await chooseZone(A.page, 2);
  await step('F17', '02', 'Khách A đổi sang khu vực Ngoại thành',
    'Phí giao 35.000 ₫, tổng 422.000 ₫ (387.000 + 35.000)', 'F17-02-ngoai-thanh-35000-dat.png', A.page, async () => {
      const fee = (await A.page.textContent('#fee')).trim();
      const total = (await A.page.textContent('#total')).trim();
      return { ok: fee === money(35000) && total === money(422000), actual: `Phí giao ${fee}, tổng ${total}` };
    });

  await step('F16', '01', 'Khách A, giỏ "Thức ăn hạt cho chó" × 3, áp PAWCARE10, khu vực Ngoại thành',
    'Giảm 38.700 ₫, tổng 383.300 ₫', 'F16-01-ap-ma-dat-hang-dat.png', A.page, async () => {
      const r = await applyVoucher(A.page, 'PAWCARE10');
      return {
        ok: r.discount.includes(money(38700)) && r.total === money(383300) && r.fee === money(35000),
        actual: `"${r.msg}"; giảm ${r.discount}, phí giao ${r.fee}, tổng ${r.total}`
      };
    });

  // ----- F16-02: đặt COD
  await step('F16', '02', 'Khách A đặt hàng COD với PAWCARE10',
    'Đặt thành công; đơn lưu giảm 38.700 ₫, tổng 383.300 ₫; UsedCount PAWCARE10 tăng 1', 'F16-02-dat-cod-tang-luot-dat.png', A.page, async () => {
      await placeOrder(A.page, 'COD');
      const url = A.page.url();
      const m = url.match(/code=([A-Z0-9]+)/i) || url.match(/\/Orders\/Details\/([A-Z0-9]+)/i);
      orderA = m ? m[1] : null;
      const after = usedCount('PAWCARE10');
      const row = orderA ? sql(`SELECT CONCAT(Discount,'|',Total,'|',Status,'|',DeliveryStatus) FROM Orders WHERE Code='${orderA}'`) : '';
      const [disc, total] = row.split('|');
      await note(A.page, `Đơn ${orderA}: Discount=${disc}, Total=${total}\nPAWCARE10 UsedCount: trước ${pawStart} → sau ${after}`);
      return {
        ok: !!orderA && after === pawStart + 1 && Number(disc) === 38700 && Number(total) === 383300,
        actual: `Đơn ${orderA}, Discount ${disc}, Total ${total}; UsedCount ${pawStart} → ${after}`
      };
    });

  // ----- F17-04: chi tiết đơn COD
  await step('F17', '04', 'Khách A mở chi tiết đơn COD vừa đặt',
    'Trạng thái giao "Chờ lấy hàng", phí giao 35.000 ₫', 'F17-04-cod-cho-lay-hang-dat.png', A.page, async () => {
      await A.page.goto(`${BASE}/Orders/Details?code=${orderA}`);
      const text = await A.page.textContent('body');
      return {
        ok: text.includes('Chờ lấy hàng') && text.includes('Phí giao hàng: ' + money(35000)),
        actual: (text.includes('Chờ lấy hàng') ? 'Có "Chờ lấy hàng"' : 'Không thấy "Chờ lấy hàng"') + (text.includes('Phí giao hàng: ' + money(35000)) ? ', phí giao 35.000 ₫' : ', phí giao sai')
      };
    });

  // ----- F16-03, F16-04: khách A đơn mới
  await addToCart(A.page, PRODUCT_FOOD, 3);
  await openCheckout(A.page);
  await chooseZone(A.page, 2);
  await step('F16', '03', 'Khách A tạo đơn mới, áp lại PAWCARE10',
    'Báo hết lượt của khách, giảm 0 ₫', 'F16-03-khach-het-luot-loi.png', A.page, async () => {
      const r = await applyVoucher(A.page, 'PAWCARE10');
      return { ok: r.msg.includes('hết lượt của mã') && r.discount === money(0), actual: `"${r.msg}"; giảm ${r.discount}` };
    });
  await step('F16', '04', 'Khách A áp mã ABC123',
    'Báo mã không tồn tại', 'F16-04-ma-khong-ton-tai-loi.png', A.page, async () => {
      const r = await applyVoucher(A.page, 'ABC123');
      return { ok: r.msg.includes('không tồn tại') && r.discount === money(0), actual: `"${r.msg}"; giảm ${r.discount}` };
    });

  // ----- F16-05: khách B giỏ dưới 200.000 ₫
  await addToCart(B.page, PRODUCT_PATE, 1);
  await openCheckout(B.page);
  await chooseZone(B.page, 1);
  await step('F16', '05', 'Khách B, giỏ "Pate cho mèo" × 1 (25.000 ₫), áp PAWCARE10',
    'Báo chưa đạt giá trị tối thiểu 200.000 ₫', 'F16-05-chua-du-toi-thieu-loi.png', B.page, async () => {
      const r = await applyVoucher(B.page, 'PAWCARE10');
      return { ok: r.msg.includes('chưa đạt giá trị tối thiểu') && r.msg.includes('200.000') && r.discount === money(0), actual: `"${r.msg}"; giảm ${r.discount}` };
    });

  // ----- F16-06: Admin tạo mã trùng sau chuẩn hóa
  await step('F16', '06', 'Admin tạo mã " tet2027 " rồi tạo lại "TET2027"',
    'Lần 1 tạo được TET2027 (viết hoa); lần 2 báo mã đã tồn tại', 'F16-06-admin-tao-ma-trung-loi.png', admin, async () => {
      const base = { type: 'PhanTram', value: 10, max: 30000, min: 0, limit: 50, start: dayOffset(0), end: dayOffset(30) };
      const r1 = await adminCreateVoucher(admin, { ...base, code: ' tet2027 ' });
      const r2 = await adminCreateVoucher(admin, { ...base, code: 'TET2027' });
      const n = Number(sql(`SELECT COUNT(*) FROM Vouchers WHERE Code = 'TET2027'`));
      return {
        ok: r1.success.includes('TET2027') && r2.error.includes('đã tồn tại') && n === 1,
        actual: `Lần 1: "${r1.success || r1.error}"; lần 2: "${r2.error || r2.success}"; số dòng TET2027 trong CSDL: ${n}`
      };
    });

  // ----- F16-07: tắt mã
  await step('F16', '07', 'Admin tắt TET2027; khách B áp TET2027',
    'Báo mã đã bị tắt', 'F16-07-ma-da-tat-loi.png', B.page, async () => {
      await admin.goto(BASE + '/Admin/Vouchers');
      await clickNav(admin, 'tr:has(td strong:text-is("TET2027")) button:has-text("Tắt")');
      const r = await applyVoucher(B.page, 'TET2027');
      return { ok: r.msg.includes('đã bị tắt'), actual: `"${r.msg}"; giảm ${r.discount}` };
    });

  // ----- F16-08: mã hết hạn
  await step('F16', '08', 'Admin tạo HETHAN có ngày kết thúc hôm qua; khách B áp HETHAN',
    'Báo mã đã hết hạn', 'F16-08-ma-het-han-loi.png', B.page, async () => {
      const c = await adminCreateVoucher(admin, { code: 'HETHAN', type: 'SoTien', value: 10000, max: null, min: 0, limit: 10, start: dayOffset(-3), end: dayOffset(-1) });
      const r = await applyVoucher(B.page, 'HETHAN');
      return { ok: c.success.includes('HETHAN') && r.msg.includes('hết hạn'), actual: `Admin: "${c.success || c.error}"; khách: "${r.msg}"` };
    });

  // ----- F16-09: hết tổng lượt
  await addToCart(C.page, PRODUCT_FOOD, 2);
  await step('F16', '09', 'Admin tạo MOTLUOT (tổng 1 lượt); khách B đặt COD với MOTLUOT; khách C áp MOTLUOT',
    'Khách B đặt thành công; khách C bị báo mã đã hết lượt dùng', 'F16-09-het-tong-luot-loi.png', C.page, async () => {
      const c = await adminCreateVoucher(admin, { code: 'MOTLUOT', type: 'SoTien', value: 10000, max: null, min: 0, limit: 1, start: dayOffset(0), end: dayOffset(30) });
      const rb = await applyVoucher(B.page, 'MOTLUOT');
      await placeOrder(B.page, 'COD');
      const bOk = /Orders\/Details/.test(B.page.url());
      const used = usedCount('MOTLUOT');
      await openCheckout(C.page);
      await chooseZone(C.page, 1);
      const r = await applyVoucher(C.page, 'MOTLUOT');
      return {
        ok: c.success.includes('MOTLUOT') && bOk && used === 1 && r.msg.includes('hết lượt dùng') && r.discount === money(0),
        actual: `Admin: "${c.success || c.error}"; B áp: "${rb.msg}", đặt ${bOk ? 'thành công' : 'thất bại'}; UsedCount MOTLUOT ${used}; C: "${r.msg}"`
      };
    });

  // ----- F16-10: không phải khách mới
  await step('F16', '10', 'Chuyển đơn COD của khách A sang Hoàn tất (Status = 6); khách A áp KHACHMOI',
    'Báo mã chỉ dành cho khách mới', 'F16-10-khong-phai-khach-moi-loi.png', A.page, async () => {
      sql(`UPDATE Orders SET Status = 6 WHERE Code = '${orderA}'`);
      await openCheckout(A.page);
      await chooseZone(A.page, 2);
      const r = await applyVoucher(A.page, 'KHACHMOI');
      return { ok: r.msg.includes('khách mới') && r.discount === money(0), actual: `"${r.msg}"; giảm ${r.discount}` };
    });

  // ----- F16-11, F17-03: khách D đặt lịch, áp mã ở trang giữ chỗ
  let holdId = null;
  const pawBeforeD = usedCount('PAWCARE10');
  // Giá giữ chỗ theo phụ thu (b1): mèo 5 kg lông dài, Combo hệ số 2 = 280.000 + 140.000×2 + 50.000 (mèo, không nhân hệ số) = 610.000 ₫.
  // PAWCARE10 giảm 10% = 61.000 ₫ nhưng tối đa 50.000 ₫ -> Tổng 560.000 ₫.
  await step('F16', '11', 'Khách D đặt lịch "Combo Tắm sấy + Cắt tỉa" cho mèo 5 kg lông dài (610.000 ₫), trang giữ chỗ áp PAWCARE10',
    'Tạm tính 610.000 ₫, Giảm giá −50.000 ₫ (mã PAWCARE10, chạm mức tối đa), Phí giao 0 ₫, Tổng 560.000 ₫', 'F16-11-ap-ma-dat-lich-dat.png', D.page, async () => {
      holdId = await holdBooking(D.page);
      await applyOnHeld(D.page, 'PAWCARE10');
      const t = await D.page.textContent('.summary');
      const okText = t.includes(money(610000)) && t.includes('−' + money(50000)) && t.includes('PAWCARE10')
        && t.includes('0 ₫ (dịch vụ tại tiệm)') && t.includes(money(560000));
      const after = usedCount('PAWCARE10');
      return { ok: okText && after === pawBeforeD + 1, actual: `Đơn #${holdId}: ${t.replace(/\s+/g, ' ').trim()}; UsedCount ${pawBeforeD} → ${after}` };
    });
  await step('F17', '03', 'Trang giữ chỗ lịch hẹn của khách D',
    'Phí giao hàng 0 ₫ (dịch vụ tại tiệm)', 'F17-03-lich-hen-phi-giao-0-dat.png', D.page, async () => {
      const t = await D.page.textContent('.summary');
      return { ok: /Phí giao hàng\s*0 ₫ \(dịch vụ tại tiệm\)/.test(t), actual: t.includes('0 ₫ (dịch vụ tại tiệm)') ? 'Hiện "Phí giao hàng 0 ₫ (dịch vụ tại tiệm)"' : 'Không thấy dòng phí giao 0 ₫' };
    });

  // ----- F16-12: bỏ giữ chỗ trả lượt
  await step('F16', '12', 'Khách D bấm "Bỏ giữ chỗ"',
    'Đơn chuyển Đã hủy; UsedCount PAWCARE10 giảm lại 1', 'F16-12-bo-giu-cho-tra-luot-dat.png', D.page, async () => {
      const before = usedCount('PAWCARE10');
      await clickNav(D.page, 'form[action*="CancelHold"] button[type=submit]');
      const after = usedCount('PAWCARE10');
      const status = sql(`SELECT Status FROM Orders WHERE Id = ${holdId}`);
      await D.page.goto(`${BASE}/Booking/Held/${holdId}`);
      await note(D.page, `Đơn #${holdId}: Status=${status} (7 = Đã hủy)\nPAWCARE10 UsedCount: trước ${before} → sau ${after}`);
      return { ok: after === before - 1 && status === '7', actual: `Status ${status}; UsedCount ${before} → ${after}` };
    });

  // ----- F16-13: hết hạn giữ chỗ trả lượt
  await step('F16', '13', 'Khách D giữ chỗ lại, áp PAWCARE10, đặt HoldExpiresAt về quá khứ, chờ tác vụ dọn giữ chỗ (1 phút/lần)',
    'Đơn tự chuyển Đã hủy; UsedCount PAWCARE10 giảm lại 1', 'F16-13-het-han-tra-luot-dat.png', D.page, async () => {
      const id = await holdBooking(D.page);
      await applyOnHeld(D.page, 'PAWCARE10');
      const applied = usedCount('PAWCARE10');
      const voucherOnOrder = sql(`SELECT ISNULL(CAST(VoucherId AS varchar(10)),'NULL') FROM Orders WHERE Id = ${id}`);
      sql(`UPDATE Orders SET HoldExpiresAt = DATEADD(MINUTE, -20, HoldExpiresAt) WHERE Id = ${id}`);
      let after = applied, status = '1';
      for (let i = 0; i < 30; i++) {             // tối đa 150 giây
        await sleep(5000);
        status = sql(`SELECT Status FROM Orders WHERE Id = ${id}`);
        if (status === '7') { after = usedCount('PAWCARE10'); break; }
      }
      await D.page.goto(`${BASE}/Booking/Held/${id}`);
      await note(D.page, `Đơn #${id}: VoucherId=${voucherOnOrder}, Status=${status} (7 = Đã hủy)\nPAWCARE10 UsedCount: sau khi áp ${applied} → sau khi hết hạn ${after}`);
      return { ok: voucherOnOrder !== 'NULL' && status === '7' && after === applied - 1, actual: `Đơn #${id}: Status ${status}; UsedCount ${applied} → ${after}` };
    });

  await step14(C.page, false);
  await finish(browser);
})().catch(e => {
  console.error(e);
  writeReport();
  process.exit(1);
});

// ----- F16-14: VNPay đúng số tiền.
// Trang đầu của VNPay sandbox chỉ cho chọn phương thức, chưa hiện số tiền: script ghi lại vnp_Amount trong yêu cầu
// gửi sang VNPay, rồi bấm "Thẻ nội địa và tài khoản ngân hàng" để VNPay hiện thông tin đơn (không nhập thẻ).
// reuse = true: dùng lại đơn VNPay đang "Chờ thanh toán" của khách (chạy lại riêng bước này bằng --only=F16-14).
async function step14(page, reuse) {
  await step('F16', '14', 'Khách C (Thức ăn hạt × 2 = 258.000 ₫), Nội thành, áp PAWCARE10, đặt VNPay, bấm "Thanh toán VNPay", chọn "Thẻ nội địa" (không nhập thẻ)',
    'Tổng 252.200 ₫ (258.000 − 25.800 + 20.000); yêu cầu gửi VNPay có vnp_Amount = 25220000; trang VNPay sandbox hiện 252.200 VND', 'F16-14-vnpay-dung-so-tien-dat.png', page, async () => {
      let checkoutInfo = '';
      let totalOk = false;
      const pending = reuse ? await pendingOrderLink(page) : null;
      if (pending) {
        await page.goto(BASE + pending);
        const t = await page.textContent('body');
        totalOk = t.includes('Tổng cộng: ' + money(252200)) && t.includes('Giảm giá: ' + money(25800));
        checkoutInfo = `Dùng lại đơn đang chờ thanh toán ${pending.split('code=')[1]}: ${totalOk ? 'giảm 25.800 ₫, tổng 252.200 ₫' : 'số tiền trên đơn không khớp'}`;
      } else {
        await openCheckout(page);
        await chooseZone(page, 1);
        const r = await applyVoucher(page, 'PAWCARE10');
        await placeOrder(page, 'VNPay');
        totalOk = r.total === money(252200);
        checkoutInfo = `Trang Đặt hàng: giảm ${r.discount}, tổng ${r.total}; đơn ${page.url().split('code=')[1] || page.url()}`;
      }

      let amountParam = null;
      const onRequest = req => {
        const u = req.url();
        if (/vnpay/i.test(u) && u.includes('vnp_Amount=')) amountParam = new URL(u).searchParams.get('vnp_Amount');
      };
      page.on('request', onRequest);
      await Promise.all([
        page.waitForURL(/vnpay/i, { timeout: 30000 }),
        page.click('a:has-text("Thanh toán VNPay")')
      ]);
      await page.waitForLoadState('networkidle', { timeout: 30000 }).catch(() => {});
      page.off('request', onRequest);

      await page.click('text=Thẻ nội địa và tài khoản ngân hàng', { timeout: 15000 }).catch(() => {});
      // Số tiền chỉ hiện ở trang nhập thẻ của ngân hàng: chọn ngân hàng thử nghiệm NCB rồi dừng, không nhập thẻ
      await sleep(1000);
      const ncb = await page.$('img[src*="ncb" i], img[alt*="NCB" i], [id*="NCB" i], [data-bank*="NCB" i]');
      if (ncb) {
        await Promise.all([page.waitForLoadState('load').catch(() => {}), ncb.click()]);
        await page.waitForLoadState('networkidle', { timeout: 30000 }).catch(() => {});
      }
      let shown = false;
      for (let i = 0; i < 20 && !shown; i++) {
        await sleep(500);
        shown = /252[.,]200/.test((await page.textContent('body')) || '');
      }
      await page.waitForLoadState('networkidle', { timeout: 15000 }).catch(() => {});
      return {
        ok: totalOk && amountParam === '25220000' && shown,
        actual: `${checkoutInfo}; vnp_Amount=${amountParam ?? '(không bắt được)'}; trang VNPay ${shown ? 'hiện 252.200 VND' : 'không thấy 252.200'}`
      };
    });
}

// Đường dẫn chi tiết đơn VNPay đang "Chờ thanh toán" mới nhất của khách (đọc trên trang Đơn của tôi)
async function pendingOrderLink(page) {
  await page.goto(BASE + '/Orders');
  const link = await page.$('tr:has-text("Chờ thanh toán") a[href*="Details"]');
  return link ? await link.getAttribute('href') : null;
}

const RESULT_JSON = path.join(__dirname, 'f16-f17-result.json');

// Kết quả lần chạy trước: đọc từ JSON, chưa có thì đọc lại bảng trong ket-qua.md
function loadPrevious() {
  if (fs.existsSync(RESULT_JSON)) return JSON.parse(fs.readFileSync(RESULT_JSON, 'utf8'));
  const md = fs.readFileSync(path.join(DIR16, 'ket-qua.md'), 'utf8');
  const unesc = s => s.trim().replace(/\\\|/g, '|');
  return md.split('\n').filter(l => /^\| F1[67]-\d+ \|/.test(l)).map(l => {
    const c = l.split(/(?<!\\)\|/).slice(1, -1);
    const [feature, no] = c[0].trim().split('-');
    const res = unesc(c[3]);
    const ok = res.startsWith('**Đạt**');
    return {
      feature, step: no, action: unesc(c[1]), expected: unesc(c[2]), ok,
      actual: res.replace(/^\*\*(Đạt|Không đạt)\*\*: /, ''),
      image: c[4].match(/\[([^\]]+)\]/)[1]
    };
  });
}

async function finish(browser) {
  await browser.close();
  fs.writeFileSync(RESULT_JSON, JSON.stringify(results, null, 2), 'utf8');
  writeReport();
  const passed = results.filter(r => r.ok).length;
  console.log(`\nTổng: ${passed}/${results.length} bước đạt.`);
}

function writeReport() {
  const esc = s => String(s).replace(/\|/g, '\\|').replace(/\n/g, ' ');
  const table = feature => [
    '| Bước | Thao tác | Kết quả mong đợi | Kết quả | Ảnh |',
    '|---|---|---|---|---|',
    ...results.filter(r => r.feature === feature).map(r =>
      `| ${feature}-${r.step} | ${esc(r.action)} | ${esc(r.expected)} | ${r.ok ? '**Đạt**' : '**Không đạt**'}: ${esc(r.actual)} | [${r.image}](${feature === 'F16' ? '' : '../F17/'}${r.image}) |`)
  ].join('\n');
  const passed = results.filter(r => r.ok).length;
  const md = `# Kết quả kiểm thử F16 Voucher và F17 Phí giao hàng

- Ngày chạy: ${new Date().toLocaleString('vi-VN', { timeZone: 'Asia/Ho_Chi_Minh' })}
- Môi trường: ${BASE} (LocalDB), Playwright Chromium, viewport 1366×768, ảnh fullPage
- Script: \`tests/e2e/f16-f17.js\`
- Tài khoản: khách A–D tự đăng ký (test-f16-a…d@pawcare.test); Admin đọc từ user-secrets qua biến môi trường
- CSDL: chỉ dùng sqlcmd trên LocalDB để đọc UsedCount, chuyển đơn sang Hoàn tất (bước 10), đặt HoldExpiresAt về quá khứ (bước 13)
- Ảnh có dải nền vàng: số liệu đọc từ CSDL do script chèn vào trang trước khi chụp (không phải giao diện thật)
- Tổng: **${passed}/${results.length} bước đạt**

## F16 Voucher

${table('F16')}

## F17 Phí giao hàng

${table('F17')}
`;
  fs.writeFileSync(path.join(DIR16, 'ket-qua.md'), md, 'utf8');
}
