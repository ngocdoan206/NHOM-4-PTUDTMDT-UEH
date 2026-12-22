// Kiểm tra tương phản WCAG (chữ thường ≥ 4,5:1; chữ lớn, biểu tượng, viền điều khiển ≥ 3:1) bằng computed style.
// Với nền gradient (thẻ hạng, khối số liệu) lấy mọi điểm dừng màu và tính cặp XẤU NHẤT (điểm sáng nhất / tối nhất).
// Chuẩn bị: web chạy (Development) với CSDL riêng có tài khoản khách demo. Mật khẩu chỉ đọc từ biến môi trường.
// Chạy: E2E_PASSWORD=<mật khẩu> [E2E_DEMO=khachdemo@pawcare.vn] [BASE=http://localhost:5199] [OUT_FILE=<đường dẫn .md>] node tuong-phan.js
const pw = require('playwright');
const fs = require('fs');
const BASE = process.env.BASE || 'http://localhost:5199';
const PASSWORD = process.env.E2E_PASSWORD, DEMO = process.env.E2E_DEMO || 'khachdemo@pawcare.vn';
if (!PASSWORD) throw new Error('Thiếu E2E_PASSWORD');

// [trang, mô tả, selector, ghi chú: 'icon' = ngưỡng 3:1 theo border/màu đối tượng]
const CAC_CAP = [
  ['Trang chủ', 'Tiêu đề hero', '.hero-title'],
  ['Trang chủ', 'Mô tả hero', '.hero-text'],
  ['Trang chủ', 'Nút Đặt lịch ngay', '.hero-actions .btn-cta'],
  ['Trang chủ', 'Tiêu đề khối số liệu', '.so-lieu-khoi__tieu-de'],
  ['Trang chủ', 'Số lớn (số liệu)', '.so-lieu__so'],
  ['Trang chủ', 'Tên số liệu', '.so-lieu__nhan'],
  ['Trang chủ', 'Mô tả số liệu', '.so-lieu__phu'],
  ['Trang chủ', 'Tiêu đề Cam kết', '.cam-ket__tieu-de'],
  ['Trang chủ', 'Số lớn gradient (Cam kết)', '.cam-ket__the strong'],
  ['Trang chủ', 'Mô tả thẻ Cam kết', '.cam-ket__the span'],
  ['Trang chủ', 'Thẻ Thành viên: tên hạng', '.the-hang--thanhvien h3'],
  ['Trang chủ', 'Thẻ Thành viên: ngưỡng', '.the-hang--thanhvien .tvtc-nguong'],
  ['Trang chủ', 'Thẻ Thành viên: hệ số', '.the-hang--thanhvien .tvtc-he-so'],
  ['Trang chủ', 'Thẻ Thành viên: quyền lợi', '.the-hang--thanhvien .tvtc-ds li'],
  ['Trang chủ', 'Thẻ Bạc: tên hạng', '.the-hang--bac h3'],
  ['Trang chủ', 'Thẻ Bạc: ngưỡng', '.the-hang--bac .tvtc-nguong'],
  ['Trang chủ', 'Thẻ Bạc: hệ số', '.the-hang--bac .tvtc-he-so'],
  ['Trang chủ', 'Thẻ Bạc: quyền lợi', '.the-hang--bac .tvtc-ds li'],
  ['Trang chủ', 'Thẻ Vàng: tên hạng', '.the-hang--vang h3'],
  ['Trang chủ', 'Thẻ Vàng: ngưỡng', '.the-hang--vang .tvtc-nguong'],
  ['Trang chủ', 'Thẻ Vàng: hệ số', '.the-hang--vang .tvtc-he-so'],
  ['Trang chủ', 'Thẻ Vàng: quyền lợi', '.the-hang--vang .tvtc-ds li'],
  ['Trang chủ', 'Nhãn "Hạng của bạn"', '.tvtc-nhan'],
  ['Trang chủ', 'Dải chào: dòng chính', '.chao__dong-chinh'],
  ['Trang chủ', 'Dải chào: nút', '.chao__dat'],
  ['Chân trang', 'Tiêu đề nhóm liên kết', '.chan-muc h2'],
  ['Chân trang', 'Mô tả thương hiệu', '.chan-thuong-hieu > p'],
  ['Chân trang', 'Liên kết', '.chan-ds a'],
  ['Chân trang', 'Dòng bản quyền', '.chan .copyright'],
  ['Thành viên', 'Thẻ hạng: đầu thẻ', '.tv-hang-the__dau strong'],
  ['Thành viên', 'Thẻ Thành viên: dt', '.tv-hang-the.the-hang--thanhvien dt'],
  ['Thành viên', 'Thẻ Thành viên: dd', '.tv-hang-the.the-hang--thanhvien dd'],
  ['Thành viên', 'Thẻ Bạc: dt', '.tv-hang-the.the-hang--bac dt'],
  ['Thành viên', 'Thẻ Bạc: dd', '.tv-hang-the.the-hang--bac dd'],
  ['Thành viên', 'Thẻ Vàng: dt', '.tv-hang-the.the-hang--vang dt'],
  ['Thành viên', 'Thẻ Vàng: dd', '.tv-hang-the.the-hang--vang dd'],
  ['Thành viên', 'Huy hiệu hạng (viền, biểu tượng)', '.tv-hang-the .the-hang__huy', 'icon'],
  ['Giỏ hàng', 'Khung tóm tắt điểm: số', '.dtt__diem strong, .dtt__so'],
  ['Giỏ hàng', 'Khung tóm tắt điểm: chữ', '.dtt__chu']
];
const TRANG = { 'Trang chủ': '/', 'Chân trang': '/', 'Thành viên': '/ThanhVien', 'Giỏ hàng': '/Cart' };

