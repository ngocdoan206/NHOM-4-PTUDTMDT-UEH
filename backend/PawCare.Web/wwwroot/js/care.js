// Ô Giống (trang Lộ trình chăm sóc và Hồ sơ bé): gõ để tìm (không phân biệt dấu, hoa thường), dùng được bằng bàn phím.
// Không có JavaScript thì ô vẫn là ô nhập chữ thường; máy chủ tự khớp tên giống.
(function () {
  'use strict';
  var input = document.getElementById('Breed');
  var list = document.getElementById('breed-list');
  var species = document.getElementById('Species');
  var radios = document.querySelectorAll('input[type="radio"][name="Species"]');
  var data = document.getElementById('breed-data');
  if (!input || !list || (!species && !radios.length) || !data) return;

  // Loài đang chọn: ô radio (trang Lộ trình) hoặc ô #Species (Hồ sơ bé)
  function loai() {
    var r = document.querySelector('input[type="radio"][name="Species"]:checked');
    return r ? r.value : species.value;
  }

  var breeds = JSON.parse(data.textContent);
  var KHAC = input.dataset.khac === '1';   // Trang Lộ trình: mục cuối là "Giống khác / giống lai"
  var KHONG_RO = KHAC ? 'Giống khác / giống lai' : 'Không rõ giống';
  var active = -1;

  function chuan(s) {
    return (s || '').toLowerCase().replace(/đ/g, 'd').normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/\s+/g, ' ').trim();
  }

  input.setAttribute('role', 'combobox');
  input.setAttribute('aria-autocomplete', 'list');
  input.setAttribute('aria-controls', 'breed-list');
  input.setAttribute('aria-expanded', 'false');

  function dong() {
    list.hidden = true;
    active = -1;
    input.setAttribute('aria-expanded', 'false');
    input.removeAttribute('aria-activedescendant');
  }

  function themMuc(giaTri, ten, phu) {
    var li = document.createElement('li');
    li.id = 'breed-opt-' + list.children.length;
    li.setAttribute('role', 'option');
    li.setAttribute('aria-selected', 'false');
    li.dataset.value = giaTri;
    li.appendChild(document.createTextNode(ten));
    if (phu) {
      var span = document.createElement('span');
      span.textContent = ' · ' + phu;
      li.appendChild(span);
    }
    list.appendChild(li);
  }

  // Lọc theo loài đang chọn; dòng cuối luôn là "Không rõ giống → tính theo lông"
  function mo(locTheoChu) {
    var key = locTheoChu ? chuan(input.value) : '';
    if (key === chuan(KHONG_RO)) key = '';
    list.textContent = '';
    breeds.forEach(function (b) {
      if (String(b.l) !== loai()) return;
      if (key && ![b.n].concat(b.a).some(function (t) { return chuan(t).indexOf(key) >= 0; })) return;
      themMuc(b.n, b.n, b.g);
    });
    themMuc(KHONG_RO, KHAC ? KHONG_RO : KHONG_RO + ' → tính theo lông');
    list.hidden = false;
    input.setAttribute('aria-expanded', 'true');
    // Đang gõ mà có giống khớp thì chọn sẵn để Enter lấy được ngay; không khớp thì giữ nguyên chữ khách gõ
    danhDau(key && list.children.length > 1 ? 0 : -1);
  }

  function danhDau(i) {
    var muc = list.children;
    for (var j = 0; j < muc.length; j++) muc[j].setAttribute('aria-selected', String(j === i));
    active = i;
    if (i < 0) { input.removeAttribute('aria-activedescendant'); return; }
    input.setAttribute('aria-activedescendant', muc[i].id);
    muc[i].scrollIntoView({ block: 'nearest' });
  }

  function chon(li) {
    input.value = li.dataset.value;
    dong();
    input.dispatchEvent(new Event('change'));
  }

  input.addEventListener('input', function () { mo(true); });
  input.addEventListener('click', function () { if (list.hidden) mo(false); });
  input.addEventListener('keydown', function (e) {
    if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
      e.preventDefault();
      if (list.hidden) { mo(false); }
      var n = list.children.length;
      danhDau(e.key === 'ArrowDown' ? (active + 1) % n : (active <= 0 ? n - 1 : active - 1));
    } else if (e.key === 'Enter') {
      if (!list.hidden && active >= 0) { e.preventDefault(); chon(list.children[active]); }
    } else if (e.key === 'Escape') {
      if (!list.hidden) { e.preventDefault(); dong(); }
    } else if (e.key === 'Tab') {
      dong();
    }
  });
  // mousedown để ô nhập không mất focus trước khi chọn
  list.addEventListener('mousedown', function (e) {
    e.preventDefault();
    var li = e.target.closest('li');
    if (li) chon(li);
  });
  input.addEventListener('blur', dong);
  // Đổi loài: bỏ giống của loài kia; chữ khách tự gõ (ngoài danh sách) thì giữ
  function doiLoai() {
    var key = chuan(input.value);
    var trung = breeds.filter(function (b) { return [b.n].concat(b.a).some(function (t) { return chuan(t) === key; }); });
    if (trung.length && !trung.some(function (b) { return String(b.l) === loai(); })) input.value = '';
    dong();
  }
  if (species) species.addEventListener('change', doiLoai);
  radios.forEach(function (r) { r.addEventListener('change', doiLoai); });
})();

