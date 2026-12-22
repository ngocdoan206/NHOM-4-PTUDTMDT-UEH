// Kịch bản UI: Trang chủ (dải chào, khối Thành viên), giỏ/thanh toán (khối điểm), đổi điểm, Admin Điểm thân thiết, Lộ trình 375 px.
// Chuẩn bị: database riêng + web chạy ở Development (xem f4-lo-trinh-dat-lich.js). Tài khoản demo và Admin dùng chung mật khẩu thử trong E2E_PASSWORD.
// Phần 7 (đợt hoàn thiện 22/12): ma trận Trang chủ, Thành viên, Giỏ, Thanh toán, Lộ trình, chân trang ở 320/375/768/1024/1440 px,
// bình thường và reducedMotion 'reduce': không tràn ngang, đúng một h1, không lỗi console, sao lấp lánh không đè chữ, ≤ 12 sao trong một màn hình.
// Phần 9: Trang chủ điện thoại không còn thanh dính đáy.
// Phần 8: chân trang (cùng container, bản quyền căn giữa, đủ cún + mèo, không bị nút Trợ lý che, cả has-host-ads và no-host-ads).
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

  // 7. Ma trận giao diện
  const TRANG7 = [['trang-chu', '/'], ['thanh-vien', '/ThanhVien'], ['gio-hang', '/Cart'], ['thanh-toan', '/Checkout'], ['lo-trinh', '/LoTrinh?go=1&Species=1&Breed=Poodle&WeightText=6.5']];
  const kiemTrang = () => {
    const sao = [...document.querySelectorAll('.lap-lanh .ll')];
    const ch = [];
    const giao = (a, b) => Math.min(a.right, b.right) - Math.max(a.left, b.left) > 1 && Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top) > 1;
    let dePhu = 0;
    for (const o of sao) {
      const r = o.getBoundingClientRect(); if (!r.width) continue;
      const host = o.parentElement.parentElement;
      const w = document.createTreeWalker(host, NodeFilter.SHOW_TEXT);
      for (let n; (n = w.nextNode());) {
        if (!n.nodeValue.trim() || n.parentElement.closest('.lap-lanh, script, style, [hidden]')) continue;
        const cs = getComputedStyle(n.parentElement); if (cs.visibility === 'hidden' || cs.display === 'none') continue;
        const rg = document.createRange(); rg.selectNodeContents(n);
        if ([...rg.getClientRects()].some(t => giao(t, r))) { dePhu++; ch.push(n.nodeValue.trim().slice(0, 24)); break; }
      }
    }
    return { h1: document.querySelectorAll('h1').length, tran: document.documentElement.scrollWidth - document.documentElement.clientWidth,
      soSao: sao.length, dePhu, vi: ch.join('|'), banQuyen: /© 2026 PawCare – Đồ án học phần sinh viên UEH/.test(document.body.innerText) };
  };
  const saoTrongManHinh = () => {
    let max = 0;
    for (let y = 0; y <= document.documentElement.scrollHeight; y += 300) {
      scrollTo(0, y);
      const n = [...document.querySelectorAll('.lap-lanh .ll')].filter(e => { const r = e.getBoundingClientRect(); return r.bottom > 0 && r.top < innerHeight && r.right > 0 && r.left < innerWidth; }).length;
      if (n > max) max = n;
    }
    scrollTo(0, 0); return max;
  };
  for (const giam of [false, true]) for (const w of [320, 375, 768, 1024, 1440]) {
    const c7 = await b.newContext({ viewport: { width: w, height: 800 }, reducedMotion: giam ? 'reduce' : 'no-preference' });
    const p7 = await dangNhap(c7, 'khachdemo@pawcare.vn');
    const loi7 = []; p7.on('pageerror', e => loi7.push(String(e))); p7.on('console', m => m.type() === 'error' && loi7.push(m.text()));
    for (const [ten, url] of TRANG7) {
      loi7.length = 0;
      await p7.goto(BASE + url, { waitUntil: 'load' });
      for (let y = 0; y < 9000; y += 600) { await p7.evaluate(v => scrollTo(0, v), y); await p7.waitForTimeout(giam ? 40 : 120); }
      await p7.waitForTimeout(giam ? 200 : 1600);
      const kq7 = await p7.evaluate(kiemTrang);
      const nSao = await p7.evaluate(saoTrongManHinh);
      const nhan = `${ten} ${w}px${giam ? ' giảm chuyển động' : ''}`;
      ghi(`[${nhan}] không tràn ngang, một h1, có dòng bản quyền, không lỗi console`, kq7.tran <= 0 && kq7.h1 === 1 && kq7.banQuyen && loi7.length === 0, JSON.stringify({ tran: kq7.tran, h1: kq7.h1, loi: loi7.length }));
      ghi(`[${nhan}] sao lấp lánh không đè chữ, ≤ 12 sao/màn hình`, kq7.dePhu === 0 && nSao <= 12, `đè=${kq7.dePhu} (${kq7.vi}) sao/màn hình=${nSao}`);
      if (OUT && BROWSER === 'chromium') {
        await p7.evaluate(() => scrollTo(0, 0)); await p7.waitForTimeout(300);
        await p7.screenshot({ path: `${OUT}/${ten}-${w}${giam ? '-giam-chuyen-dong' : ''}.png`, fullPage: true });
      }
    }
    await c7.close();
  }
  // Hiệu ứng chạy khi bình thường và dừng khi giảm chuyển động
  for (const giam of [false, true]) {
    const c8 = await b.newContext({ viewport: { width: 1280, height: 800 }, reducedMotion: giam ? 'reduce' : 'no-preference' });
    const p8 = await c8.newPage(); await p8.goto(BASE + '/'); await p8.waitForTimeout(1200);
    const chay = await p8.evaluate(() => document.getAnimations().filter(a => a.playState === 'running').length);
    ghi(`Trang chủ: hiệu ứng ${giam ? 'đứng yên khi giảm chuyển động' : 'đang chạy'}`, giam ? chay === 0 : chay > 0, 'số animation đang chạy=' + chay);
    await c8.close();
  }

  // 8. Chân trang: cùng chiều rộng container (1024/1440), bản quyền căn giữa, đủ cún + mèo ở 320/375/430, không bị nút Trợ lý che
  for (const w of [320, 375, 430, 1024, 1440]) {
    for (const bodyClass of ['has-host-ads', 'no-host-ads']) {
      const c9 = await b.newContext({ viewport: { width: w, height: 800 } });
      const p9 = await c9.newPage(); await p9.goto(BASE + '/Products'); await p9.waitForTimeout(500);
      await p9.evaluate(k => { document.body.classList.remove('has-host-ads', 'no-host-ads'); document.body.classList.add(k); }, bodyClass);
      await p9.evaluate(() => scrollTo(0, document.documentElement.scrollHeight)); await p9.waitForTimeout(500);
      const k9 = await p9.evaluate(() => {
        const r = s => document.querySelector(s)?.getBoundingClientRect();
        const fc = r('.site-footer .container'), mc = [...document.querySelectorAll('main .container, #main .container, .page.container')].map(e => e.getBoundingClientRect()).find(x => x.width > 0);
        const bq = r('.chan .copyright'), hinh = document.querySelector('.chan-hinh'), hr = hinh.getBoundingClientRect();
        const nut = r('.tl .tl-nut');
        const giao = (a, c) => Math.min(a.right, c.right) > Math.max(a.left, c.left) && Math.min(a.bottom, c.bottom) > Math.max(a.top, c.top);
        const rg = document.createRange(); rg.selectNodeContents(document.querySelector('.chan .copyright'));
        return {
          rongFooter: Math.round(fc.width), rongThan: mc ? Math.round(mc.width) : null,
          giuaBanQuyen: Math.abs((bq.left + bq.width / 2) - innerWidth / 2) <= 2, canGiua: getComputedStyle(document.querySelector('.chan .copyright')).textAlign === 'center',
          dayDuHinh: getComputedStyle(hinh).clipPath === 'none' && hr.width >= 112 && hr.right <= innerWidth + 0.5 && hr.left >= 0 && hinh.querySelectorAll('path').length >= 7,
          tran: document.documentElement.scrollWidth - innerWidth,
          nutChe: [...rg.getClientRects()].some(t => giao(t, nut)) || giao(hr, nut)
        };
      });
      const ten8 = `Chân trang ${w}px ${bodyClass}`;
      ghi(`[${ten8}] không tràn ngang, bản quyền căn giữa, không bị nút Trợ lý che`, k9.tran <= 0 && k9.canGiua && k9.giuaBanQuyen && !k9.nutChe, JSON.stringify(k9));
      if (w >= 1024) ghi(`[${ten8}] cùng chiều rộng container với phần thân`, k9.rongThan == null || Math.abs(k9.rongFooter - k9.rongThan) <= 2, `footer=${k9.rongFooter} thân=${k9.rongThan}`);
      else ghi(`[${ten8}] hiện đủ cún và mèo, nằm gọn trong màn hình`, k9.dayDuHinh, JSON.stringify(k9));
      if (OUT && BROWSER === 'chromium') await p9.screenshot({ path: `${OUT}/chan-trang-${w}-${bodyClass}.png` });
      await c9.close();
    }
  }

  // 9. Trang chủ trên điện thoại không còn thanh dính ở đáy; không tràn ngang; nút Trợ lý không che dòng bản quyền
  for (const w of [320, 375, 430]) {
    const c10 = await b.newContext({ viewport: { width: w, height: 800 } });
    const p10 = await c10.newPage(); await p10.goto(BASE + '/'); await p10.waitForTimeout(500);
    const dinh = [];
    for (const y of [0, 900, 2400, 99999]) {
      await p10.evaluate(v => scrollTo(0, v), y); await p10.waitForTimeout(250);
      dinh.push(...await p10.evaluate(() => [...document.querySelectorAll('body *')].filter(e => {
        if (e.closest('.tl') || e.closest('.site-header') || e.closest('header')) return false;
        const cs = getComputedStyle(e);
        if (!['fixed', 'sticky'].includes(cs.position) || cs.display === 'none' || cs.visibility === 'hidden') return false;
        const r = e.getBoundingClientRect();
        return r.height > 0 && r.bottom > innerHeight - 140 && r.top > innerHeight / 2;
      }).map(e => e.className || e.tagName)));
    }
    const k10 = await p10.evaluate(() => {
      const bq = document.querySelector('.chan .copyright').getBoundingClientRect(), n = document.querySelector('.tl .tl-nut').getBoundingClientRect();
      return { tran: document.documentElement.scrollWidth - innerWidth,
        che: Math.min(bq.right, n.right) > Math.max(bq.left, n.left) && Math.min(bq.bottom, n.bottom) > Math.max(bq.top, n.top) };
    });
    ghi(`[Trang chủ ${w}px] không có phần tử dính ở đáy, không tràn ngang, Trợ lý không che bản quyền`, dinh.length === 0 && k10.tran <= 0 && !k10.che, JSON.stringify({ dinh, ...k10 }));
    await c10.close();
  }

  await b.close();
  console.log(loi ? `\n${loi} bước LỖI` : '\nTất cả bước đạt');
  process.exit(loi ? 1 : 0);
})();
