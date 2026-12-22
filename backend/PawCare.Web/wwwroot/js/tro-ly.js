// Trợ lý PawCare (B7). Trang chỉ gửi lựa chọn và vẽ kết quả; giá, giờ trống, đơn hàng do máy chủ tính.
// Mọi chữ từ máy chủ hay khách đều gắn bằng textContent, không ghép chuỗi HTML.
(function () {
  'use strict';
  const tl = document.getElementById('tro-ly');
  if (!tl) return;

  const goc = tl.dataset.goc || '/';
  const log = tl.querySelector('.tl-nhat-ky');
  const o = tl.querySelector('#tl-cau');
  const token = tl.querySelector('input[name=__RequestVerificationToken]');
  const TEN = { baogia: 'Báo giá cho bé', giotrong: 'Giờ trống gần nhất', chinhsach: 'Chính sách hủy, cọc', donhang: 'Đơn của tôi', giomocua: 'Giờ mở cửa và liên hệ' };

  // ------------------------------------------------------------ tạo phần tử
  function el(tag, cls, chu) {
    const e = document.createElement(tag);
    if (cls) e.className = cls;
    if (chu != null) e.textContent = chu;
    return e;
  }
  function link(chu, href, cls) { const a = el('a', cls, chu); a.href = href; return a; }
  function nut(chu, ten) { const b = el('button', null, chu); b.type = 'button'; b.dataset.tl = ten; return b; }
  function tien(n) { return Number(n || 0).toLocaleString('vi-VN') + ' ₫'; }

  // ------------------------------------------------------------ gọi máy chủ
  function gui(duong, du) {
    const fd = new FormData();
    Object.keys(du || {}).forEach(function (k) { if (du[k] != null && du[k] !== '') fd.append(k, du[k]); });
    return fetch(goc + 'TroLy/' + duong, {
      method: 'POST', body: fd, credentials: 'same-origin',
      headers: { RequestVerificationToken: token.value, Accept: 'application/json' }
    })
      .then(function (r) {
        return r.json().catch(function () {
          return { ok: false, message: r.status === 400 ? 'Trang đã cũ. Bạn tải lại trang rồi thử lại nhé.' : 'Không tải được dữ liệu. Vui lòng thử lại.' };
        });
      })
      .catch(function () { return { ok: false, message: 'Mất kết nối. Vui lòng thử lại.' }; });
  }

  let duLieu = null; // bé và dịch vụ, tải một lần cho mỗi trang
  function khoiDong() {
    if (!duLieu) duLieu = gui('KhoiDong').then(function (r) { if (!r.ok) duLieu = null; return r; });
    return duLieu;
  }

  // ------------------------------------------------------------ lịch sử (sessionStorage, có thể bị chặn nên bọc try/catch)
  let lichSu = [];
  try {
    const cu = JSON.parse(sessionStorage.getItem('tro-ly') || 'null');
    if (cu && cu.ai === tl.dataset.ai && Array.isArray(cu.muc)) lichSu = cu.muc;
    else sessionStorage.removeItem('tro-ly');
  } catch (e) { lichSu = []; }
  function luu() {
    try { sessionStorage.setItem('tro-ly', JSON.stringify({ ai: tl.dataset.ai, muc: lichSu.slice(-30) })); } catch (e) { /* bỏ qua */ }
  }

  // ------------------------------------------------------------ vẽ một tin nhắn
  function tin(cuaKhach) {
    const d = el('div', 'tl-tin' + (cuaKhach ? ' tl-tin--toi' : ''));
    log.appendChild(d);
    return d;
  }
  function cuon(d) { log.scrollTop = d.offsetTop - log.offsetTop - 8; }

  const VE = {
    khach: function (d, m) { d.textContent = m.chu; },
    bot: function (d, m) { d.appendChild(el('p', null, m.chu)); },
    mau: function (d, m) {
      const t = tl.querySelector('template[data-mau="' + m.ten + '"]');
      if (t) d.appendChild(t.content.cloneNode(true));
    },
    gia: function (d, m) {
      const r = m.d;
      d.appendChild(el('p', 'tl-dam', r.dichVu + ' – ' + r.be));
      const bang = el('table', 'tl-gia');
      const dong = function (ten, giaTri, cls) {
        const tr = bang.insertRow();
        if (cls) tr.className = cls;
        tr.appendChild(el('th', null, ten)).scope = 'row';
        tr.appendChild(el('td', null, giaTri));
      };
      dong('Giá gốc', tien(r.giaGoc));
      if (r.khuyenMai) dong('Giá khuyến mãi', tien(r.giaApDung));
      dong('Phụ thu cân nặng, lông', tien(r.phuThu));
      if (r.phuThuMeo > 0) dong('Phụ thu mèo', tien(r.phuThuMeo));
      dong('Tạm tính', tien(r.tamTinh), 'tl-tong');
      d.appendChild(bang);
      d.appendChild(link('Đặt lịch với giá này', r.url, 'tl-chinh'));
    },
    moc: function (d, m) {
      const r = m.d;
      d.appendChild(el('p', 'tl-dam', r.dichVu + ' – ' + r.be));
      if (!r.moc.length) {
        d.appendChild(el('p', null, 'Chưa tìm được giờ trống trong 30 ngày tới. Bạn gọi 0123456789 để tiệm xếp giúp.'));
        return;
      }
      d.appendChild(el('p', null, 'Giờ gần nhất còn trống (chưa giữ chỗ):'));
      const ds = el('div', 'tl-moc');
      r.moc.forEach(function (x) { ds.appendChild(link(x.nhan, x.url)); });
      d.appendChild(ds);
      if (!r.dangNhap) d.appendChild(el('p', 'tl-nho', 'Bạn cần đăng nhập và lưu hồ sơ bé để giữ chỗ.'));
      else if (!r.coHoSo) d.appendChild(el('p', 'tl-nho', 'Trang Đặt lịch sẽ nhờ bạn lưu hồ sơ bé trước.'));
    },
    // Đơn hàng không lưu vào lịch sử: mở lại trang thì hỏi máy chủ lại
    donhang: function (d) {
      d.appendChild(el('p', null, 'Đang tải đơn…'));
      gui('DonCuaToi').then(function (r) {
        d.textContent = '';
        if (!r.ok) { d.appendChild(el('p', null, r.message)); return; }
        if (!r.dangNhap) {
          d.appendChild(el('p', null, 'Bạn cần đăng nhập để xem đơn của mình.'));
          d.appendChild(link('Đăng nhập', r.url, 'tl-chinh'));
          return;
        }
        if (!r.don.length) { d.appendChild(el('p', null, 'Bạn chưa có đơn nào.')); return; }
        d.appendChild(el('p', 'tl-dam', 'Đơn gần nhất của bạn'));
        const ds = el('ul', 'tl-don');
        r.don.forEach(function (x) {
          const li = el('li');
          li.appendChild(link(x.ma, x.url));
          li.appendChild(el('span', null, x.ngay + ' · ' + x.trangThai + ' · ' + tien(x.tong)));
          ds.appendChild(li);
        });
        d.appendChild(ds);
      });
    },
    // Câu trả lời lấy thẳng từ trang /FAQ để không chép nội dung sang chỗ thứ hai
    faq: function (d, m) {
      d.appendChild(el('p', 'tl-dam', m.cau));
      const than = d.appendChild(el('div'));
      d.appendChild(link('Xem trang Câu hỏi thường gặp', goc + 'FAQ'));
      fetch(goc + 'FAQ', { credentials: 'same-origin' })
        .then(function (r) { return r.ok ? r.text() : ''; })
        .then(function (html) {
          const muc = Array.from(new DOMParser().parseFromString(html, 'text/html').querySelectorAll('.faq-item'))
            .find(function (x) { return x.querySelector('summary').textContent.trim() === m.cau; });
          if (!muc) return;
          Array.from(muc.children).forEach(function (c) { if (c.tagName !== 'SUMMARY') than.appendChild(document.importNode(c, true)); });
        })
        .catch(function () { /* còn link sang trang FAQ */ });
    },
    sanpham: function (d) {
      d.appendChild(el('p', null, 'Mời bạn xem thức ăn, phụ kiện trong cửa hàng.'));
      d.appendChild(link('Vào cửa hàng', goc + 'Products?Types=SanPham', 'tl-chinh'));
    },
    khonghieu: function (d) {
      d.appendChild(el('p', null, 'Mình chưa hiểu câu này. Bạn chọn một gợi ý hoặc gọi hotline nhé.'));
      const ds = el('div', 'tl-goi-y');
      ['baogia', 'giotrong', 'chinhsach', 'donhang'].forEach(function (t) { ds.appendChild(nut(TEN[t], t)); });
      d.appendChild(ds);
      d.appendChild(link('Hotline 0123456789', 'tel:0123456789'));
    }
  };

  function ve(m) {
    if (!VE[m.t]) return null;
    const d = tin(m.t === 'khach');
    VE[m.t](d, m);
    return d;
  }
  function them(m) {
    const d = ve(m);
    lichSu.push(m);
    luu();
    if (d) cuon(d);
    return d;
  }

  // ------------------------------------------------------------ ô chọn cho Báo giá và Giờ trống (không lưu vào lịch sử)
  let soForm = 0;
  function moForm(loai, san) {
    log.querySelectorAll('.tl-tin--form').forEach(function (x) { x.remove(); });
    const d = tin(false);
    d.classList.add('tl-tin--form');
    d.appendChild(el('p', null, 'Đang tải…'));
    khoiDong().then(function (r) {
      d.textContent = '';
      if (!r.ok) { d.appendChild(el('p', null, r.message)); return; }
      const n = ++soForm;
      const form = el('form', 'tl-form');
      form.noValidate = true;

      const o_ = function (cha, nhan, dieuKhien) {
        const id = 'tl-f' + n + '-' + dieuKhien.name;
        dieuKhien.id = id;
        const l = el('label', null, nhan);
        l.htmlFor = id;
        cha.appendChild(l);
        cha.appendChild(dieuKhien);
        return dieuKhien;
      };
      const chon = function (ten, ds, giaTri) {
        const s = el('select');
        s.name = ten;
        ds.forEach(function (x) { s.add(new Option(x[1], x[0])); });
        if (giaTri != null && ds.some(function (x) { return String(x[0]) === String(giaTri); })) s.value = String(giaTri);
        return s;
      };

      let be = null;
      if (r.pets.length) {
        // Khách gõ "mèo" mà không ghi cân nặng: chọn sẵn bé mèo trong hồ sơ, không có thì nhập tay
        const hop = san.weight ? null : r.pets.find(function (p) { return !san.species || p.species === san.species; });
        be = o_(form, 'Bé', chon('petId', r.pets.map(function (p) { return [p.id, p.ten + ' – ' + p.moTa]; }).concat([['', 'Bé khác (nhập thông số)']]), hop ? hop.id : ''));
      }
      const tay = form.appendChild(el('div', 'tl-tay'));
      const loaiBe = o_(tay, 'Loài', chon('species', [['Cho', 'Chó'], ['Meo', 'Mèo']], san.species));
      const can = el('input');
      can.name = 'weight'; can.type = 'text'; can.inputMode = 'decimal'; can.placeholder = '1 – 70';
      if (san.weight) can.value = String(san.weight).replace('.', ',');
      o_(tay, 'Cân nặng (kg)', can);
      const boLong = o_(tay, 'Độ dài lông', chon('coat', [['Ngan', 'Lông ngắn'], ['Dai', 'Lông dài']], san.coat));
      const dv = o_(form, 'Dịch vụ', chon('serviceId', r.services.map(function (s) { return [s.id, s.ten]; }), san.serviceId));

      const bam = el('button', 'tl-chinh', loai === 'baogia' ? 'Xem giá' : 'Tìm giờ trống');
      bam.type = 'submit';
      form.appendChild(bam);
      const loi = form.appendChild(el('p', 'tl-loi'));
      loi.setAttribute('role', 'alert');
      const doiBe = function () { tay.hidden = !!(be && be.value); };
      if (be) be.addEventListener('change', doiBe);
      doiBe();

      // Dùng aria-disabled thay cho disabled: nút bị disabled sẽ làm mất focus của người dùng bàn phím
      let dangGui = false;
      form.addEventListener('submit', function (e) {
        e.preventDefault();
        if (dangGui) return;
        dangGui = true;
        loi.textContent = '';
        bam.setAttribute('aria-disabled', 'true');
        const du = { serviceId: dv.value };
        if (be && be.value) du.petId = be.value;
        else { du.species = loaiBe.value; du.weight = can.value.trim(); du.coat = boLong.value; }
        gui(loai === 'baogia' ? 'BaoGia' : 'GioTrong', du).then(function (kq) {
          dangGui = false;
          bam.removeAttribute('aria-disabled');
          if (!kq.ok) { loi.textContent = kq.message; return; }
          them({ t: loai === 'baogia' ? 'gia' : 'moc', d: kq });
        });
      });
      d.appendChild(form);
      cuon(d);
      (be || loaiBe).focus({ preventScroll: true });
    });
    cuon(d);
  }

  // ------------------------------------------------------------ xử lý một yêu cầu
  function lam(ten, san) {
    if (ten === 'baogia' || ten === 'giotrong') moForm(ten, san || {});
    else if (ten === 'chinhsach' || ten === 'giomocua') them({ t: 'mau', ten: ten });
    else if (ten === 'donhang' || ten === 'sanpham') them({ t: ten });
  }

  tl.addEventListener('click', function (e) {
    const b = e.target.closest('button[data-tl]');
    if (!b) return;
    them({ t: 'khach', chu: TEN[b.dataset.tl] });
    lam(b.dataset.tl);
  });

  let dangHoi = false;
  tl.querySelector('.tl-go').addEventListener('submit', function (e) {
    e.preventDefault();
    const cau = o.value.trim();
    if (!cau || dangHoi) return;
    dangHoi = true;
    o.value = '';
    them({ t: 'khach', chu: cau });
    gui('Hoi', { cau: cau }).then(function (r) {
      dangHoi = false;
      if (!r.ok) them({ t: 'bot', chu: r.message });
      else if (r.loai === 'faq') them({ t: 'faq', cau: r.cauHoi });
      else if (r.loai === 'khonghieu') them({ t: 'khonghieu' });
      else lam(r.loai, r);
    });
  });

  // ------------------------------------------------------------ mở, đóng
  let daVe = false;
  tl.addEventListener('toggle', function () {
    if (!tl.open || daVe) return;
    daVe = true;
    tin(false).appendChild(el('p', null, 'Chào bạn! Chọn một gợi ý bên dưới hoặc gõ câu hỏi.'));
    let cuoi = null;
    lichSu.forEach(function (m) { cuoi = ve(m) || cuoi; });
    if (cuoi) cuon(cuoi);
  });

  document.addEventListener('keydown', function (e) {
    if (e.key !== 'Escape' || !tl.open) return;
    const dangOTrong = tl.contains(document.activeElement);
    tl.open = false;
    if (dangOTrong) tl.querySelector('.tl-nut').focus(); // trả focus về nút đã mở
  });

  // composedPath giữ đường đi lúc bấm, nên nút vừa bị vẽ lại trong khung không bị coi là bấm ra ngoài
  document.addEventListener('click', function (e) {
    if (tl.open && !e.composedPath().includes(tl)) tl.open = false;
  });

  // ------------------------------------------------------------ bong bóng gợi ý: một lần mỗi phiên, tự ẩn sau 6 giây
  let bong = null;
  function dongBong() { if (bong) { bong.remove(); bong = null; } }
  setTimeout(function () {
    // Điện thoại ở trang giỏ hàng: không hiện để khỏi che dòng Tạm tính
    if (tl.open || (window.innerWidth < 600 && document.getElementById('cart-total'))) return;
    try {
      if (sessionStorage.getItem('tl-bong')) return;
      sessionStorage.setItem('tl-bong', '1');
    } catch (e) { return; } // không nhớ được thì không hiện, tránh hiện lại ở mỗi trang

    bong = el('div', 'tl-bong');
    const mo = el('button', 'tl-bong__mo', 'Hỏi giờ trống, báo giá');
    mo.type = 'button';
    mo.addEventListener('click', function (e) { e.stopPropagation(); dongBong(); tl.open = true; });
    const dong = el('button', 'tl-bong__dong', '×');
    dong.type = 'button';
    dong.setAttribute('aria-label', 'Đóng gợi ý');
    dong.addEventListener('click', dongBong);
    bong.appendChild(mo);
    bong.appendChild(dong);
    const nutMo = tl.querySelector('.tl-nut').getBoundingClientRect();
    bong.style.right = (document.documentElement.clientWidth - nutMo.right) + 'px';
    bong.style.bottom = (document.documentElement.clientHeight - nutMo.top + 14) + 'px';
    document.body.appendChild(bong);
    setTimeout(dongBong, 6000);
  }, 6000);
  tl.addEventListener('toggle', function () { if (tl.open) dongBong(); });

  // Trang Đặt lịch có thanh giá cố định ở đáy, Trang chủ (điện thoại) có thanh "Đặt lịch" dính đáy: đo mép trên thật
  // của thanh (chiều cao + khoảng cách đáy) để nút không che nút đặt lịch. Thanh đang ẩn thì bằng 0.
  const thanh = document.querySelector('.bk-bottombar, .home-dat-lich');
  if (thanh) {
    new ResizeObserver(function () { const cao = thanh.offsetHeight;
      tl.style.setProperty('--tl-day', (cao ? cao + parseFloat(getComputedStyle(thanh).bottom) : 0) + 'px'); }).observe(thanh);
  }
})();
