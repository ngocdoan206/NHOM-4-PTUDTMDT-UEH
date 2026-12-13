// Ô nhập mã OTP 6 số: mỗi ô đúng 1 chữ số, gõ xong sang ô kế, dán cả mã, Backspace lùi ô,
// và ghép các ô vào trường ẩn "MaXacThuc". Đếm ngược 60 giây trước khi bấm "Gửi lại mã".
(function () {
    var nhom = document.querySelector('[data-otp-group]');
    if (!nhom) return;

    var oNhap = Array.prototype.slice.call(nhom.querySelectorAll('.otp-box'));
    var truongMa = document.getElementById('MaXacThuc');
    var form = document.getElementById('formXacThuc');

    function capNhatMa() {
        truongMa.value = oNhap.map(function (o) { return o.value; }).join('');
    }

    // Ghi giá trị vào một ô; "data-so" nhớ số hợp lệ gần nhất để khôi phục khi gõ chữ
    function datSo(o, so) {
        o.value = so;
        o.setAttribute('data-so', so);
    }

    function denO(i) {
        var o = oNhap[Math.max(0, Math.min(i, oNhap.length - 1))];
        o.focus();
        o.select();
    }

    function nhapMotSo(i, so) {
        datSo(oNhap[i], so);
        capNhatMa();
        denO(i + 1);
    }

    // Cả mã (dán hoặc tự điền): luôn chia từ ô đầu tiên
    function dienCaMa(chuSo) {
        oNhap.forEach(function (o, k) { datSo(o, chuSo.charAt(k)); });
        capNhatMa();
        denO(chuSo.length);
    }

    function xuLyNhap(i, e) {
        var o = oNhap[i];
        var cu = o.getAttribute('data-so') || '';
        var kieu = (e && e.inputType) || '';

        if (kieu.indexOf('delete') === 0) {
            datSo(o, o.value.replace(/\D/g, '').charAt(0));
            capNhatMa();
            return;
        }

        // Gõ từng ký tự thì chỉ lấy ký tự vừa gõ; tự điền thì lấy cả giá trị của ô
        var moi = kieu.indexOf('insert') === 0 && e.data ? e.data : o.value;
        var chuSo = moi.replace(/\D/g, '');

        if (chuSo.length > 1) {
            dienCaMa(chuSo.slice(0, oNhap.length));
        } else if (chuSo) {
            nhapMotSo(i, chuSo);
        } else {
            // Ký tự không phải số: bỏ, giữ số đang có (ô bị xóa trắng thì để trống)
            datSo(o, o.value ? cu : '');
            capNhatMa();
        }
    }

    oNhap.forEach(function (o, i) {
        datSo(o, o.value.replace(/\D/g, '').charAt(0));

        o.addEventListener('focus', function () { o.select(); });
        // Bấm vào ô nào thì chọn sẵn số trong ô đó để gõ đè
        o.addEventListener('mouseup', function (e) { e.preventDefault(); o.select(); });
        o.addEventListener('click', function () { o.select(); });

        o.addEventListener('keydown', function (e) {
            if (e.ctrlKey || e.metaKey || e.altKey) return;

            if (/^\d$/.test(e.key)) {
                // Tự ghi số và chặn trình duyệt ghi thêm, nên một lần gõ chỉ vào đúng một ô
                e.preventDefault();
                if (!e.repeat) nhapMotSo(i, e.key);
            } else if (e.key === 'Backspace') {
                e.preventDefault();
                if (o.value) {
                    datSo(o, '');
                } else if (i > 0) {
                    datSo(oNhap[i - 1], '');
                    denO(i - 1);
                }
                capNhatMa();
            } else if (e.key === 'Delete') {
                e.preventDefault();
                datSo(o, '');
                capNhatMa();
            } else if (e.key === 'ArrowLeft') {
                e.preventDefault();
                denO(i - 1);
            } else if (e.key === 'ArrowRight') {
                e.preventDefault();
                denO(i + 1);
            } else if (e.key.length === 1) {
                e.preventDefault(); // chữ, dấu cách, ký hiệu
            }
        });

        // Bàn phím điện thoại và tự điền mã không báo phím số trong keydown nên đi qua đây.
        // Đang gõ dở bằng bộ gõ thì chờ gõ xong mới xử lý, tránh ký tự bị chép sang ô kế.
        o.addEventListener('input', function (e) {
            if (!e.isComposing) xuLyNhap(i, e);
        });
        o.addEventListener('compositionend', function () { xuLyNhap(i); });

        o.addEventListener('paste', function (e) {
            e.preventDefault();
            var duLieu = (e.clipboardData || window.clipboardData).getData('text');
            var chuSo = duLieu.replace(/\D/g, '').slice(0, oNhap.length);
            if (chuSo) dienCaMa(chuSo);
        });
    });

    if (form) form.addEventListener('submit', capNhatMa);
    capNhatMa();
    oNhap[0].focus();

    // Đếm ngược gửi lại mã
    var nutGuiLai = document.getElementById('nutGuiLai');
    var demNguoc = document.getElementById('demNguoc');
    if (!nutGuiLai) return;

    var giay = parseInt(nutGuiLai.getAttribute('data-giay'), 10) || 60;

    function capNhatDem() {
        if (giay <= 0) {
            nutGuiLai.disabled = false;
            demNguoc.textContent = '';
            clearInterval(bo);
            return;
        }
        demNguoc.textContent = 'Gửi lại mã sau ' + giay + ' giây';
        giay--;
    }

    var bo = setInterval(capNhatDem, 1000);
    capNhatDem();
})();
