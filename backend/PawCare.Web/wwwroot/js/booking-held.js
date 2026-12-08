// F08: đồng hồ đếm ngược 10 phút giữ chỗ. Số giây còn lại do máy chủ tính để không lệch múi giờ.
(function () {
  const bar = document.getElementById('hold-bar');
  const label = document.getElementById('hold-left');
  if (!bar || !label) return;

  let left = parseInt(bar.dataset.seconds, 10) || 0;
  const pad = function (n) { return (n < 10 ? '0' : '') + n; };

  function tick() {
    if (left <= 0) {
      bar.classList.add('is-expired');
      bar.textContent = 'Đã hết thời gian giữ chỗ. Khung giờ đã mở lại cho khách khác.';
      clearInterval(timer);
      return;
    }
    label.textContent = pad(Math.floor(left / 60)) + ':' + pad(left % 60);
    left -= 1;
  }

  const timer = setInterval(tick, 1000);
  tick();
})();
