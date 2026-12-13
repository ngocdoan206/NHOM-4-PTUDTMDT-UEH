// Trải nghiệm mua hàng (Bước 5): thêm vào giỏ không tải lại trang, toast, đồng hồ flash sale, hộp đăng nhập nổi.
// Không có JavaScript thì các form vẫn gửi bình thường như trước.
(function () {
  'use strict';

  function meta(name) {
    var el = document.querySelector('meta[name="' + name + '"]');
    return el ? el.getAttribute('content') : '';
  }

  // ---------- Toast ----------
  var TOAST_MS = 3000;
  function toastBox() {
    var box = document.getElementById('pc-toasts');
    if (!box) {
      box = document.createElement('div');
      box.id = 'pc-toasts';
      box.className = 'pc-toasts';
      box.setAttribute('role', 'status');
      box.setAttribute('aria-live', 'polite');
      document.body.appendChild(box);
    }
    return box;
  }

  // opts: { error: bool, href: string, linkText: string }
  function showToast(text, opts) {
    opts = opts || {};
    var el = document.createElement('div');
    el.className = 'pc-toast' + (opts.error ? ' is-error' : '');
    var span = document.createElement('span');
    span.className = 'pc-toast-text';
    span.textContent = text;
    el.appendChild(span);
    if (opts.href) {
      var a = document.createElement('a');
      a.href = opts.href;
      a.textContent = opts.linkText || 'Xem';
      el.appendChild(a);
    }
    toastBox().appendChild(el);
    requestAnimationFrame(function () { el.classList.add('is-shown'); });
    setTimeout(function () {
      el.classList.remove('is-shown');
      setTimeout(function () { el.remove(); }, 250);
    }, TOAST_MS);
  }

  function setCartCount(n) {
    var badge = document.getElementById('cart-count');
    if (badge && typeof n === 'number') badge.textContent = String(n);
  }

  // ---------- Thêm vào giỏ ----------
  // Trả về Promise: { kind: 'ok' | 'fail' | 'login', data }
  function postAdd(formData) {
    var url = meta('pc-add-url') || '/Cart/Add';
    return fetch(url, {
      method: 'POST',
      body: formData,
      credentials: 'same-origin',
      redirect: 'manual', // chưa đăng nhập thì máy chủ chuyển sang trang đăng nhập: coi là cần đăng nhập
      headers: { 'X-Requested-With': 'fetch', 'Accept': 'application/json' }
    }).then(function (res) {
      if (res.type === 'opaqueredirect' || res.status === 401 || res.status === 403) return { kind: 'login' };
      if (!res.ok) return { kind: 'fail', data: { message: 'Không thêm được vào giỏ. Vui lòng tải lại trang và thử lại.' } };
      return res.json().then(function (data) { return { kind: data.ok ? 'ok' : 'fail', data: data }; });
    });
  }

  function reportAdd(result) {
    if (result.kind === 'ok') {
      setCartCount(result.data.count);
      showToast(result.data.message, { href: meta('pc-cart-url') || '/Cart', linkText: 'Xem giỏ' });
    } else if (result.kind === 'fail') {
      showToast(result.data.message, { error: true });
    }
  }

  document.addEventListener('submit', function (e) {
    var form = e.target;
    if (!form.matches || !form.matches('form[data-add-to-cart]') || !window.fetch) return;
    e.preventDefault();

    var btn = form.querySelector('button[type="submit"]');
    if (btn && btn.disabled) return;
    if (btn) { btn.disabled = true; btn.classList.add('is-busy'); }
    var data = new FormData(form);

    postAdd(data).then(function (result) {
      if (result.kind === 'login') {
        openLogin({ productId: data.get('productId'), quantity: data.get('quantity') || '1' });
      } else {
        reportAdd(result);
      }
    }).catch(function () {
      showToast('Không kết nối được máy chủ. Vui lòng thử lại.', { error: true });
    }).then(function () {
      if (btn) { btn.disabled = false; btn.classList.remove('is-busy'); }
    });
  });

  // ---------- Hộp đăng nhập nổi ----------
  var dlg = document.getElementById('pc-login');
  var pendingAdd = null;

  function openLogin(pending) {
    pendingAdd = pending || null;
    if (!dlg || typeof dlg.showModal !== 'function') {
      // Trình duyệt cũ hoặc thiếu hộp thoại: về trang đăng nhập đầy đủ
      window.location.href = meta('pc-login-page') || '/Identity/Account/Login';
      return;
    }
    var err = dlg.querySelector('[data-login-error]');
    if (err) err.textContent = '';
    if (!dlg.open) dlg.showModal();
    var email = dlg.querySelector('input[name="email"]');
    if (email) email.focus();
  }

  if (dlg) {
    var loginForm = dlg.querySelector('form');
    var loginErr = dlg.querySelector('[data-login-error]');
    var loginBtn = dlg.querySelector('[data-login-submit]');

    dlg.querySelectorAll('[data-login-close]').forEach(function (b) {
      b.addEventListener('click', function () { dlg.close(); });
    });

    // Bấm ra ngoài khung thì đóng
    dlg.addEventListener('click', function (e) { if (e.target === dlg) dlg.close(); });

    // Mở hộp từ các liên kết có data-open-login (ví dụ "Đã có tài khoản? Đăng nhập" ở trang Thanh toán)
    document.addEventListener('click', function (e) {
      var opener = e.target.closest && e.target.closest('[data-open-login]');
      if (!opener) return;
      e.preventDefault();
      openLogin(null);
    });

    loginForm.addEventListener('submit', function (e) {
      e.preventDefault();
      loginErr.textContent = '';
      loginBtn.disabled = true;
      fetch(loginForm.action, {
        method: 'POST',
        body: new FormData(loginForm),
        credentials: 'same-origin',
        headers: { 'X-Requested-With': 'fetch', 'Accept': 'application/json' }
      }).then(function (res) {
        if (!res.ok) throw new Error('http');
        return res.json();
      }).then(function (data) {
        if (!data.ok) { loginErr.textContent = data.message || 'Không đăng nhập được.'; return; }
        // Tải lại trang để header và mã chống giả mạo form theo tài khoản mới; lượt thêm giỏ đang chờ sẽ chạy lại sau khi tải
        if (pendingAdd) {
          try { sessionStorage.setItem('pc-after-login', JSON.stringify(pendingAdd)); } catch (x) { /* bỏ qua */ }
        }
        window.location.reload();
      }).catch(function () {
        loginErr.textContent = 'Không kết nối được máy chủ. Vui lòng thử lại.';
      }).then(function () {
        loginBtn.disabled = false;
      });
    });
  }

  // Sau khi đăng nhập bằng hộp nổi: thêm món khách đã bấm trước đó
  (function resumeAfterLogin() {
    var raw = null;
    try { raw = sessionStorage.getItem('pc-after-login'); } catch (x) { return; }
    if (!raw) return;
    try { sessionStorage.removeItem('pc-after-login'); } catch (x) { /* bỏ qua */ }
    if (!document.getElementById('cart-count')) return; // vẫn chưa đăng nhập
    var item;
    try { item = JSON.parse(raw); } catch (x) { return; }
    var fd = new FormData();
    fd.append('productId', item.productId);
    fd.append('quantity', item.quantity || '1');
    fd.append('__RequestVerificationToken', meta('pc-csrf'));
    postAdd(fd).then(reportAdd).catch(function () {
      showToast('Không thêm được vào giỏ. Vui lòng thử lại.', { error: true });
    });
  })();

  // ---------- Đồng hồ đếm ngược flash sale ----------
  // Phần tử có data-pc-end="2026-12-12T22:00:00+07:00" và con [data-pc-clock]; hết giờ thì ghi "Đã kết thúc".
  // Giá về giá gốc khi tải lại trang (máy chủ tính lại theo thời điểm hiện tại).
  var pad = function (n) { return n < 10 ? '0' + n : String(n); };
  var timer = null;

  function tick() {
    var nodes = document.querySelectorAll('[data-pc-end]');
    if (nodes.length === 0) { clearInterval(timer); timer = null; return; }
    var now = Date.now();
    nodes.forEach(function (el) {
      var left = Math.floor((Date.parse(el.getAttribute('data-pc-end')) - now) / 1000);
      var clock = el.querySelector('[data-pc-clock]');
      if (!(left > 0)) {
        el.classList.add('is-ended');
        el.removeAttribute('data-pc-end');
        el.textContent = 'Đã kết thúc';
        return;
      }
      if (!clock) return;
      var d = Math.floor(left / 86400);
      var h = Math.floor(left % 86400 / 3600);
      var m = Math.floor(left % 3600 / 60);
      var s = left % 60;
      clock.textContent = (d > 0 ? d + ' ngày ' : '') + pad(h) + ':' + pad(m) + ':' + pad(s);
    });
  }

  // Gọi lại sau khi nội dung trang được thay (bộ lọc tự động): bắt đầu chạy đồng hồ cho các thẻ mới
  function refresh() {
    if (!document.querySelector('[data-pc-end]')) return;
    tick();
    if (!timer) timer = setInterval(tick, 1000);
  }

  refresh();

  // Cho các script khác (bộ lọc, giỏ hàng) dùng lại
  window.PawShop = { showToast: showToast, setCartCount: setCartCount, openLogin: openLogin, tick: tick, refresh: refresh };
})();
