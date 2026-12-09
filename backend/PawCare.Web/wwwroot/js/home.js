// Trang chủ (F19): slider banner và đồng hồ đếm ngược flash sale
(function () {
  'use strict';

  // ---------- Slider banner ----------
  var slider = document.querySelector('[data-slider]');

  if (slider) {
    var slides = Array.prototype.slice.call(
      slider.querySelectorAll('[data-slide]')
    );

    var current = 0;
    var timer = null;
    var INTERVAL = 5000;

    // Issue #112: hỗ trợ giảm chuyển động và tạm dừng chủ động
    var motionQuery = window.matchMedia('(prefers-reduced-motion: reduce)');
    var userPaused = false;
    var hovered = false;
    var focused = slider.contains(document.activeElement);

    var pause = slider.querySelector('[data-slider-pause]');

    function show(index) {
      if (!slides.length) return;

      current = (index + slides.length) % slides.length;

      slides.forEach(function (s, i) {
        var on = i === current;

        s.classList.toggle('is-active', on);
        s.setAttribute('aria-hidden', on ? 'false' : 'true');

        var link = s.querySelector('a');
        if (link) link.tabIndex = on ? 0 : -1;

        // Tải ngay ảnh của slide đang hiển thị
        var img = s.querySelector('img[loading="lazy"]');
        if (on && img) img.loading = 'eager';
      });
    }

    function start() {
      if (
        motionQuery.matches ||
        userPaused ||
        hovered ||
        focused ||
        document.hidden ||
        slides.length < 2 ||
        timer
      ) return;

      timer = setInterval(function () {
        show(current + 1);
      }, INTERVAL);
    }

    function stop() {
      clearInterval(timer);
      timer = null;
    }

    // Cập nhật biểu tượng và nhãn nút tạm dừng
    function updatePauseButton() {
      if (!pause) return;

      var paused = userPaused || motionQuery.matches;

      pause.disabled = motionQuery.matches;
      pause.textContent = paused ? '▶' : 'Ⅱ';

      pause.setAttribute(
        'aria-label',
        motionQuery.matches
          ? 'Đã tắt tự động chuyển banner theo tùy chọn giảm chuyển động'
          : userPaused
            ? 'Bật tự động chuyển banner'
            : 'Tạm dừng tự động chuyển banner'
      );
    }

    var prev = slider.querySelector('[data-slider-prev]');
    var next = slider.querySelector('[data-slider-next]');

    if (prev) {
      prev.addEventListener('click', function () {
        show(current - 1);
      });
    }

    if (next) {
      next.addEventListener('click', function () {
        show(current + 1);
      });
    }

    // Cho phép người dùng chủ động tạm dừng banner
    if (pause) {
      pause.addEventListener('click', function () {
        userPaused = !userPaused;
        stop();
        updatePauseButton();
        start();
      });
    }

    // Dừng khi rê chuột
    slider.addEventListener('mouseenter', function () {
      hovered = true;
      stop();
    });

    slider.addEventListener('mouseleave', function () {
      hovered = false;
      start();
    });

    // Dừng khi thao tác bằng bàn phím
    slider.addEventListener('focusin', function () {
      focused = true;
      stop();
    });

    slider.addEventListener('focusout', function (e) {
      if (!slider.contains(e.relatedTarget)) {
        focused = false;
        start();
      }
    });

    // Không chạy khi người dùng chuyển tab
    document.addEventListener('visibilitychange', function () {
      if (document.hidden) {
        stop();
      } else {
        start();
      }
    });

    // Cập nhật khi tùy chọn giảm chuyển động thay đổi
    motionQuery.addEventListener('change', function () {
      stop();
      updatePauseButton();
      start();
    });

    updatePauseButton();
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
          item.hidden = true;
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
        section.hidden = true;
        clearInterval(countdown);
      }
    }

    var countdown = setInterval(tick, 1000);
    tick();
  }
})();
