// Thẻ hạng thành viên: nghiêng nhẹ (tối đa 10°) theo con trỏ. Chỉ chạy với chuột (hover + pointer: fine) và khi không bật giảm chuyển động.
// Dùng passive listener và requestAnimationFrame; không thư viện ngoài.
(function () {
  'use strict';
  var giam = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  var chuot = window.matchMedia('(hover: hover) and (pointer: fine)').matches;
  if (giam || !chuot) return;
  var GOC = 10;
  document.querySelectorAll('[data-the-hang]').forEach(function (the) {
    var cho = false, x = 0, y = 0;
    function ve() {
      cho = false;
      var r = the.getBoundingClientRect();
      var px = (x - r.left) / r.width - 0.5, py = (y - r.top) / r.height - 0.5;
      the.style.setProperty('--ry', (px * 2 * GOC).toFixed(2) + 'deg');
      the.style.setProperty('--rx', (-py * 2 * GOC).toFixed(2) + 'deg');
    }
    the.addEventListener('pointermove', function (e) {
      x = e.clientX; y = e.clientY;
      if (!cho) { cho = true; requestAnimationFrame(ve); }
    }, { passive: true });
    the.addEventListener('pointerleave', function () {
      the.style.setProperty('--rx', '0deg'); the.style.setProperty('--ry', '0deg');
    }, { passive: true });
  });
})();
