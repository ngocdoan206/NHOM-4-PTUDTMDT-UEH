// Trang thêm/sửa hồ sơ bé: nút tăng giảm tuổi, khóa ô tuổi khi chưa rõ, và thẻ xem trước cập nhật ngay khi gõ.
(function () {
    'use strict';
    var form = document.querySelector('[data-pet-form]');
    if (!form) return;

    var ten = form.querySelector('[data-xem="ten"]');
    var giong = form.querySelector('[data-xem="giong"]');
    var can = form.querySelector('[data-xem="can"]');
    var nam = form.querySelector('[data-xem="nam"]');
    var thang = form.querySelector('[data-xem="thang"]');
    var chuaRo = form.querySelector('[data-xem="chuaro"]');
    var the = form.querySelector('[data-the]');
    var khuTuoi = form.querySelector('.hb-tuoi');
    if (!the) return;

    var anh = the.querySelector('img');
    var oTen = the.querySelector('[data-o-ten]');
    var oLoai = the.querySelector('[data-o-loai]');
    var oTom = the.querySelector('[data-o-tom]');

    function chon(name) {
        var o = form.querySelector('input[name="' + name + '"]:checked');
        return o ? o.value : '';
    }

    function so(o) {
        var v = parseInt(o && o.value, 10);
        return isNaN(v) ? 0 : v;
    }

    // Cùng cách đọc với PetService.TinhTuoi ở máy chủ
    function chuoiTuoi() {
        if (chuaRo && chuaRo.checked) return 'Chưa rõ tuổi';
        if (!nam.value && !thang.value) return 'Chưa rõ tuổi';
        var tong = so(nam) * 12 + so(thang);
        if (tong < 1) return 'Dưới 1 tháng tuổi';
        if (tong < 12) return tong + ' tháng tuổi';
        var n = Math.floor(tong / 12), le = tong % 12;
        return le === 0 ? n + ' tuổi' : n + ' tuổi ' + le + ' tháng';
    }

    var oLoaiAn = form.querySelector('#Species');

    function capNhat() {
        var cho = chon('LoaiChon') !== '2';
        the.classList.toggle('hb-the--cho', cho);
        the.classList.toggle('hb-the--meo', !cho);
        if (anh) anh.src = cho ? anh.getAttribute('data-anh-cho') : anh.getAttribute('data-anh-meo');
        oLoai.textContent = cho ? 'Chó' : 'Mèo';
        oTen.textContent = ten.value.trim() || 'Tên bé';

        var phan = [];
        if (giong && giong.value.trim()) phan.push(giong.value.trim());
        if (can && can.value) phan.push(String(can.value).replace('.', ',') + ' kg');
        phan.push(chon('Coat') === '2' ? 'Lông dài' : 'Lông ngắn');
        phan.push(chuoiTuoi());
        oTom.textContent = phan.join(' · ');
    }

    function khoaTuoi() {
        var tat = !!(chuaRo && chuaRo.checked);
        nam.disabled = tat;
        thang.disabled = tat;
        form.querySelectorAll('[data-buoc]').forEach(function (n) { n.disabled = tat; });
        if (khuTuoi) khuTuoi.classList.toggle('hb-tuoi--tat', tat);
    }

    form.querySelectorAll('[data-buoc]').forEach(function (nut) {
        nut.addEventListener('click', function () {
            var o = form.querySelector('[name="' + nut.getAttribute('data-o') + '"]');
            var toiDa = parseInt(o.max, 10), toiThieu = parseInt(o.min, 10) || 0;
            var v = so(o) + parseInt(nut.getAttribute('data-buoc'), 10);
            o.value = Math.min(Math.max(v, toiThieu), toiDa);
            // Một ô còn trống thì coi như 0 để bé không bị lưu "chưa rõ" ngoài ý muốn
            [nam, thang].forEach(function (x) { if (x.value === '') x.value = 0; });
            capNhat();
        });
    });

    // Đồng bộ ô ẩn #Species và báo cho care.js lọc lại gợi ý giống
    form.querySelectorAll('input[name="LoaiChon"]').forEach(function (r) {
        r.addEventListener('change', function () {
            if (!oLoaiAn) return;
            oLoaiAn.value = chon('LoaiChon') === '2' ? '2' : '1';
            oLoaiAn.dispatchEvent(new Event('change', { bubbles: true }));
        });
    });

    if (chuaRo) chuaRo.addEventListener('change', function () { khoaTuoi(); capNhat(); });
    form.addEventListener('input', capNhat);
    form.addEventListener('change', capNhat);
    khoaTuoi();
    capNhat();
})();