// Biểu mẫu Lộ trình: giống bắt buộc chọn trong danh sách, "Giống khác" thì hiện ô Nhóm lông, báo lỗi từng ô.
// Máy chủ vẫn kiểm tra lại toàn bộ; đoạn này chỉ giúp khách sửa nhanh.
(function () {
  'use strict';
  var form = document.querySelector('form.lt-form');
  var input = document.getElementById('Breed');
  var data = document.getElementById('breed-data');
  var nhom = document.getElementById('Group');
  var khungNhom = document.getElementById('lt-nhom');
  var kg = document.getElementById('WeightText');
  if (!form || !input || !data || !nhom) return;
  var breeds = JSON.parse(data.textContent);
  var KHAC = 'giong khac / giong lai';
  function chuan(s) {
    return (s || '').toLowerCase().replace(/đ/g, 'd').normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/\s+/g, ' ').trim();
  }
  function loai() { return document.querySelector('input[name="Species"]:checked').value; }
  function laKhac() { return chuan(input.value) === KHAC; }

  // Chỉ hiện các nhóm đúng loài (mỗi <option> có data-loai)
  function capNhatNhom() {
    khungNhom.hidden = !laKhac();
    Array.prototype.forEach.call(nhom.options, function (o) {
      if (!o.value) return;
      o.hidden = o.disabled = o.dataset.loai !== loai();
      if (o.disabled && o.selected) nhom.value = '';
    });
  }
  function loi(id, text) {
    var p = document.getElementById(id);
    p.textContent = text || '';
    p.hidden = !text;
    var o = document.getElementById(id.replace('-err', ''));
    if (o) o.setAttribute('aria-invalid', text ? 'true' : 'false');
  }
  function hopLe() {
    var key = chuan(input.value);
    if (!key) return 'Chọn giống để xem lộ trình.';
    if (key === KHAC) return '';
    var ok = breeds.some(function (b) {
      return String(b.l) === loai() && [b.n].concat(b.a).some(function (t) { return chuan(t) === key; });
    });
    return ok ? '' : 'Chọn giống trong danh sách.';
  }
  input.addEventListener('change', function () { capNhatNhom(); loi('Breed-err', ''); });
  document.querySelectorAll('input[name="Species"]').forEach(function (r) { r.addEventListener('change', capNhatNhom); });
  capNhatNhom();

  form.addEventListener('submit', function (e) {
    var sai = false;
    var l = hopLe();
    loi('Breed-err', l); if (l) sai = true;
    var g = laKhac() && !nhom.value ? 'Chọn nhóm lông.' : '';
    loi('Group-err', g); if (g) sai = true;
    var n = parseFloat((kg.value || '').replace(',', '.'));
    var k = isNaN(n) || n < 1 || n > 70 ? 'Nhập cân nặng từ 1 đến 70 kg.' : '';
    loi('WeightText-err', k); if (k) sai = true;
    if (sai) {
      e.preventDefault();
      var dau = form.querySelector('[aria-invalid="true"]');
      if (dau) dau.focus();
    }
  });
})();
