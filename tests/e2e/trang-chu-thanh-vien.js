// Kịch bản UI: Trang chủ (dải chào, khối Thành viên), giỏ/thanh toán (khối điểm), đổi điểm, Admin Điểm thân thiết, Lộ trình 375 px.
// Chuẩn bị: database riêng + web chạy ở Development (xem f4-lo-trinh-dat-lich.js). Tài khoản demo và Admin dùng chung mật khẩu thử trong E2E_PASSWORD.
// Chạy: E2E_PASSWORD=<mật khẩu> E2E_ADMIN=<email admin> [BASE=http://localhost:5199] [BROWSER=chromium|firefox|webkit] [OUT_DIR=<thư mục ảnh>] node trang-chu-thanh-vien.js
// Mật khẩu chỉ đọc từ biến môi trường, không ghi vào file.
const pw = require('playwright');
const BASE = process.env.BASE || 'http://localhost:5199';
const PASSWORD = process.env.E2E_PASSWORD, ADMIN = process.env.E2E_ADMIN;
const BROWSER = process.env.BROWSER || 'chromium';
const OUT = process.env.OUT_DIR;
if (!PASSWORD || !ADMIN) throw new Error('Thiếu E2E_PASSWORD hoặc E2E_ADMIN');
let loi = 0;
const ghi = (ten, ok, ct) => { if (!ok) loi++; console.log((ok ? 'DAT  ' : 'LOI  ') + ten + (ct ? ' | ' + ct : '')); };

async function dangNhap(ctx, email) {
  const p = await ctx.newPage();
  await p.goto(BASE + '/Account/Login');
  await p.fill('input[type=email], input[name*=Email i]', email);
  await p.fill('input[type=password]', PASSWORD);
  await Promise.all([p.waitForLoadState('networkidle'), p.press('input[type=password]', 'Enter')]);
  return p;
}
const moi = (b, w) => b.newContext({ viewport: { width: w, height: 800 } });
const h1 = p => p.locator('h1').count();

