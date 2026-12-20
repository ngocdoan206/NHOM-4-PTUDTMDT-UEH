// Bước 2 – trang Đặt lịch nhiều bé (một trang, 2 màn):
//  Màn 1: chọn 1–3 bé từ hồ sơ (hoặc thêm nhanh) và 1–4 dịch vụ cho từng bé.
//  Màn 2: cách xếp (Nối tiếp / Cùng lúc), groomer, dải 7 ngày, giờ bắt đầu, rồi giữ chỗ 10 phút.
// Trang chỉ gửi lựa chọn. Giá (Booking/Gia), giờ trống (Booking/Slots, Booking/Ngay) và việc giữ chỗ (Booking/Hold)
// đều do máy chủ tính và kiểm tra lại; ở đây không có công thức giá nào.
(function () {
  'use strict';

  const dataEl = document.getElementById('bk-data');
  if (!dataEl) return;
  const D = JSON.parse(dataEl.textContent);
  const $ = function (id) { return document.getElementById(id); };

  // ------------------------------------------------------------ trạng thái
  const S = {
    pets: [],            // [{ petId, serviceIds: [], groomerId }] theo thứ tự khách chọn
    cach: 2,             // 1 = Cùng lúc, 2 = Nối tiếp
    groomerId: 0,        // Nối tiếp: 0 = bất kỳ
    screen: 1,
    gia: null,           // Kết quả Booking/Gia gần nhất
    giaError: null,
    cungLucOk: false,
    weekStart: D.minDate,
    date: null,
    slots: [],
    slot: null,
    dichVuCho: (D.prefill.dichVuCho || []).slice(), // Dịch vụ chọn sẵn cho bé đầu tiên được chọn
    pendingStart: null   // Giờ cần chọn sau khi tải xong (bấm gợi ý)
  };
  let giaSeq = 0, daySeq = 0, slotSeq = 0;

  // ------------------------------------------------------------ tiện ích
  function esc(s) {
    return String(s == null ? '' : s).replace(/[&<>"']/g, function (c) {
      return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c];
    });
  }
  function icon(name, cls) { return '<svg class="ti ' + (cls || '') + '" aria-hidden="true"><use href="#ti-' + name + '"/></svg>'; }
  function money(n) { return Number(n || 0).toLocaleString('vi-VN') + ' ₫'; }
  function petById(id) { return D.pets.find(function (p) { return p.id === id; }); }
  function svcById(id) { return D.services.find(function (s) { return s.id === id; }); }
  function groomerById(id) { return D.groomers.find(function (g) { return g.id === id; }); }
  function petMeta(p) {
    return (p.species === 2 ? 'Mèo' : 'Chó') + ' · ' + String(p.weightKg).replace('.', ',') + ' kg · lông ' + (p.coat === 2 ? 'dài' : 'ngắn');
  }
  function petIcon(p) { return p && p.species === 2 ? 'cat' : 'dog'; }
  function addDays(iso, n) {
    const d = new Date(iso + 'T00:00:00');
    d.setDate(d.getDate() + n);
    const pad = function (x) { return (x < 10 ? '0' : '') + x; };
    return d.getFullYear() + '-' + pad(d.getMonth() + 1) + '-' + pad(d.getDate());
  }
  function show(el, on) { if (el) el.hidden = !on; }
  function petsWithServices() { return S.pets.filter(function (p) { return p.serviceIds.length > 0; }); }

  // Lựa chọn gửi lên máy chủ: mỗi bé "petId-dv1.dv2-groomerId" (groomerId chỉ dùng khi Cùng lúc)
  function chonParams(list) {
    const q = new URLSearchParams();
    (list || S.pets).forEach(function (p) {
      q.append('chon', p.petId + '-' + p.serviceIds.join('.') + '-' + (S.cach === 1 ? (p.groomerId || 0) : 0));
    });
    return q;
  }
  function slotParams() {
    const q = chonParams();
    q.set('cach', String(S.cach));
    q.set('groomerId', String(S.cach === 2 ? S.groomerId : 0));
    return q;
  }
  function getJson(url) {
    return fetch(url, { headers: { Accept: 'application/json' }, credentials: 'same-origin' })
      .then(function (r) { return r.json().catch(function () { return { ok: false, message: 'Không tải được dữ liệu. Vui lòng thử lại.' }; }); })
      .catch(function () { return { ok: false, message: 'Mất kết nối. Vui lòng thử lại.' }; });
  }

  // ------------------------------------------------------------ màn 1: chọn bé
  function renderPets() {
    const list = $('pet-list');
    const full = S.pets.length >= D.maxPets;
    list.innerHTML = D.pets.map(function (p) {
      const on = S.pets.some(function (x) { return x.petId === p.id; });
      const off = !on && full;
      return '<label class="bk-pet' + (on ? ' is-selected' : '') + (off ? ' is-disabled' : '') + '">' +
        '<input type="checkbox" value="' + p.id + '"' + (on ? ' checked' : '') + (off ? ' disabled' : '') + ' />' +
        '<span class="bk-avatar bk-avatar--pet">' + icon(petIcon(p)) + '</span>' +
        '<span class="bk-pet__text"><span class="bk-pet__name">' + esc(p.name) + '</span>' +
        '<span class="bk-note">' + esc(petMeta(p)) + '</span></span>' +
        '<span class="bk-pet__check">' + icon('check') + '</span>' +
        '</label>';
    }).join('');
    show($('pet-empty'), D.pets.length === 0);
    $('pet-count').textContent = S.pets.length > 0
      ? 'Đã chọn ' + S.pets.length + '/' + D.maxPets + ' bé'
      : 'Tối đa ' + D.maxPets + ' bé mỗi lần hẹn';
  }

  function togglePet(id, on) {
    if (on) {
      if (S.pets.length >= D.maxPets || S.pets.some(function (x) { return x.petId === id; })) return;
      const sids = S.dichVuCho.splice(0).filter(function (sid) { return !!svcById(sid); });
      S.pets.push({ petId: id, serviceIds: sids, groomerId: 0 });
    } else {
      S.pets = S.pets.filter(function (x) { return x.petId !== id; });
    }
    renderPets();
    renderServices();
    refreshGia();
  }

  $('pet-list').addEventListener('change', function (e) {
    if (e.target.matches('input[type=checkbox]')) togglePet(parseInt(e.target.value, 10), e.target.checked);
  });

  // ------------------------------------------------------------ màn 1: dịch vụ từng bé
  // Lý do khóa một dịch vụ (trùng phần Tắm / Cắt tỉa / Tai / Móng với dịch vụ đã chọn của cùng bé)
  function lyDoKhoa(svc, pet) {
    if (pet.serviceIds.indexOf(svc.id) >= 0) return null;
    for (let i = 0; i < pet.serviceIds.length; i++) {
      const other = svcById(pet.serviceIds[i]);
      if (other && (other.thanhPhan & svc.thanhPhan) !== 0) return 'Đã có trong ' + other.name;
    }
    if (pet.serviceIds.length >= D.maxServices) return 'Tối đa ' + D.maxServices + ' dịch vụ mỗi bé';
    return null;
  }

  function giaCuaBe(petId) {
    if (!S.gia || !S.gia.pets) return null;
    return S.gia.pets.find(function (x) { return x.petId === petId; }) || null;
  }

  function renderServices() {
    const wrap = $('pet-services');
    wrap.innerHTML = S.pets.map(function (sel, idx) {
      const p = petById(sel.petId);
      if (!p) return '';
      const g = giaCuaBe(sel.petId);
      const rows = D.services.map(function (s) {
        const on = sel.serviceIds.indexOf(s.id) >= 0;
        const reason = lyDoKhoa(s, sel);
        return '<label class="bk-svc' + (on ? ' is-selected' : '') + (reason ? ' is-locked' : '') + '">' +
          '<input type="checkbox" data-pet="' + sel.petId + '" value="' + s.id + '"' + (on ? ' checked' : '') + (reason ? ' disabled aria-describedby="lk-' + sel.petId + '-' + s.id + '"' : '') + ' />' +
          '<span class="bk-svc__body">' +
          '<span class="bk-svc__name">' + esc(s.name) + ' <span class="bk-badge ' + (s.isCombo ? 'bk-badge--combo' : 'bk-badge--svc') + '">' + (s.isCombo ? 'Combo' : 'Dịch vụ') + '</span></span>' +
          '<span class="bk-note">' + s.minutes + ' phút · <span class="bk-money">' + (s.isPriceFrom ? 'Từ ' : '') + money(s.price) + '</span></span>' +
          (reason ? '<span class="bk-svc__lock" id="lk-' + sel.petId + '-' + s.id + '">' + icon('lock') + esc(reason) + '</span>' : '') +
          '</span></label>';
      }).join('');

      let foot = '';
      if (g) {
        foot = '<p class="bk-pet-total">Tạm tính cho <span class="bk-nowrap">' + esc(p.name) + '</span>: <strong class="bk-money">' + money(g.total) + '</strong> · ' + g.minutes + ' phút</p>';
        if (g.goiY) {
          foot += '<div class="bk-tip">' + icon('info-circle') + '<p>' + esc(g.goiY.name) + ' cho ' + esc(p.name) + ' chỉ <strong class="bk-money">' + money(g.goiY.price) +
            '</strong>, ít hơn <span class="bk-money">' + money(g.goiY.tietKiem) + '</span> so với các dịch vụ đang chọn.</p>' +
            '<button type="button" class="btn btn-soft" data-trongoi="' + sel.petId + '" data-svc="' + g.goiY.serviceId + '">Đổi sang ' + esc(g.goiY.name) + '</button></div>';
        }
      } else if (sel.serviceIds.length === 0) {
        foot = '<p class="bk-note">Chọn ít nhất một dịch vụ cho ' + esc(p.name) + '.</p>';
      }

      return '<div class="bk-card bk-petcard">' +
        '<div class="bk-card__head"><h3 class="bk-h3"><span class="bk-avatar bk-avatar--pet bk-avatar--sm">' + icon(petIcon(p)) + '</span>' +
        'Dịch vụ cho <span class="bk-nowrap">' + esc(p.name) + '</span></h3>' +
        '<span class="bk-note">Bé ' + (idx + 1) + ' · ' + sel.serviceIds.length + '/' + D.maxServices + ' dịch vụ</span></div>' +
        '<fieldset class="bk-svcs"><legend class="sr-only">Dịch vụ cho ' + esc(p.name) + '</legend>' + rows + '</fieldset>' + foot +
        '</div>';
    }).join('');
  }

  $('pet-services').addEventListener('change', function (e) {
    const t = e.target;
    if (!t.matches('input[type=checkbox][data-pet]')) return;
    const sel = S.pets.find(function (x) { return x.petId === parseInt(t.dataset.pet, 10); });
    const sid = parseInt(t.value, 10);
    if (!sel) return;
    if (t.checked) { if (sel.serviceIds.indexOf(sid) < 0 && sel.serviceIds.length < D.maxServices) sel.serviceIds.push(sid); }
    else sel.serviceIds = sel.serviceIds.filter(function (x) { return x !== sid; });
    renderServices();
    refreshGia();
    // Giữ focus ở ô vừa bấm sau khi vẽ lại
    const again = document.querySelector('#pet-services input[data-pet="' + sel.petId + '"][value="' + sid + '"]');
    if (again) again.focus();
  });

  $('pet-services').addEventListener('click', function (e) {
    const b = e.target.closest('[data-trongoi]');
    if (!b) return;
    const sel = S.pets.find(function (x) { return x.petId === parseInt(b.dataset.trongoi, 10); });
    if (!sel) return;
    sel.serviceIds = [parseInt(b.dataset.svc, 10)];
    renderServices();
    refreshGia();
  });

  // ------------------------------------------------------------ giá (máy chủ tính)
  let giaTimer = null;
  function refreshGia() {
    clearTimeout(giaTimer);
    giaTimer = setTimeout(loadGia, 200);
  }

  function loadGia() {
    const list = petsWithServices();
    const seq = ++giaSeq;
    if (list.length === 0) {
      S.gia = null; S.giaError = null; S.cungLucOk = false;
      renderPrice();
      return Promise.resolve();
    }
    return getJson(D.urls.gia + '?' + chonParams(list).toString()).then(function (r) {
      if (seq !== giaSeq) return;
      if (r.ok) { S.gia = r; S.giaError = null; S.cungLucOk = !!r.cungLucOk; }
      else { S.gia = null; S.giaError = r.message; S.cungLucOk = false; }
      renderServices();
      renderPrice();
    });
  }

  function renderPrice() {
    const box = $('price-lines');
    if (!S.gia) {
      box.innerHTML = '<p class="bk-note">Chọn bé và dịch vụ để xem giá theo từng bé.</p>';
    } else {
      box.innerHTML = S.gia.pets.map(function (g) {
        const p = petById(g.petId);
        return '<div class="bk-price-pet"><p class="bk-price-pet__name"><span class="bk-avatar bk-avatar--pet bk-avatar--xs">' + icon(petIcon(p)) + '</span><span class="bk-nowrap">' + esc(g.name) + '</span></p>' +
          '<ul>' + g.lines.map(function (l) {
            const extra = [];
            if (l.weightCoat > 0) extra.push('phụ thu cân nặng/lông ' + money(l.weightCoat));
            if (l.cat > 0) extra.push('phụ thu mèo ' + money(l.cat));
            return '<li><span>' + esc(l.name) + (extra.length ? '<small class="bk-note">Giá ' + money(l.basePrice) + ' + ' + extra.join(' + ') + '</small>' : '') + '</span>' +
              '<span class="bk-money">' + money(l.total) + '</span></li>';
          }).join('') + '</ul></div>';
      }).join('');
    }
    const total = S.gia ? S.gia.total : 0;
    $('price-total').textContent = money(total);
    $('bb-total').textContent = money(total);
    const err = $('man-1-error');
    err.textContent = S.giaError || '';
    show(err, !!S.giaError);
  }

  // ------------------------------------------------------------ chuyển màn
  function setStep(n) {
    document.querySelectorAll('#bk-stepper li').forEach(function (li) {
      const k = parseInt(li.dataset.step, 10);
      li.classList.toggle('is-done', k < n);
      li.classList.toggle('is-current', k === n);
      if (k === n) li.setAttribute('aria-current', 'step'); else li.removeAttribute('aria-current');
    });
  }

  function man1Error() {
    if (D.gioiHan) return D.gioiHan;
    if (S.pets.length === 0) return 'Vui lòng chọn ít nhất một bé.';
    const thieu = S.pets.filter(function (p) { return p.serviceIds.length === 0; }).map(function (p) { return petById(p.petId).name; });
    if (thieu.length) return 'Vui lòng chọn dịch vụ cho ' + thieu.join(', ') + '.';
    if (S.giaError) return S.giaError;
    return null;
  }

  function goScreen(n, focus) {
    if (n === 2) {
      const err = man1Error();
      if (err) {
        const box = $('man-1-error');
        box.textContent = err; box.hidden = false;
        box.scrollIntoView({ block: 'center', behavior: 'smooth' });
        return;
      }
    }
    S.screen = n;
    show($('man-1'), n === 1);
    show($('man-2'), n === 2);
    show($('go-2'), n === 1);
    show($('bb-go-2'), n === 1);
    show($('hold-btn'), n === 2);
    show($('bb-hold'), n === 2);
    setStep(n);
    if (n === 2) {
      if (S.pets.length < 2) S.cach = 2;
      else if (S.cach === 1 && !S.cungLucOk) S.cach = 2;
      renderArrange();
      renderGroomers();
      $('man-2-summary').innerHTML = S.pets.map(function (sel) {
        const p = petById(sel.petId);
        return '<span class="bk-nowrap">' + esc(p.name) + '</span>: ' + sel.serviceIds.map(function (id) { return esc(svcById(id).name); }).join(' + ');
      }).join('<br />');
      reloadDaysAndSlots();
    } else {
      S.slot = null;
      renderPick();
    }
    if (focus !== false) {
      const h = $(n === 1 ? 'man-1-title' : 'man-2-title');
      h.focus({ preventScroll: true });
      window.scrollTo({ top: $('bk-stepper').getBoundingClientRect().top + window.scrollY - 16, behavior: 'smooth' });
    }
  }

  $('go-2').addEventListener('click', function () { goScreen(2); });
  $('bb-go-2').addEventListener('click', function () { goScreen(2); });
  $('back-1').addEventListener('click', function () { goScreen(1); });

  // ------------------------------------------------------------ màn 2: cách xếp
  function renderArrange() {
    const box = $('arrange');
    show(box, S.pets.length >= 2);
    show($('opt-cung-luc'), S.cungLucOk);
    box.querySelectorAll('input[name=cach-xep]').forEach(function (r) { r.checked = parseInt(r.value, 10) === S.cach; });
  }

  $('arrange').addEventListener('change', function (e) {
    if (e.target.name !== 'cach-xep') return;
    setCach(parseInt(e.target.value, 10));
  });

  function setCach(c) {
    S.cach = c;
    S.slot = null;
    renderArrange();
    renderGroomers();
    reloadDaysAndSlots();
  }

  $('to-noi-tiep').addEventListener('click', function () { setCach(2); });

  // ------------------------------------------------------------ màn 2: groomer
  // Lý do groomer không nhận được các dịch vụ: "Không làm combo" hoặc "Không làm <dịch vụ>"
  function lyDoGroomer(g, serviceIds) {
    for (let i = 0; i < serviceIds.length; i++) {
      if (g.serviceIds.indexOf(serviceIds[i]) < 0) {
        const s = svcById(serviceIds[i]);
        return s && s.isCombo ? 'Không làm combo' : 'Không làm ' + (s ? s.name.toLowerCase() : 'dịch vụ này');
      }
    }
    return null;
  }

  function groomerCard(opts) {
    // opts: { name, id, value, checked, disabled, note, chip, g }
    const g = opts.g;
    const photo = g
      ? '<span class="bk-groomer__photo"><img src="' + esc(g.photoUrl || '/images/logo/logo-icon.png') + '" alt="Groomer ' + esc(g.name) + '" loading="lazy" decoding="async" onerror="this.onerror=null;this.src=\'/images/logo/logo-icon.png\'" /></span>'
      : '<span class="bk-groomer__photo bk-groomer__photo--any">' + icon('users', 'ti-32') + '</span>';
    const chip = opts.checked && opts.chip ? '<span class="bk-groomer__chip">' + esc(opts.chip) + '</span>' : '';
    const body = g
      ? '<span class="bk-groomer__name">' + esc(g.name) + '</span><span class="bk-note">' + esc(g.title || '') + '</span>' +
        (g.specialties && g.specialties.length ? '<span class="bk-tags">' + g.specialties.slice(0, 3).map(function (t) { return '<i>' + esc(t) + '</i>'; }).join('') + '</span>' : '') +
        (g.bioShort ? '<span class="bk-groomer__bio">' + esc(g.bioShort) + '</span>' : '')
      : '<span class="bk-groomer__name">Bất kỳ</span><span class="bk-note">Hệ thống chọn groomer còn trống, chia đều việc.</span>';
    return '<label class="bk-groomer' + (opts.checked ? ' is-selected' : '') + (opts.disabled ? ' is-disabled' : '') + '">' +
      '<input type="radio" name="' + opts.name + '" value="' + opts.value + '"' + (opts.checked ? ' checked' : '') + (opts.disabled ? ' disabled' : '') + ' />' +
      photo + chip + '<span class="bk-groomer__body">' + body +
      (opts.note ? '<span class="bk-groomer__reason">' + esc(opts.note) + '</span>' : '') + '</span></label>';
  }

  function renderGroomers() {
    const area = $('groomer-area');
    if (S.cach === 2) {
      const all = [];
      S.pets.forEach(function (p) { p.serviceIds.forEach(function (s) { if (all.indexOf(s) < 0) all.push(s); }); });
      const names = S.pets.map(function (p) { return petById(p.petId).name; }).join(', ');
      if (S.groomerId && lyDoGroomer(groomerById(S.groomerId) || { serviceIds: [] }, all)) S.groomerId = 0;
      area.innerHTML = '<fieldset class="bk-groomers"><legend class="sr-only">Chọn groomer</legend>' +
        groomerCard({ name: 'g-all', value: 0, checked: S.groomerId === 0, chip: 'Chăm ' + names }) +
        D.groomers.map(function (g) {
          const reason = lyDoGroomer(g, all);
          return groomerCard({ name: 'g-all', value: g.id, g: g, checked: S.groomerId === g.id, disabled: !!reason, note: reason, chip: 'Chăm ' + names });
        }).join('') + '</fieldset>';
      return;
    }

    // Cùng lúc: mỗi bé một hàng "Chăm <bé>"; groomer đã chọn cho bé khác bị làm mờ "Đang chăm <bé>"
    S.pets.forEach(function (sel) {
      const g = groomerById(sel.groomerId);
      if (sel.groomerId && (!g || lyDoGroomer(g, sel.serviceIds))) sel.groomerId = 0;
    });
    area.innerHTML = S.pets.map(function (sel, idx) {
      const p = petById(sel.petId);
      return '<fieldset class="bk-groomers"><legend class="bk-groomers__title">Chăm <span class="bk-nowrap">' + esc(p.name) + '</span></legend>' +
        groomerCard({ name: 'g-' + idx, value: 0, checked: !sel.groomerId, chip: 'Chăm ' + p.name }) +
        D.groomers.map(function (g) {
          const reason = lyDoGroomer(g, sel.serviceIds);
          const other = S.pets.find(function (o) { return o !== sel && o.groomerId === g.id; });
          const note = reason || (other ? 'Đang chăm ' + petById(other.petId).name : null);
          return groomerCard({ name: 'g-' + idx, value: g.id, g: g, checked: sel.groomerId === g.id, disabled: !!note, note: note, chip: 'Chăm ' + p.name });
        }).join('') + '</fieldset>';
    }).join('');
  }

  $('groomer-area').addEventListener('change', function (e) {
    const t = e.target;
    if (t.type !== 'radio') return;
    const v = parseInt(t.value, 10);
    if (t.name === 'g-all') S.groomerId = v;
    else S.pets[parseInt(t.name.slice(2), 10)].groomerId = v;
    S.slot = null;
    renderGroomers();
    const again = document.querySelector('#groomer-area input[name="' + t.name + '"][value="' + v + '"]');
    if (again) again.focus();
    reloadDaysAndSlots();
  });

  // ------------------------------------------------------------ màn 2: dải 7 ngày
  function reloadDaysAndSlots() {
    loadDays().then(loadSlots);
  }

  function loadDays() {
    const seq = ++daySeq;
    const q = slotParams();
    q.set('from', S.weekStart);
    $('day-list').setAttribute('aria-busy', 'true');
    return getJson(D.urls.ngay + '?' + q.toString()).then(function (r) {
      if (seq !== daySeq) return;
      $('day-list').removeAttribute('aria-busy');
      if (!r.ok) { $('day-list').innerHTML = '<p class="form-error">' + esc(r.message) + '</p>'; return; }
      if (!S.date || S.date < S.weekStart || S.date > addDays(S.weekStart, 6)) {
        const free = r.days.find(function (d) { return d.count > 0; });
        S.date = (free || r.days[0] || { date: S.weekStart }).date;
      }
      $('day-list').innerHTML = r.days.map(function (d) {
        const on = d.date === S.date;
        const full = d.count === 0;
        return '<button type="button" class="bk-day' + (on ? ' is-selected' : '') + (full ? ' is-full' : '') + '" data-date="' + d.date + '" aria-pressed="' + on + '">' +
          '<span class="bk-day__thu">' + esc(d.thu) + '</span><strong>' + esc(d.ngay) + '</strong>' +
          '<span class="bk-day__count">' + (full ? 'Hết chỗ' : 'Còn ' + d.count + ' giờ') + '</span></button>';
      }).join('');
      $('day-prev').disabled = S.weekStart <= r.min;
      $('day-next').disabled = addDays(S.weekStart, 7) > r.max;
    });
  }

  $('day-list').addEventListener('click', function (e) {
    const b = e.target.closest('[data-date]');
    if (!b) return;
    S.date = b.dataset.date;
    S.slot = null;
    document.querySelectorAll('#day-list .bk-day').forEach(function (x) {
      const on = x === b;
      x.classList.toggle('is-selected', on);
      x.setAttribute('aria-pressed', String(on));
    });
    loadSlots();
  });

  $('day-prev').addEventListener('click', function () {
    S.weekStart = addDays(S.weekStart, -7);
    if (S.weekStart < D.minDate) S.weekStart = D.minDate;
    S.date = null; S.slot = null;
    reloadDaysAndSlots();
  });
  $('day-next').addEventListener('click', function () {
    S.weekStart = addDays(S.weekStart, 7);
    S.date = null; S.slot = null;
    reloadDaysAndSlots();
  });

  // ------------------------------------------------------------ màn 2: giờ
  const BUOI = [['sang', 'Sáng'], ['chieu', 'Chiều'], ['toi', 'Tối']];

  function slotButton(s, withDay) {
    const on = S.slot && S.slot.start === s.start;
    return '<button type="button" class="bk-slot' + (on ? ' is-selected' : '') + '" data-start="' + s.start + '" aria-pressed="' + !!on + '">' +
      (withDay ? '<small>' + esc(s.dayLabel) + '</small>' : '') + esc(s.label) + '</button>';
  }

  function loadSlots() {
    if (!S.date) return Promise.resolve();
    const seq = ++slotSeq;
    const q = slotParams();
    q.set('date', S.date);
    $('slot-area').setAttribute('aria-busy', 'true');
    return getJson(D.urls.slots + '?' + q.toString()).then(function (r) {
      if (seq !== slotSeq) return;
      $('slot-area').removeAttribute('aria-busy');
      renderSlots(r);
    });
  }

  function renderSlots(r) {
    S.slots = r.ok ? r.slots : [];
    const msg = r.ok ? r.message : r.message;
    if (S.pendingStart) {
      S.slot = S.slots.find(function (s) { return s.start === S.pendingStart; }) || null;
      S.pendingStart = null;
    } else if (S.slot && !S.slots.some(function (s) { return s.start === S.slot.start; })) {
      S.slot = null;
    }

    $('slot-area').innerHTML = S.slots.length === 0 ? '' : BUOI.map(function (b) {
      const list = S.slots.filter(function (s) { return s.buoi === b[0]; });
      if (list.length === 0) return '';
      return '<div class="bk-buoi"><p class="bk-buoi__title">' + b[1] + ' <span class="bk-note">(' + list.length + ' giờ)</span></p>' +
        '<div class="bk-slots" role="group" aria-label="Giờ buổi ' + b[1].toLowerCase() + '">' + list.map(function (s) { return slotButton(s, false); }).join('') + '</div></div>';
    }).join('');

    $('slot-message-text').textContent = msg || '';
    show($('slot-message'), !!msg);
    show($('to-noi-tiep'), !!(r.ok && r.chuyenNoiTiep));
    renderSuggestions(r.ok ? r.suggestions : []);
    renderPick();
  }

  function renderSuggestions(list) {
    show($('suggest-area'), list && list.length > 0);
    $('suggest-list').innerHTML = (list || []).map(function (s) { return slotButton(s, true); }).join('');
  }

  $('slot-area').addEventListener('click', function (e) {
    const b = e.target.closest('[data-start]');
    if (!b) return;
    S.slot = S.slots.find(function (s) { return s.start === b.dataset.start; }) || null;
    document.querySelectorAll('#slot-area .bk-slot').forEach(function (x) {
      const on = x === b;
      x.classList.toggle('is-selected', on);
      x.setAttribute('aria-pressed', String(on));
    });
    setHoldError(null);
    renderPick();
  });

  // Bấm một giờ gợi ý: chuyển sang ngày đó rồi chọn sẵn giờ
  $('suggest-list').addEventListener('click', function (e) {
    const b = e.target.closest('[data-start]');
    if (!b) return;
    const start = b.dataset.start;
    const date = start.slice(0, 10);
    S.pendingStart = start;
    S.date = date;
    while (date > addDays(S.weekStart, 6)) S.weekStart = addDays(S.weekStart, 7);
    while (date < S.weekStart) S.weekStart = addDays(S.weekStart, -7);
    if (S.weekStart < D.minDate) S.weekStart = D.minDate;
    reloadDaysAndSlots();
  });

  // Tóm tắt lựa chọn: ảnh groomer 32px, ngày giờ (trong thẻ Giá tạm tính và thanh dưới cùng)
  function renderPick() {
    const box = $('pick-summary');
    if (!S.slot || S.screen !== 2) {
      show(box, false);
      $('bb-avatars').innerHTML = '';
      $('bb-time').textContent = '';
      return;
    }
    const ids = [];
    S.slot.phanCong.forEach(function (pc) { if (ids.indexOf(pc.groomerId) < 0) ids.push(pc.groomerId); });
    const avatars = ids.map(function (id) {
      const g = groomerById(id);
      return '<img class="bk-avatar32" src="' + esc((g && g.photoUrl) || '/images/logo/logo-icon.png') + '" alt="Groomer ' + esc(g ? g.name : '') + '" loading="lazy" decoding="async" onerror="this.onerror=null;this.src=\'/images/logo/logo-icon.png\'" />';
    }).join('');
    const d = S.date.split('-');
    const when = d[2] + '/' + d[1] + ' · ' + S.slot.label + '–' + S.slot.end;
    const rows = S.slot.phanCong.map(function (pc) {
      const p = petById(pc.petId); const g = groomerById(pc.groomerId);
      return '<li><span class="bk-nowrap">' + esc(p ? p.name : '') + '</span>: ' + esc(pc.start) + '–' + esc(pc.end) + ' · ' + esc(g ? g.name : '') + '</li>';
    }).join('');
    box.innerHTML = '<div class="bk-pick__head"><span class="bk-pick__avatars">' + avatars + '</span><strong>' + esc(when) + '</strong></div>' +
      '<ul class="bk-pick__list">' + rows + '</ul>';
    show(box, true);
    $('bb-avatars').innerHTML = avatars;
    $('bb-time').textContent = when;
  }

  // ------------------------------------------------------------ giữ chỗ
  // Lỗi giữ chỗ hiện ở cả thẻ Giá tạm tính (máy tính) và thanh dưới cùng (điện thoại)
  function setHoldError(msg) {
    ['hold-error', 'bb-error'].forEach(function (id) { const el = $(id); el.textContent = msg || ''; el.hidden = !msg; });
  }

  function hold() {
    if (!S.slot) {
      setHoldError('Bạn chưa chọn giờ.');
      $('slot-title').scrollIntoView({ block: 'center', behavior: 'smooth' });
      return;
    }
    setHoldError(null);
    $('f-cach').value = String(S.cach);
    $('f-groomer').value = String(S.cach === 2 ? S.groomerId : 0);
    $('f-start').value = S.slot.start;
    $('f-chon').innerHTML = '';
    chonParams().getAll('chon').forEach(function (v) {
      const i = document.createElement('input');
      i.type = 'hidden'; i.name = 'Chon'; i.value = v;
      $('f-chon').appendChild(i);
    });

    const form = $('hold-form');
    const btns = [$('hold-btn'), $('bb-hold')];
    btns.forEach(function (b) { b.disabled = true; b.setAttribute('aria-busy', 'true'); });
    fetch(form.action, {
      method: 'POST', body: new FormData(form), credentials: 'same-origin',
      headers: { 'X-Requested-With': 'fetch', Accept: 'application/json' }
    })
      .then(function (r) { return r.json(); })
      .then(function (r) {
        if (r.ok) { window.location.href = r.redirect; return; }
        btns.forEach(function (b) { b.disabled = false; b.removeAttribute('aria-busy'); });
        // Người khác vừa giữ giờ này: báo lỗi, tải lại giờ trống và hiện gợi ý
        setHoldError(r.message || 'Không giữ được chỗ. Vui lòng chọn giờ khác.');
        S.slot = null;
        loadDays().then(loadSlots).then(function () {
          $('slot-message-text').textContent = r.message || '';
          show($('slot-message'), !!r.message);
          if (r.suggestions && r.suggestions.length) renderSuggestions(r.suggestions);
        });
      })
      .catch(function () {
        btns.forEach(function (b) { b.disabled = false; b.removeAttribute('aria-busy'); });
        setHoldError('Mất kết nối. Vui lòng thử lại.');
      });
  }
  $('hold-btn').addEventListener('click', hold);
  $('bb-hold').addEventListener('click', hold);

  // ------------------------------------------------------------ thêm nhanh bé
  const qa = $('quick-add');
  function qaShow(on) {
    show(qa, on);
    $('qa-open').setAttribute('aria-expanded', String(on));
    if (on) $('qa-name').focus();
  }
  $('qa-open').addEventListener('click', function () { qaShow(qa.hidden); });
  $('qa-cancel').addEventListener('click', function () { qaShow(false); $('qa-open').focus(); });

  function qaFieldError(id, msg) {
    const el = $(id + '-err');
    const input = $(id);
    el.textContent = msg || '';
    el.hidden = !msg;
    if (msg) input.setAttribute('aria-invalid', 'true'); else input.removeAttribute('aria-invalid');
  }

  // Giống: gợi ý theo loài bằng datalist; "Giống khác / giống lai" thì hiện ô Nhóm lông
  const KHAC = 'Giống khác / giống lai';
  const qaBreeds = JSON.parse($('qa-breed-data').textContent);
  const qaLoai = function () { return document.querySelector('input[name=qa-species]:checked').value; };
  function qaCapNhatGiong() {
    const dl = $('qa-breed-list');
    dl.textContent = '';
    qaBreeds.filter(function (b) { return String(b.l) === qaLoai(); }).concat([{ n: KHAC }]).forEach(function (b) {
      const o = document.createElement('option');
      o.value = b.n;
      dl.appendChild(o);
    });
    const khac = $('qa-breed').value.trim() === KHAC;
    $('qa-group-wrap').hidden = !khac;
    Array.prototype.forEach.call($('qa-group').options, function (o) {
      if (!o.value) return;
      o.hidden = o.disabled = o.dataset.loai !== qaLoai();
      if (o.disabled && o.selected) $('qa-group').value = '';
    });
  }
  $('qa-breed').addEventListener('input', qaCapNhatGiong);
  document.querySelectorAll('input[name=qa-species]').forEach(function (r) { r.addEventListener('change', qaCapNhatGiong); });
  qaCapNhatGiong();

  $('qa-save').addEventListener('click', function () {
    const name = $('qa-name').value.trim();
    const weight = $('qa-weight').value;
    qaFieldError('qa-name', name ? '' : 'Vui lòng nhập tên bé.');
    const w = parseFloat(weight);
    qaFieldError('qa-weight', w >= 1 && w <= 70 ? '' : 'Cân nặng phải từ 1 kg đến 70 kg.');
    // Giống nếu có phải nằm trong danh sách; Giống khác thì phải chọn nhóm lông
    const giong = $('qa-breed').value.trim();
    const hopLe = !giong || giong === KHAC || qaBreeds.some(function (b) { return String(b.l) === qaLoai() && b.n.toLowerCase() === giong.toLowerCase(); });
    qaFieldError('qa-breed', hopLe ? '' : 'Chọn giống trong danh sách.');
    const thieuNhom = giong === KHAC && !$('qa-group').value;
    qaFieldError('qa-group', thieuNhom ? 'Chọn nhóm lông.' : '');
    if (!hopLe || thieuNhom) return;
    if (!name || !(w >= 1 && w <= 70)) return;

    const fd = new FormData();
    fd.append('Name', name);
    fd.append('Species', document.querySelector('input[name=qa-species]:checked').value);
    fd.append('WeightKg', String(w));
    fd.append('Coat', document.querySelector('input[name=qa-coat]:checked').value);
    if (giong) fd.append('Breed', giong);
    if (giong === KHAC) fd.append('Group', $('qa-group').value);
    fd.append('__RequestVerificationToken', document.querySelector('#hold-form input[name=__RequestVerificationToken]').value);

    const save = $('qa-save');
    save.disabled = true;
    fetch(qa.dataset.url, { method: 'POST', body: fd, credentials: 'same-origin', headers: { 'X-Requested-With': 'fetch' } })
      .then(function (r) { return r.json(); })
      .then(function (r) {
        save.disabled = false;
        const err = $('qa-error');
        if (!r.ok) { err.textContent = r.message || 'Không lưu được hồ sơ bé.'; err.hidden = false; return; }
        err.hidden = true;
        D.pets.push(r.pet);
        $('qa-name').value = '';
        qaShow(false);
        if (S.pets.length < D.maxPets) togglePet(r.pet.id, true); else renderPets();
      })
      .catch(function () {
        save.disabled = false;
        $('qa-error').textContent = 'Mất kết nối. Vui lòng thử lại.';
        $('qa-error').hidden = false;
      });
  });

  // ------------------------------------------------------------ khởi tạo theo lựa chọn điền sẵn
  const pf = D.prefill || {};
  (pf.chon || []).forEach(function (c) {
    if (!petById(c.petId) || S.pets.length >= D.maxPets) return;
    S.pets.push({ petId: c.petId, serviceIds: (c.serviceIds || []).filter(function (id) { return !!svcById(id); }), groomerId: c.groomerId || 0 });
  });
  S.cach = pf.cachXep === 1 && S.pets.length >= 2 ? 1 : 2;
  S.groomerId = pf.groomerId || 0;
  if (pf.ngay) {
    S.date = pf.ngay;
    while (S.date > addDays(S.weekStart, 6)) S.weekStart = addDays(S.weekStart, 7);
    if (pf.gio) S.pendingStart = pf.ngay + 'T' + pf.gio; // chọn sẵn mốc khi tải xong giờ trống
  }
  // Khách chỉ có một bé và đến từ trang có dịch vụ chọn sẵn: chọn luôn bé đó
  if (S.pets.length === 0 && D.pets.length === 1 && S.dichVuCho.length > 0 && !pf.themNhanh) {
    S.pets.push({ petId: D.pets[0].id, serviceIds: S.dichVuCho.splice(0), groomerId: 0 });
  }

  renderPets();
  renderServices();
  if (pf.themNhanh) qaShow(true);
  loadGia().then(function () {
    if (pf.manHai && S.pets.length > 0 && !man1Error()) goScreen(2, false);
  });
})();
