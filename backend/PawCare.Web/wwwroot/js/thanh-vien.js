// Trang Thành viên: chọn số điểm đổi (nút +/−, ô số, thanh kéo, nút chọn nhanh), vé xem trước, bước xác nhận ngay trên trang,
// lọc voucher theo trạng thái và chép mã. Không có script thì biểu mẫu vẫn gửi được bằng ô số.
(function () {
    'use strict';

    var vnd = function (n) { return Number(n).toLocaleString('vi-VN') + ' ₫'; };
    var form = document.querySelector('[data-doi]');

    if (form) {
        var so = form.querySelector('#diem');
        var keo = form.querySelector('.tv-keo');
        var chips = form.querySelectorAll('[data-diem]');
        var toiDa = Math.max(parseInt(form.getAttribute('data-toi-da'), 10) || 0, 100);
        var coThe = parseInt(form.getAttribute('data-co-the'), 10) || 0;
        var khoa = so.disabled;
        var giaTri = form.querySelector('[data-gia-tri]');
        var giaTri2 = form.querySelector('[data-gia-tri-2]');
        var donMin = form.querySelector('[data-don-min]');
        var diemChon = form.querySelector('[data-diem-chon]');
        var conLai = form.querySelector('[data-con-lai]');
        var buoc0 = form.querySelector('[data-buoc-0]');
        var buoc1 = form.querySelector('[data-buoc-1]');

        var chuan = function (v) {
            v = Math.round((parseInt(v, 10) || 100) / 100) * 100;
            return Math.min(Math.max(v, 100), toiDa);
        };

        var capNhat = function (v) {
            v = chuan(v);
            so.value = v;
            keo.value = v;
            giaTri.textContent = vnd(v * 100);
            giaTri2.textContent = vnd(v * 100);
            donMin.textContent = vnd(v * 500);
            diemChon.textContent = v.toLocaleString('vi-VN');
            if (!khoa) conLai.textContent = 'Còn lại ' + (coThe - v).toLocaleString('vi-VN') + ' điểm';
            chips.forEach(function (c) { c.setAttribute('aria-pressed', String(parseInt(c.getAttribute('data-diem'), 10) === v)); });
        };

        var veBuoc0 = function () { buoc1.hidden = true; buoc0.hidden = false; };

        if (!khoa) {
            form.querySelectorAll('[data-buoc]').forEach(function (n) {
                n.addEventListener('click', function () { capNhat(parseInt(so.value, 10) + parseInt(n.getAttribute('data-buoc'), 10)); veBuoc0(); });
            });
            chips.forEach(function (c) { c.addEventListener('click', function () { capNhat(c.getAttribute('data-diem')); veBuoc0(); }); });
            keo.addEventListener('input', function () { capNhat(keo.value); veBuoc0(); });
            so.addEventListener('change', function () { capNhat(so.value); veBuoc0(); });

            // Bấm "Đổi voucher": hiện bước xác nhận thay vì gửi ngay
            form.querySelector('[data-bat-dau]').addEventListener('click', function (e) {
                capNhat(so.value);
                e.preventDefault();
                buoc0.hidden = true;
                buoc1.hidden = false;
                buoc1.querySelector('button[type="submit"]').focus();
            });
            form.querySelector('[data-huy]').addEventListener('click', function () {
                veBuoc0();
                form.querySelector('[data-bat-dau]').focus();
            });
        }
    }

    // Voucher: tab lọc và nút chép mã
    var khu = document.querySelector('[data-voucher]');
    if (khu) {
        var tabs = khu.querySelectorAll('[data-loc]');
        var dong = khu.querySelectorAll('[data-trang-thai]');
        var trong = khu.querySelector('[data-trong]');
        var loc = function (kieu) {
            var thay = 0;
            dong.forEach(function (li) {
                var hien = li.getAttribute('data-trang-thai') === kieu;
                li.hidden = !hien;
                if (hien) thay++;
            });
            tabs.forEach(function (t) { t.setAttribute('aria-pressed', String(t.getAttribute('data-loc') === kieu)); });
            if (trong) trong.hidden = thay > 0;
        };
        tabs.forEach(function (t) { t.addEventListener('click', function () { loc(t.getAttribute('data-loc')); }); });
        if (tabs.length) loc('dung');

    }

    // Nút "Chép mã" (danh sách voucher và thẻ báo đổi điểm): clipboard API, không có thì dùng ô tạm + execCommand
    var chepDuPhong = function (ma) {
        var o = document.createElement('textarea');
        o.value = ma;
        o.setAttribute('readonly', '');
        o.style.position = 'fixed';
        o.style.opacity = '0';
        document.body.appendChild(o);
        o.select();
        var ok = false;
        try { ok = document.execCommand('copy'); } catch (e) { /* bỏ qua */ }
        document.body.removeChild(o);
        return ok;
    };
    document.querySelectorAll('[data-chep]').forEach(function (nut) {
        nut.addEventListener('click', function () {
            var ma = nut.getAttribute('data-chep');
            var live = nut.closest('.tv-tb') && nut.closest('.tv-tb').querySelector('[data-chep-live]');
            var xong = function () {
                nut.textContent = 'Đã chép';
                nut.classList.add('tv-nut-vien--da-chep');
                if (live) live.textContent = 'Đã chép mã ' + ma;
                setTimeout(function () { nut.textContent = 'Chép mã'; nut.classList.remove('tv-nut-vien--da-chep'); if (live) live.textContent = ''; }, 2000);
            };
            if (navigator.clipboard && navigator.clipboard.writeText) {
                navigator.clipboard.writeText(ma).then(xong, function () { if (chepDuPhong(ma)) xong(); });
            } else if (chepDuPhong(ma)) xong();
        });
    });
})();
