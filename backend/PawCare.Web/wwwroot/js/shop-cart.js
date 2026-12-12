// Giỏ hàng (Bước 5): đổi số lượng và xóa dòng bằng fetch, tổng tiền đổi ngay, không tải lại trang.
// Mọi con số do máy chủ tính và trả về; trang chỉ hiển thị. Không có JavaScript thì các form vẫn gửi bình thường.
(function () {
  'use strict';

  var content = document.getElementById('cart-content');
  if (!content || !window.fetch) return;

  var money = function (n) { return Number(n).toLocaleString('vi-VN') + ' ₫'; };

  function toast(text, isError) {
    if (window.PawShop) window.PawShop.showToast(text, { error: !!isError });
  }

  // Dựng lại hai nút -/+ theo số lượng và tồn kho mới
  function syncRow(row, quantity) {
    var stock = Number(row.getAttribute('data-stock')) || 0;
    row.querySelector('.qty-value').textContent = String(quantity);
    row.querySelectorAll('form[data-step]').forEach(function (form) {
      var step = Number(form.getAttribute('data-step'));
      form.querySelector('input[name="quantity"]').value = String(quantity + step);
      var btn = form.querySelector('button');
      btn.disabled = step < 0 ? quantity <= 1 : (quantity >= 99 || quantity >= stock);
    });
  }

  function showEmpty() {
    var box = document.createElement('div');
    box.id = 'cart-empty';
    var p = document.createElement('p');
    p.textContent = 'Giỏ hàng của bạn đang trống.';
    box.appendChild(p);
    content.replaceWith(box);
  }

  content.addEventListener('submit', function (e) {
    var form = e.target;
    if (!form.matches || !form.matches('form[data-cart-form]')) return;
    e.preventDefault();

    var row = form.closest('[data-line]');
    var btn = form.querySelector('button');
    if (btn) btn.disabled = true;

    fetch(form.action, {
      method: 'POST',
      body: new FormData(form),
      credentials: 'same-origin',
      redirect: 'manual',
      headers: { 'X-Requested-With': 'fetch', 'Accept': 'application/json' }
    }).then(function (res) {
      // Hết phiên đăng nhập: máy chủ chuyển sang trang đăng nhập, tải lại để khách đăng nhập
      if (res.type === 'opaqueredirect' || res.status === 401 || res.status === 403) { window.location.reload(); return null; }
      if (!res.ok) throw new Error('http');
      return res.json();
    }).then(function (data) {
      if (!data) return;

      if (!data.ok) {
        toast(data.message, true);
        if (row) syncRow(row, data.quantity || Number(row.querySelector('.qty-value').textContent));
        return;
      }

      if (window.PawShop) window.PawShop.setCartCount(data.count);
      document.getElementById('cart-total').textContent = money(data.subtotal);

      if (data.lines === 0) { showEmpty(); return; }

      if (form.hasAttribute('data-remove')) {
        if (row) row.remove();
      } else if (row) {
        syncRow(row, data.quantity);
        row.querySelector('.subtotal-price').textContent = money(data.lineTotal);
      }

      // Trạng thái lỗi của giỏ đổi (ví dụ hết vượt tồn kho) thì nút Đặt hàng và các dòng cảnh báo cũng đổi: tải lại cho đúng
      if ((data.hasProblem ? '1' : '0') !== content.getAttribute('data-has-problem')) window.location.reload();
    }).catch(function () {
      toast('Không cập nhật được giỏ hàng. Vui lòng thử lại.', true);
      if (btn) btn.disabled = false;
    }).then(function () {
      if (btn && document.contains(btn)) {
        // Nút -/+ do syncRow đặt lại; riêng nút Xóa cần mở lại
        if (form.hasAttribute('data-remove')) btn.disabled = false;
      }
    });
  });
})();
