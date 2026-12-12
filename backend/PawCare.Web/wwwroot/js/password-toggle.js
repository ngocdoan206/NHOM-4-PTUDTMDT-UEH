// Ô mật khẩu: nút con mắt hiện/ẩn mật khẩu và (ở trang Đăng ký) 3 dòng kiểm tra cập nhật khi gõ.
// Nút là <button type="button"> nên dùng được bằng chuột và bàn phím (Tab rồi Enter/Space).
(function () {
  'use strict';

  // Nút con mắt: <button data-pw-toggle aria-controls="id-ô-mật-khẩu">
  document.querySelectorAll('[data-pw-toggle]').forEach(function (btn) {
    var input = document.getElementById(btn.getAttribute('aria-controls'));
    if (!input) return;

    btn.addEventListener('click', function () {
      var dangHien = input.type === 'text';
      input.type = dangHien ? 'password' : 'text';
      btn.setAttribute('aria-label', dangHien ? 'Hiện mật khẩu' : 'Ẩn mật khẩu');
      btn.setAttribute('aria-pressed', dangHien ? 'false' : 'true');
      btn.classList.toggle('is-on', !dangHien);
    });
  });

  // 3 dòng kiểm tra: <ul data-pw-rules="id-ô-mật-khẩu"><li data-rule="len|letter|digit">
  var kiemTra = {
    len: function (v) { return v.length >= 8; },
    letter: function (v) { return /\p{L}/u.test(v); },
    digit: function (v) { return /\d/.test(v); }
  };

  document.querySelectorAll('[data-pw-rules]').forEach(function (list) {
    var input = document.getElementById(list.getAttribute('data-pw-rules'));
    if (!input) return;
    var items = list.querySelectorAll('[data-rule]');

    function capNhat() {
      items.forEach(function (li) {
        var fn = kiemTra[li.getAttribute('data-rule')];
        var dat = fn ? fn(input.value) : false;
        li.classList.toggle('is-ok', dat);
        var dau = li.querySelector('.pw-rule-mark');
        if (dau) dau.textContent = dat ? '✓' : '•';
        var trangThai = li.querySelector('.visually-hidden');
        if (trangThai) trangThai.textContent = dat ? ' (đã đạt)' : ' (chưa đạt)';
      });
    }

    input.addEventListener('input', capNhat);
    capNhat();
  });
})();
