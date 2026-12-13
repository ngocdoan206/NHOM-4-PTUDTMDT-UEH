// Ô nhập mã OTP 6 số: tự nhảy ô, dán cả 6 số, Backspace lùi ô, và ghép các ô vào trường ẩn "MaXacThuc".
// Đếm ngược 60 giây trước khi bấm "Gửi lại mã".
(function () {
    var nhom = document.querySelector('[data-otp-group]');
    if (!nhom) return;

    var oTrong = Array.prototype.slice.call(nhom.querySelectorAll('.otp-box'));
    var truongMa = document.getElementById('MaXacThuc');
    var form = document.getElementById('formXacThuc');

    function capNhatMa() {
        truongMa.value = oTrong.map(function (o) { return o.value; }).join('');
    }

    // Điền các chữ số bắt đầu từ ô "batDau" (dùng khi dán hoặc điền tự động)
    function dienSo(batDau, chuSo) {
        for (var k = 0; k < chuSo.length && batDau + k < oTrong.length; k++) {
            oTrong[batDau + k].value = chuSo[k];
        }
        var tiep = Math.min(batDau + chuSo.length, oTrong.length - 1);
        oTrong[tiep].focus();
        capNhatMa();
    }

    oTrong.forEach(function (o, i) {
        o.addEventListener('focus', function () { o.select(); });

        o.addEventListener('input', function () {
            var chuSo = o.value.replace(/\D/g, '');
            if (chuSo.length > 1) {
                // Trình duyệt điền cả mã vào một ô
                dienSo(i, chuSo);
                return;
            }
            o.value = chuSo;
            if (chuSo && i < oTrong.length - 1) oTrong[i + 1].focus();
            capNhatMa();
        });

        o.addEventListener('keydown', function (e) {
            if (e.key === 'Backspace' && !o.value && i > 0) {
                e.preventDefault();
                oTrong[i - 1].value = '';
                oTrong[i - 1].focus();
                capNhatMa();
            } else if (e.key === 'ArrowLeft' && i > 0) {
                oTrong[i - 1].focus();
            } else if (e.key === 'ArrowRight' && i < oTrong.length - 1) {
                oTrong[i + 1].focus();
            }
        });

        o.addEventListener('paste', function (e) {
            e.preventDefault();
            var duLieu = (e.clipboardData || window.clipboardData).getData('text');
            dienSo(i, duLieu.replace(/\D/g, ''));
        });
    });

    if (form) form.addEventListener('submit', capNhatMa);
    oTrong[0].focus();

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
