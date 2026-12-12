// Thông báo kiểm tra form của trình duyệt bằng tiếng Việt (thay cho "Please fill out this field." ...).
// Nạp một lần trong _Layout và _AdminLayout. Ô nào cần câu riêng thì thêm thuộc tính data-msg="...".
// Lưu ý: form dùng jQuery Validation (unobtrusive) có novalidate nên không đi qua đây; thông báo của các form đó
// lấy từ thuộc tính [Required(ErrorMessage = ...)] phía máy chủ và validation-vi.js.
(function () {
  'use strict';

  function thongBao(el) {
    var v = el.validity;
    if (v.valid) return '';

    var rieng = el.getAttribute('data-msg');
    if (rieng) return rieng;

    if (v.valueMissing) {
      if (el.type === 'checkbox') return 'Vui lòng tick ô này để tiếp tục.';
      if (el.type === 'radio') return 'Vui lòng chọn một mục.';
      if (el.tagName === 'SELECT') return 'Vui lòng chọn một mục trong danh sách.';
      return 'Vui lòng điền mục này.';
    }
    if (v.typeMismatch) {
      if (el.type === 'email') return 'Email chưa đúng định dạng.';
      if (el.type === 'url') return 'Đường dẫn chưa đúng định dạng.';
      return 'Giá trị chưa đúng định dạng.';
    }
    if (v.rangeUnderflow || v.rangeOverflow) {
      var min = el.getAttribute('min');
      var max = el.getAttribute('max');
      if (min && max) return 'Giá trị phải từ ' + min + ' đến ' + max + '.';
      if (min) return 'Giá trị phải từ ' + min + ' trở lên.';
      return 'Giá trị không được lớn hơn ' + max + '.';
    }
    if (v.badInput) return 'Vui lòng nhập một số hợp lệ.';
    if (v.stepMismatch) return 'Giá trị chưa đúng bước cho phép (bước ' + (el.getAttribute('step') || '1') + ').';
    if (v.tooShort) return 'Vui lòng nhập ít nhất ' + el.minLength + ' ký tự.';
    if (v.tooLong) return 'Vui lòng nhập tối đa ' + el.maxLength + ' ký tự.';
    if (v.patternMismatch) return el.title || 'Giá trị chưa đúng định dạng.';
    return 'Giá trị chưa hợp lệ.';
  }

  // Sự kiện invalid không nổi bọt nên bắt ở pha capture cho toàn trang
  document.addEventListener('invalid', function (e) {
    var el = e.target;
    if (!el || typeof el.setCustomValidity !== 'function') return;
    el.setCustomValidity('');                 // Xóa câu cũ để trình duyệt xét lại lỗi thật
    if (!el.validity.valid) el.setCustomValidity(thongBao(el));
  }, true);

  // Người dùng sửa ô thì xóa thông báo, lần gửi sau trình duyệt xét lại từ đầu
  function xoa(e) {
    var el = e.target;
    if (el && typeof el.setCustomValidity === 'function') el.setCustomValidity('');
  }
  document.addEventListener('input', xoa, true);
  document.addEventListener('change', xoa, true);
})();