// Chạy trong trình duyệt: lấy màu chữ + các điểm dừng màu nền của một phần tử
function trongTrang(sel, kieu) {
  const ra = c => { const m = c.match(/rgba?\(([^)]+)\)/); if (!m) return null; const [r, g, b, a = 1] = m[1].split(/[ ,\/]+/).filter(Boolean).map(Number); return { r, g, b, a }; };
  const tatCa = c => [...String(c).matchAll(/rgba?\([^)]+\)/g)].map(x => ra(x[0])).filter(x => x && x.a > 0);
  const hoa = (f, b) => ({ r: f.r * f.a + b.r * (1 - f.a), g: f.g * f.a + b.g * (1 - f.a), b: f.b * f.a + b.b * (1 - f.a), a: 1 });
  const nen = el => {
    for (let a = el; a; a = a.parentElement) {
      const cs = getComputedStyle(a);
      const mau = ra(cs.backgroundColor);
      if (mau && mau.a > 0.9) return [mau];
      if (/gradient/.test(cs.backgroundImage) && !(a === el && cs.webkitTextFillColor === 'rgba(0, 0, 0, 0)')) {
        const dung = tatCa(cs.backgroundImage).filter(x => x.a >= 0.9);
        if (dung.length) return dung;
      }
      if (mau && mau.a > 0) return [hoa(mau, { r: 255, g: 255, b: 255 })];
    }
    return [{ r: 255, g: 255, b: 255, a: 1 }];
  };
  return [...document.querySelectorAll(sel)].filter(e => e.offsetParent !== null || getComputedStyle(e).position === 'fixed').slice(0, 6).map(el => {
    const cs = getComputedStyle(el);
    let chu = [ra(cs.color)];
    if (cs.webkitTextFillColor === 'rgba(0, 0, 0, 0)') chu = tatCa(cs.backgroundImage);          // chữ gradient
    if (kieu === 'icon') chu = [ra(cs.borderTopColor === 'rgba(0, 0, 0, 0)' ? cs.color : cs.borderTopColor)];
    let nenLs = nen(el);
    // Vệt sáng quét của thẻ Thành viên làm nền sáng thêm tối đa ~6%: tính cả trường hợp xấu nhất
    const the = el.closest('.the-hang--thanhvien');
    if (the) nenLs = nenLs.concat(nenLs.map(n => hoa({ r: 255, g: 255, b: 255, a: 0.06 }, n)));
    const px = parseFloat(cs.fontSize), dam = parseInt(cs.fontWeight, 10) >= 700;
    return { chu, nen: nenLs, lon: px >= 24 || (px >= 18.66 && dam), px, text: (el.textContent || '').trim().slice(0, 28) };
  });
}
const lin = v => { v /= 255; return v <= 0.03928 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); };
const L = c => 0.2126 * lin(c.r) + 0.7152 * lin(c.g) + 0.0722 * lin(c.b);
const ti = (a, b) => { const x = L(a), y = L(b); return (Math.max(x, y) + 0.05) / (Math.min(x, y) + 0.05); };
const hex = c => '#' + [c.r, c.g, c.b].map(v => Math.round(v).toString(16).padStart(2, '0')).join('').toUpperCase();

