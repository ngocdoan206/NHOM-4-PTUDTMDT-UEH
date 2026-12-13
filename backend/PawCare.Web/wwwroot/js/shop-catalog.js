// Bộ lọc trang Sản phẩm (Bước 5): tick ô nào là lọc ngay, không cần nút "Áp dụng bộ lọc".
// Gửi fetch lấy phần lọc + danh sách, thay nội dung, cập nhật địa chỉ bằng history.replaceState
// (tải lại hoặc gửi link vẫn ra đúng kết quả). Dưới 992px bộ lọc là ngăn kéo trượt từ trái.
// Không có JavaScript thì form lọc vẫn gửi bình thường bằng nút "Áp dụng bộ lọc" trong noscript.
(function () {
  'use strict';

  var root = document.querySelector('[data-catalog-root]');
  if (!root || !window.fetch || !window.URLSearchParams) return;

  var controller = null; // yêu cầu đang chạy, bị hủy khi khách tick tiếp
  var debounceTimer = null;

  function filterForm() { return root.querySelector('#catalog-filter-form'); }

  // Địa chỉ ứng với các ô đang chọn; bỏ giá trị trống và kiểu sắp xếp mặc định cho gọn
  function currentUrl() {
    var form = filterForm();
    var params = new URLSearchParams();
    new FormData(form).forEach(function (value, key) {
      if (typeof value === 'string' && value !== '') params.append(key, value);
    });
    if (params.get('Sort') === 'name-asc') params.delete('Sort');
    var qs = params.toString();
    return form.getAttribute('action') + (qs ? '?' + qs : '');
  }

  // Nhớ ô đang được focus để trả focus sau khi thay nội dung (người dùng bàn phím tick tiếp được)
  function focusInfo() {
    var el = document.activeElement;
    if (!el || !root.contains(el) || !el.name) return null;
    return { name: el.name, value: el.value, id: el.id };
  }

  function restoreFocus(info) {
    if (!info) return;
    var el = info.id ? document.getElementById(info.id) : null;
    if (!el) {
      var all = root.querySelectorAll('[name="' + info.name + '"]');
      for (var i = 0; i < all.length; i++) {
        if (all[i].value === info.value) { el = all[i]; break; }
      }
    }
    if (el) el.focus({ preventScroll: true });
  }

  function load(url) {
    if (controller) controller.abort();
    var mine = controller = new AbortController();
    var info = focusInfo();
    root.classList.add('is-loading');

    fetch(url, {
      credentials: 'same-origin',
      cache: 'no-store',
      signal: mine.signal,
      headers: { 'X-Requested-With': 'fetch' }
    }).then(function (res) {
      if (!res.ok) throw new Error('http');
      return res.text();
    }).then(function (html) {
      root.innerHTML = html;
      var dau = root.querySelector('[data-hero-title]');
      var h1 = document.querySelector('.page-hero__title');
      var tranh = document.querySelector('.page-hero__art');
      if (dau && h1) h1.textContent = dau.getAttribute('data-hero-title');
      if (dau && tranh) tranh.src = dau.getAttribute('data-hero-art');
      history.replaceState(null, '', url);
      restoreFocus(info);
      if (window.PawShop && window.PawShop.refresh) window.PawShop.refresh();
    }).catch(function (err) {
      if (err && err.name === 'AbortError') return;
      window.location.href = url; // lỗi mạng hoặc máy chủ: về cách tải trang thường
    }).then(function () {
      if (controller === mine) root.classList.remove('is-loading');
    });
  }

  // ---------- Ngăn kéo bộ lọc (dưới 992px) ----------
  function setDrawer(open) {
    root.classList.toggle('drawer-open', open);
    document.documentElement.classList.toggle('pc-no-scroll', open);
    var btn = root.querySelector('[data-drawer-open]');
    if (btn) btn.setAttribute('aria-expanded', open ? 'true' : 'false');
  }

  // ---------- Sự kiện (gắn ở root để vẫn chạy sau khi nội dung bị thay) ----------
  root.addEventListener('change', function (e) {
    var t = e.target;
    if (t.matches && t.matches('input[type="checkbox"]') && t.form && t.form.id === 'catalog-filter-form') {
      clearTimeout(debounceTimer);
      debounceTimer = setTimeout(function () { load(currentUrl()); }, 150);
    }
  });

  // Ô sắp xếp: site.js gọi requestSubmit() khi đổi lựa chọn, ở đây chặn lại và lọc bằng fetch
  root.addEventListener('submit', function (e) {
    if (e.target.id !== 'catalog-filter-form') return; // form thêm giỏ, yêu thích trong thẻ sản phẩm: để shop.js và site.js xử lý
    e.preventDefault();
    load(currentUrl());
  });

  root.addEventListener('click', function (e) {
    var chip = e.target.closest('a[data-chip]');
    if (chip) {
      e.preventDefault();
      load(chip.getAttribute('href'));
      return;
    }
    if (e.target.closest('[data-drawer-open]')) { setDrawer(true); return; }
    if (e.target.closest('[data-drawer-close]')) setDrawer(false);
  });

  document.addEventListener('keydown', function (e) {
    if (e.key === 'Escape' && root.classList.contains('drawer-open')) setDrawer(false);
  });

  // Phóng to cửa sổ lên từ 992px thì đóng ngăn kéo
  window.matchMedia('(min-width: 992px)').addEventListener('change', function (e) {
    if (e.matches) setDrawer(false);
  });
})();
