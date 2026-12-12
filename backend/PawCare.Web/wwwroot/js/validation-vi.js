// Câu mặc định của jQuery Validation bằng tiếng Việt. Chỉ dùng khi ô không có câu riêng từ máy chủ (data-val-*).
// Nạp trong _ValidationScriptsPartial, ngay sau jquery.validate.
(function ($) {
  'use strict';
  if (!$ || !$.validator) return;

  $.extend($.validator.messages, {
    required: 'Vui lòng điền mục này.',
    remote: 'Vui lòng sửa lại mục này.',
    email: 'Email chưa đúng định dạng.',
    url: 'Đường dẫn chưa đúng định dạng.',
    date: 'Ngày chưa đúng định dạng.',
    dateISO: 'Ngày chưa đúng định dạng (yyyy-mm-dd).',
    number: 'Vui lòng nhập một số hợp lệ.',
    digits: 'Vui lòng chỉ nhập chữ số.',
    equalTo: 'Giá trị nhập lại chưa khớp.',
    maxlength: $.validator.format('Vui lòng nhập tối đa {0} ký tự.'),
    minlength: $.validator.format('Vui lòng nhập ít nhất {0} ký tự.'),
    rangelength: $.validator.format('Vui lòng nhập từ {0} đến {1} ký tự.'),
    range: $.validator.format('Giá trị phải từ {0} đến {1}.'),
    max: $.validator.format('Giá trị không được lớn hơn {0}.'),
    min: $.validator.format('Giá trị phải từ {0} trở lên.'),
    step: $.validator.format('Giá trị phải là bội số của {0}.')
  });
})(window.jQuery);