(async () => {
  const b = await pw.chromium.launch();
  const dong = []; let sai = 0, demIcon = 0;
  for (const [ten, who] of [['khách', null], ['khách demo', DEMO]]) {
    for (const w of [1280, 375]) {
      const ctx = await b.newContext({ viewport: { width: w, height: 900 }, reducedMotion: 'reduce' });
      const p = await ctx.newPage();
      if (who) {
        await p.goto(BASE + '/Account/Login');
        await p.fill('input[type=email], input[name*=Email i]', who);
        await p.fill('input[type=password]', PASSWORD);
        await Promise.all([p.waitForLoadState('networkidle'), p.press('input[type=password]', 'Enter')]);
      }
      const daXet = new Set();
      for (const trang of ['/', '/ThanhVien', '/Cart']) {
        if (!who && trang !== '/') continue;
        await p.goto(BASE + trang, { waitUntil: 'load' });
        for (let y = 0; y < 8000; y += 700) { await p.evaluate(v => scrollTo(0, v), y); await p.waitForTimeout(80); }
        await p.waitForTimeout(500);
        for (const [tr, mota, sel, kieu] of CAC_CAP) {
          if (TRANG[tr] !== trang) continue;
          // Truyền mã hàm dưới dạng chuỗi để chạy trong trình duyệt (hàm tự chứa, không dùng biến ngoài)
          const kq2 = await p.evaluate(([f, s, k]) => new Function('return ' + f)()(s, k), [trongTrang.toString(), sel, kieu || '']);
          for (const e of kq2) {
            let tot = 99, cap = '';
            for (const c of e.chu) for (const n of e.nen) { const r = ti(c, n); if (r < tot) { tot = r; cap = hex(c) + ' / ' + hex(n); } }
            const nguong = kieu === 'icon' || e.lon ? 3 : 4.5;
            const khoa = [tr, mota, cap, w, who ? 'demo' : 'khach'].join('|');
            if (daXet.has(khoa)) continue; daXet.add(khoa);
            const ok = tot >= nguong; if (!ok) sai++; if (kieu === 'icon') demIcon++;
            dong.push({ tr, mota, ten, w, cap, ti: tot, nguong, ok, text: e.text });
          }
        }
      }
      await ctx.close();
    }
  }
  await b.close();
  // Gộp theo (trang, mô tả, cặp màu): giữ tỉ lệ thấp nhất
  const gop = new Map();
  for (const d of dong) { const k = d.tr + '|' + d.mota + '|' + d.cap; if (!gop.has(k) || gop.get(k).ti > d.ti) gop.set(k, d); }
  const bang = ['| Trang | Thành phần | Chữ / nền (xấu nhất) | Tỉ lệ | Ngưỡng | Kết quả |', '|---|---|---|---|---|---|'];
  for (const d of [...gop.values()]) bang.push(`| ${d.tr} | ${d.mota} | ${d.cap} | ${d.ti.toFixed(2)}:1 | ${d.nguong}:1 | ${d.ok ? 'Đạt' : 'KHÔNG ĐẠT'} |`);
  const kqChu = bang.join('\n') + `\n\nTổng cặp màu: ${gop.size}; không đạt: ${[...gop.values()].filter(d => !d.ok).length}\n`;
  console.log(kqChu);
  if (process.env.OUT_FILE) fs.writeFileSync(process.env.OUT_FILE, kqChu);
  process.exit([...gop.values()].some(d => !d.ok) ? 1 : 0);
})();
