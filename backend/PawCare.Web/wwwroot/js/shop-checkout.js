// Thanh toán một trang (Bước 5): đổi cách nhận hàng thì ẩn/hiện địa chỉ và các cách thanh toán phù hợp,
// đổi cách nhận, khu vực hoặc mã giảm giá thì hỏi máy chủ phí giao, giảm giá và tổng tiền (trang không tự tính giá).
(function () {
  'use strict';

  var form = document.getElementById('co-form');
  if (!form) return;

  var feeUrl = form.getAttribute('data-fee-url') || '/Checkout/Fee';
  var deliveryBox = document.getElementById('co-delivery');
  var pickupBox = document.getElementById('co-pickup');
  var zone = document.getElementById('zone');
  var voucher = document.getElementById('voucher');
  var msg = document.getElementById('voucher-msg');
  var phone = form.querySelector('input[name="Form.ReceiverPhone"]');
  var phoneMsg = form.querySelector('[data-valmsg-for="Form.ReceiverPhone"]');
  var money = function (n) { return Number(n).toLocaleString('vi-VN') + ' ₫'; };

  function method() {
    var checked = form.querySelector('input[name="Form.FulfillmentMethod"]:checked');
    return checked ? checked.value : 'GiaoTanNoi';
  }

  // ---------- Cách nhận hàng ----------
  function applyMethod() {
    var m = method();
    var isPickup = m === 'LayTaiTiem';

    // Ô bị ẩn thì tắt luôn để không gửi lên và không bị kiểm tra bắt buộc
    deliveryBox.hidden = isPickup;
    pickupBox.hidden = !isPickup;
    deliveryBox.querySelectorAll('input, select').forEach(function (el) { el.disabled = isPickup; });

    // Chỉ hiện các cách thanh toán dùng được với cách nhận hàng này; đang chọn cách không hợp lệ thì chọn cách đầu tiên còn lại
    var first = null;
    var hasChecked = false;
    form.querySelectorAll('[data-methods]').forEach(function (opt) {
      var ok = opt.getAttribute('data-methods').split(' ').indexOf(m) >= 0;
      var input = opt.querySelector('input');
      opt.hidden = !ok;
      input.disabled = !ok;
      if (!ok) { input.checked = false; return; }
      if (!first) first = input;
      if (input.checked) hasChecked = true;
    });
    if (!hasChecked && first) first.checked = true;
  }

  // ---------- Phí giao, giảm giá, tổng tiền ----------
  var seq = 0;
  function refresh() {
    var mine = ++seq;
    var url = feeUrl
      + '?zoneId=' + encodeURIComponent(zone && !zone.disabled ? zone.value : '0')
      + '&voucherCode=' + encodeURIComponent(voucher.value.trim())
      + '&method=' + encodeURIComponent(method());

    fetch(url, { credentials: 'same-origin', cache: 'no-store' }).then(function (res) {
      if (!res.ok) throw new Error('http');
      return res.json();
    }).then(function (q) {
      if (mine !== seq) return; // đã có yêu cầu mới hơn
      // Phí giao: nhận tại tiệm thì ẩn dòng; được miễn phí thì gạch giá gốc (nếu đã chọn khu vực)
      var pickup = method() === 'LayTaiTiem';
      var mien = !pickup && q.fee === 0 && q.feeGoc > 0;
      document.getElementById('fee-row').hidden = pickup;
      document.getElementById('fee-goc').hidden = !mien;
      document.getElementById('fee-goc').textContent = money(q.feeGoc);
      var phi = document.getElementById('fee');
      phi.textContent = mien || (!pickup && q.feeGoc === 0 && phi.classList.contains('phi-mien')) ? 'Miễn phí' : money(q.fee);
      document.getElementById('discount').textContent = (q.discount > 0 ? '−' : '') + money(q.discount);
      document.getElementById('total').textContent = money(q.total);
      if (window.PawShop) window.PawShop.capNhatDiem(q.diem);
      msg.textContent = q.voucherMessage || '';
      msg.className = 'small mt-1 ' + (q.voucherOk ? 'text-success' : 'text-danger');
      markApplied(q.voucherOk ? voucher.value.trim().toUpperCase() : '');
    }).catch(function () { /* giữ số cũ, lần đặt hàng máy chủ vẫn tính lại */ });
  }

  // ---------- Danh sách "Chọn mã" (Views/Shared/_ChonMa) ----------
  // Đánh dấu "Đang dùng" theo mã máy chủ vừa chấp nhận
  function markApplied(code) {
    document.querySelectorAll('#chon-ma [data-ma]').forEach(function (item) {
      var on = item.getAttribute('data-ma') === code;
      var apply = item.querySelector('[data-ap-ma]');
      var used = item.querySelector('[data-dang-dung]');
      if (apply) apply.hidden = on;
      if (used) used.hidden = !on;
    });
  }

  var dialog = document.getElementById('chon-ma');
  if (dialog) dialog.addEventListener('click', function (e) {
    var apply = e.target.closest('[data-ap-ma]');
    var remove = e.target.closest('[data-bo-ma]');
    if (!apply && !remove) return;
    voucher.value = apply ? apply.closest('[data-ma]').getAttribute('data-ma') : '';
    if (remove) markApplied('');
    dialog.close();
    refresh();
  });

  form.querySelectorAll('input[name="Form.FulfillmentMethod"]').forEach(function (radio) {
    radio.addEventListener('change', function () { applyMethod(); refresh(); });
  });
  if (zone) zone.addEventListener('change', refresh);
  document.getElementById('apply-voucher').addEventListener('click', refresh);
  // Nhấn Enter trong ô mã thì áp mã chứ không gửi form đặt hàng
  voucher.addEventListener('keydown', function (e) { if (e.key === 'Enter') { e.preventDefault(); refresh(); } });

  // ---------- Số điện thoại: báo lỗi ngay dưới ô, cùng quy tắc với máy chủ (Helpers/PhoneHelper) ----------
  var PHONE_ERROR = 'Số di động Việt Nam gồm 10 số, bắt đầu bằng 03, 05, 07, 08 hoặc 09. Bạn có thể gõ dạng 0912… hoặc +84 912…';

  function normalizePhone(v) {
    var s = (v || '').trim().replace(/[\s.\-()]/g, '');
    if (s.indexOf('+84') === 0) s = '0' + s.slice(3);
    else if (s.indexOf('84') === 0 && s.length === 11) s = '0' + s.slice(2);
    return s;
  }

  function phoneInvalid() {
    var v = phone.value.trim();
    return v !== '' && !/^0(3|5|7|8|9)\d{8}$/.test(normalizePhone(v));
  }

  function showPhoneError(show) {
    if (!phoneMsg) return;
    phoneMsg.textContent = show ? PHONE_ERROR : '';
    phoneMsg.classList.toggle('field-validation-error', show);
    phoneMsg.classList.toggle('field-validation-valid', !show);
  }

  if (phone) {
    phone.addEventListener('blur', function () { showPhoneError(phoneInvalid()); });
    phone.addEventListener('input', function () { if (!phoneInvalid()) showPhoneError(false); });
    form.addEventListener('submit', function (e) {
      if (phoneInvalid()) {
        e.preventDefault();
        showPhoneError(true);
        phone.focus();
      }
    });
  }

  applyMethod();
})();
