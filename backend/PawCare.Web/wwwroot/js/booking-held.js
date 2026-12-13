// F08 + Bước 2: trang Giữ chỗ.
//  - Đồng hồ đếm ngược 10 phút. Số giây còn lại do máy chủ tính để không lệch múi giờ.
//  - "Xác nhận đặt lịch": chưa tick Chính sách lịch hẹn thì báo lỗi ngay cạnh ô tick (nút không bị làm mờ).
(function () {
  const bar = document.getElementById('hold-bar');
  const label = document.getElementById('hold-left');
  if (bar && label) {
    let left = parseInt(bar.dataset.seconds, 10) || 0;
    const pad = function (n) { return (n < 10 ? '0' : '') + n; };
    const tick = function () {
      if (left <= 0) {
        bar.classList.add('is-expired');
        document.getElementById('hold-text').textContent = 'Đã hết thời gian giữ chỗ. Khung giờ đã mở lại cho khách khác.';
        clearInterval(timer);
        return;
      }
      label.textContent = pad(Math.floor(left / 60)) + ':' + pad(left % 60);
      left -= 1;
    };
    const timer = setInterval(tick, 1000);
    tick();
  }

  const form = document.getElementById('pay-form');
  const box = document.getElementById('dong-y');
  const err = document.getElementById('dong-y-err');
  if (form && box && err) {
    form.addEventListener('submit', function (e) {
      if (box.checked) return;
      e.preventDefault();
      err.textContent = 'Bạn cần đồng ý chính sách lịch hẹn trước khi xác nhận.';
      err.hidden = false;
      box.setAttribute('aria-invalid', 'true');
      box.focus();
    });
    box.addEventListener('change', function () {
      if (!box.checked) return;
      err.hidden = true;
      box.removeAttribute('aria-invalid');
    });
  }
})();
