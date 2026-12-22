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

  // Dựng lại ô số lượng và hai nút -/+ theo số lượng và tồn kho mới
  function syncRow(row, quantity) {
    var stock = Number(row.getAttribute('data-stock')) || 0;
    var quantityInput = row.querySelector('.qty-input');
    if (quantityInput) {
      quantityInput.value = String(quantity);
      quantityInput.setAttribute('data-original', String(quantity));
      quantityInput.max = String(Math.min(99, stock));
      quantityInput.disabled = stock <= 0;
      quantityInput.readOnly = false;
    }
    row.querySelectorAll('form[data-step]').forEach(function (form) {
      var step = Number(form.getAttribute('data-step'));
      form.querySelector('input[name="quantity"]').value = String(quantity + step);
      var btn = form.querySelector('button');
      btn.disabled = step < 0 ? quantity <= 1 : (quantity >= 99 || quantity >= stock);
    });
  }

  // Cho phép nhập số lượng trực tiếp; Enter hoặc rời ô sẽ gửi cập nhật.
  content.addEventListener('change', function (e) {
    if (e.target.matches && e.target.matches('.qty-input')) submitQuantity(e.target);
  });
  content.addEventListener('keydown', function (e) {
    if (e.key === 'Enter' && e.target.matches && e.target.matches('.qty-input')) {
      e.preventDefault();
      submitQuantity(e.target);
    }
  });

  function submitQuantity(input) {
    var row = input.closest('[data-line]');
    var parsed = Number.parseInt(input.value, 10);
    var original = Number.parseInt(input.getAttribute('data-original'), 10);

    if (!Number.isFinite(parsed)) {
      input.value = String(Number.isFinite(original) ? original : 1);
      toast('Số lượng không hợp lệ.', true);
      return;
    }

    if (parsed < 0) {
      input.value = String(Number.isFinite(original) ? original : 1);
      toast('Số lượng không hợp lệ. Số lượng tối thiểu là 1.', true);
      return;
    }

    input.value = String(parsed);

    if (parsed === original) return;
    var form = input.closest('form[data-quantity]');
    if (form) form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
  }

  // Hết dòng cuối: tải lại để máy chủ dựng khối "Giỏ đang trống"
  function showEmpty() {
    window.location.reload();
  }

  content.addEventListener('submit', function (e) {
    var form = e.target;
    if (!form.matches || !form.matches('form[data-cart-form]')) return;
    e.preventDefault();

    var row = form.closest('[data-line]');
    var btn = form.querySelector('button');
    var quantityInput = form.querySelector('.qty-input');
    if (btn) btn.disabled = true;
    if (quantityInput) quantityInput.readOnly = true;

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
        var currentQuantity = row ? row.querySelector('.qty-input').getAttribute('data-original') : '0';
        if (row) syncRow(row, data.quantity || Number(currentQuantity));
        return;
      }

      if (window.PawShop) window.PawShop.setCartCount(data.count);
      document.getElementById('cart-total').textContent = money(data.subtotal);
      if (window.PawShop) window.PawShop.capNhatDiem(data.diem);

      if (data.lines === 0) { showEmpty(); return; }

      if (form.hasAttribute('data-remove')) {
        if (row) row.remove();
      } else if (data.quantity === 0) {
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
      if (quantityInput) quantityInput.readOnly = false;
    }).then(function () {
      if (btn && document.contains(btn)) {
        // Nút -/+ do syncRow đặt lại; riêng nút Xóa cần mở lại
        if (form.hasAttribute('data-remove')) btn.disabled = false;
      }
    });
  });
})();