(async () => {
  const b = await pw[BROWSER].launch();
  // 1. Khách chưa đăng nhập
  let ctx = await moi(b, 1280), p = await ctx.newPage();
  const consoleLoi = []; p.on('pageerror', e => consoleLoi.push(String(e)));
  await p.goto(BASE + '/');
  ghi('Khách: không có dải chào', await p.locator('[data-chao]').count() === 0);
  ghi('Khách: khối Thành viên chế độ khách', await p.getByText('Đăng ký thành viên').count() === 1 && await p.getByText('Hạng của bạn').count() === 0);
  ghi('Khách: đúng một h1', await h1(p) === 1);
  ghi('Khách: không lỗi JS', consoleLoi.length === 0, consoleLoi.join('|'));
  await ctx.close();

  // 2. khachdemo: dải chào, khối Thành viên đã đăng nhập
  ctx = await moi(b, 1280); p = await dangNhap(ctx, 'khachdemo@pawcare.vn');
  await p.goto(BASE + '/');
  ghi('Demo: có dải chào', await p.locator('[data-chao]:visible').count() === 1, (await p.locator('.chao__dong-chinh').textContent().catch(() => '')) || '');
  ghi('Demo: khối Thành viên đã đăng nhập', await p.getByText('Hạng của bạn').count() === 1 && await p.getByText('Xem điểm của tôi').count() === 1);

  // 3. Thêm vào giỏ: ảnh bay, số lượng đúng; giỏ và thanh toán có khối điểm
  await p.goto(BASE + '/Products?Types=SanPham');
  const truoc = Number((await p.locator('#cart-count').first().textContent()).trim() || 0);
  // Thử lần lượt vài sản phẩm: sản phẩm đã chạm giới hạn tồn kho sẽ bị từ chối (đúng thiết kế)
  await p.evaluate(() => { window.__bay = false; new MutationObserver(() => { if (document.querySelector('.pc-bay')) window.__bay = true; }).observe(document.body, { childList: true }); });
  let sau = truoc;
  for (let i = 0; i < 4 && sau === truoc; i++) {
    await p.locator('form[data-add-to-cart] button').nth(i).click();
    await p.waitForTimeout(1300);
    sau = Number((await p.locator('#cart-count').first().textContent()).trim() || 0);
  }
  ghi('Giỏ: ảnh bay xuất hiện khi thêm thành công', await p.evaluate(() => window.__bay));
  ghi('Giỏ: số lượng tăng đúng 1', sau === truoc + 1, truoc + ' → ' + sau);
  await p.goto(BASE + '/Cart');
  ghi('Giỏ: khối điểm "sau khi đơn hoàn tất"', await p.getByText('sau khi đơn hoàn tất').first().isVisible());
  ghi('Giỏ: không còn "Phí giao từ" cạnh Miễn phí (hạng Bạc/Vàng)', !(await p.content()).includes('Phí giao từ'));
  await p.goto(BASE + '/Checkout');
  ghi('Thanh toán: khối điểm', await p.getByText('sau khi đơn hoàn tất').first().isVisible());
  ghi('Thanh toán: một h1', await h1(p) === 1);

  // 4. Đổi điểm: thẻ thông báo (thành công hoặc lỗi) thay thanh chữ cũ
  await p.goto(BASE + '/ThanhVien');
  await p.evaluate(() => { const f = document.querySelector('[data-doi]'); if (f) f.submit(); });
  await p.waitForLoadState('networkidle');
  const the = await p.locator('.tv-tb').count();
  ghi('Đổi điểm: có thẻ thông báo', the === 1);
  if (await p.locator('.tv-tb--ok').count()) {
    await ctx.grantPermissions(['clipboard-read', 'clipboard-write']).catch(() => {});
    await p.click('[data-chep]');
    ghi('Đổi điểm: báo "Đã chép" qua aria-live', /Đã chép/.test(await p.locator('[data-chep-live]').textContent()));
  }
  await ctx.close();

  // 5. Admin: khách mới hiện trong danh sách không cần gõ email
  const email = 'e2e' + Date.now() + '@pawcare.test';
  ctx = await moi(b, 1280); p = await ctx.newPage();
  await p.goto(BASE + '/Identity/Account/Register');
  await p.fill('input[type=email]:visible', email);
  for (const o of await p.locator('input[type=password]:visible').all()) await o.fill(PASSWORD);
  const ten = p.locator('input[name$="FullName"]'); if (await ten.count()) await ten.fill('Khach E2E');
  const sdt = p.locator('input[type=tel]:visible'); if (await sdt.count()) await sdt.fill('0912345678');
  await p.locator('button[type=submit]:visible').filter({ hasText: 'Đăng ký' }).click();
  await p.waitForLoadState('networkidle');
  await ctx.close();
  ctx = await moi(b, 1280); p = await dangNhap(ctx, ADMIN);
  await p.goto(BASE + '/Admin/Diem?sort=moi&dir=desc');
  ghi('Admin: khách mới có trong danh sách (sắp xếp Mới tham gia, không gõ email)', (await p.content()).includes(email));
  ghi('Admin: có dải tóm tắt và chú thích cột', await p.getByText('Tổng số khách').count() === 1 && await p.getByText('đổi được ngay').count() === 1);
  await ctx.close();

  // 6. Lộ trình 375 px: không chồng chéo, không còn mũ
  ctx = await moi(b, 375); p = await dangNhap(ctx, 'khachdemo@pawcare.vn');
  await p.goto(BASE + '/LoTrinh?go=1&Species=1&Breed=Poodle&WeightText=6.5');
  await p.waitForTimeout(600);
  const kq = await p.evaluate(() => {
    const t = [...document.querySelectorAll('.lt-nut')].map(e => e.getBoundingClientRect());
    let chong = 0;
    for (let i = 0; i < t.length; i++) for (let j = i + 1; j < t.length; j++)
      if (t[i].left < t[j].right - 1 && t[j].left < t[i].right - 1 && t[i].top < t[j].bottom - 1 && t[j].top < t[i].bottom - 1) chong++;
    const mu = ['.lt-meo-khu', '.lt-be'].some(s => { const e = document.querySelector(s); return e && getComputedStyle(e, '::after').content !== 'none'; });
    return { chong, soNut: t.length, tran: document.documentElement.scrollWidth - innerWidth, mu };
  });
  ghi('Lộ trình 375: không chồng chéo, không tràn ngang', kq.chong === 0 && kq.tran <= 0, JSON.stringify(kq));
  ghi('Lộ trình: không còn mũ Noel', !kq.mu);
  await ctx.close();

  await b.close();
  console.log(loi ? `\n${loi} bước LỖI` : '\nTất cả bước đạt');
  process.exit(loi ? 1 : 0);
})();
