// Trang chủ (F19): slider banner và đồng hồ đếm ngược flash sale
(function () {
  'use strict';

  // ---------- Slider banner ----------
  var slider = document.querySelector('[data-slider]');
  if (slider) {
    var slides = Array.prototype.slice.call(slider.querySelectorAll('[data-slide]'));
    var current = 0;
    var timer = null;
    var INTERVAL = 5000;
    var reduceMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    function show(index) {
      current = (index + slides.length) % slides.length;
      slides.forEach(function (s, i) {
        var on = i === current;
        s.classList.toggle('is-active', on);
        s.setAttribute('aria-hidden', on ? 'false' : 'true');
        var link = s.querySelector('a');
        if (link) link.tabIndex = on ? 0 : -1;
        // Ảnh lazy của slide sắp hiện: tải ngay để không bị trống khi chuyển
        var img = s.querySelector('img[loading="lazy"]');
        if (on && img) img.loading = 'eager';
      });
    }

    function start() {
      // Tôn trọng prefers-reduced-motion: không tự chuyển, khách tự bấm nút
      if (reduceMotion || slides.length < 2 || timer) return;
      timer = setInterval(function () { show(current + 1); }, INTERVAL);
    }

    function stop() {
      clearInterval(timer);
      timer = null;
    }

    var prev = slider.querySelector('[data-slider-prev]');
    var next = slider.querySelector('[data-slider-next]');
    if (prev) prev.addEventListener('click', function () { show(current - 1); });
    if (next) next.addEventListener('click', function () { show(current + 1); });

    // Dừng khi rê chuột hoặc khi bàn phím đang ở trong slider
    slider.addEventListener('mouseenter', stop);
    slider.addEventListener('mouseleave', start);
    slider.addEventListener('focusin', stop);
    slider.addEventListener('focusout', function (e) {
      if (!slider.contains(e.relatedTarget)) start();
    });
    document.addEventListener('visibilitychange', function () {
      if (document.hidden) stop(); else start();
    });

    start();
  }

  // ---------- Đếm ngược flash sale ----------
  var section = document.querySelector('[data-flash-section]');
  if (section) {
    var items = Array.prototype.slice.call(section.querySelectorAll('[data-flash-item]'));
    var pad = function (n) { return n < 10 ? '0' + n : String(n); };

    function tick() {
      var now = Date.now();
      var visible = 0;
      items.forEach(function (item) {
        if (item.hidden) return;
        var left = Math.floor((Date.parse(item.getAttribute('data-end')) - now) / 1000);
        if (!(left > 0)) {
          item.hidden = true;               // Hết giờ khuyến mãi thì ẩn thẻ
          return;
        }
        visible++;
        var d = Math.floor(left / 86400);
        var h = Math.floor(left % 86400 / 3600);
        var m = Math.floor(left % 3600 / 60);
        var s = left % 60;
        item.querySelector('[data-countdown]').textContent =
          (d > 0 ? d + ' ngày ' : '') + pad(h) + ':' + pad(m) + ':' + pad(s);
      });
      if (visible === 0) {
        section.hidden = true;              // Không còn thẻ nào thì ẩn cả khối
        clearInterval(countdown);
      }
    }

    var countdown = setInterval(tick, 1000);
    tick();
  }
})();
