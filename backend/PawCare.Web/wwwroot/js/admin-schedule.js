// Trang lịch Admin (Bước 3): kéo thả khối lịch sang giờ khác hoặc groomer khác, dời bằng bàn phím, toast Hoàn tác 10 giây,
// và ô thêm khách chờ. Không dùng thư viện ngoài. Máy chủ kiểm tra lại đủ quy tắc (ca làm, đệm 5 phút, dịch vụ, 19:00);
// không hợp lệ thì khối trả về chỗ cũ và toast nêu lý do.
(function () {
  'use strict';

  var MOVE_URL = '/Admin/Orders/MoveAppointment';
  var RESTORE_URL = '/Admin/Orders/RestorePositions';
  var PETS_URL = '/Admin/Orders/WaitlistPets';
  var UNDO_KEY = 'schUndo';
  var UNDO_MS = 10000;

  var grid = document.getElementById('sch-grid');
  var toast = document.getElementById('sch-toast');
  var toastText = document.getElementById('sch-toast-text');
  var undoBtn = document.getElementById('sch-toast-undo');
  var tokenInput = document.querySelector('#sch-csrf input[name="__RequestVerificationToken"]');
  var toastTimer = null;

  // ---------------------------------------------------------------- hàm thuần (để kiểm thử riêng)
  function pad(n) { return (n < 10 ? '0' : '') + n; }
  function minutesToText(m) { return pad(Math.floor(m / 60)) + ':' + pad(m % 60); }
  // Vị trí top (px) -> số phút từ 0:00, làm tròn theo bước 15 phút
  function snapMinutes(topPx, gridStartMin, pxPerMin, step) {
    var raw = gridStartMin + topPx / pxPerMin;
    return Math.round(raw / step) * step;
  }
  window.SchedLogic = { snapMinutes: snapMinutes, minutesToText: minutesToText };

  // ---------------------------------------------------------------- đường "giờ hiện tại"
  // Gốc của trục giờ là mép trên cột giờ (dưới hàng tiêu đề groomer), không phải mép trên của lưới:
  // top = offsetTop của cột giờ + (giờ hiện tại - giờ bắt đầu lưới) x px/phút. Giờ lấy theo Asia/Ho_Chi_Minh, không theo máy khách.
  function capNhatDuongGio() {
    var duong = grid && grid.querySelector('.sch-now');
    var cot = grid && grid.querySelector('.sch-times');
    if (!duong || !cot) return;
    var gioVn = new Intl.DateTimeFormat('en-GB', { timeZone: 'Asia/Ho_Chi_Minh', hour12: false, hour: '2-digit', minute: '2-digit',
      year: 'numeric', month: '2-digit', day: '2-digit' }).formatToParts(new Date()).reduce(function (o, p) { o[p.type] = p.value; return o; }, {});
    var homNay = gioVn.year + '-' + gioVn.month + '-' + gioVn.day;
    var ngayXem = (grid.querySelector('.sch-col') || {}).dataset;
    var phut = (parseInt(gioVn.hour, 10) % 24) * 60 + parseInt(gioVn.minute, 10);
    var batDau = parseFloat(grid.dataset.gridStartMin), ketThuc = parseFloat(grid.dataset.gridEndMin);
    var hien = ngayXem && ngayXem.date === homNay && phut >= batDau && phut < ketThuc;
    duong.classList.toggle('is-ready', !!hien);
    if (!hien) return;
    duong.style.top = (cot.offsetTop + (phut - batDau) * parseFloat(grid.dataset.pxPerMin)) + 'px';
    var nhan = duong.querySelector('span');
    if (nhan) nhan.textContent = gioVn.hour + ':' + gioVn.minute;
  }
  capNhatDuongGio();
  setInterval(capNhatDuongGio, 60000);
  window.addEventListener('resize', capNhatDuongGio);

  // ---------------------------------------------------------------- toast
  function showToast(message, opts) {
    opts = opts || {};
    if (!toast) return;
    toastText.textContent = message;
    toast.classList.toggle('is-error', !!opts.error);
    undoBtn.hidden = !opts.undo;
    toast.hidden = false;
    clearTimeout(toastTimer);
    toastTimer = setTimeout(hideToast, opts.ms || (opts.error ? 6000 : UNDO_MS));
  }
  function hideToast() { if (toast) toast.hidden = true; }

  // ---------------------------------------------------------------- gửi lên máy chủ
  function post(url, data) {
    var fd = new FormData();
    fd.append('__RequestVerificationToken', tokenInput ? tokenInput.value : '');
    Object.keys(data).forEach(function (k) { fd.append(k, data[k]); });
    return fetch(url, { method: 'POST', body: fd, credentials: 'same-origin', headers: { 'X-Requested-With': 'fetch' } })
      .then(function (r) { return r.json(); });
  }

  function moveBlock(block, col, minutes) {
    var start = col.dataset.date + 'T' + minutesToText(minutes);
    if (start === block.dataset.start && col.dataset.groomerId === block.parentElement.dataset.groomerId) {
      reset(block);
      return;
    }
    block.classList.add('is-saving');
    post(MOVE_URL, { appointmentId: block.dataset.apptId, start: start, groomerId: col.dataset.groomerId })
      .then(function (res) {
        if (res.ok) {
          var positions = (res.undo || []).map(function (u) { return u.id + '@' + u.start + '@' + u.groomerId; }).join('|');
          sessionStorage.setItem(UNDO_KEY, JSON.stringify({ positions: positions, expires: Date.now() + UNDO_MS }));
          location.reload();
        } else {
          reset(block);
          showToast(res.message || 'Không dời được lịch.', { error: true });
        }
      })
      .catch(function () { reset(block); showToast('Không kết nối được máy chủ.', { error: true }); });
  }

  function reset(block) {
    block.style.transform = '';
    block.classList.remove('is-dragging', 'is-saving', 'is-pending');
    document.querySelectorAll('.sch-col.is-target').forEach(function (c) { c.classList.remove('is-target'); });
  }

  // ---------------------------------------------------------------- kéo thả bằng chuột / cảm ứng
  function setupDrag() {
    if (!grid) return;
    var gridStartMin = parseInt(grid.dataset.gridStartMin, 10);
    var pxPerMin = parseFloat(grid.dataset.pxPerMin);
    var step = parseInt(grid.dataset.step, 10);
    var cols = Array.prototype.slice.call(grid.querySelectorAll('.sch-col[data-groomer-id]'));
    var suppressClick = false;

    function colAt(x) {
      for (var i = 0; i < cols.length; i++) {
        var r = cols[i].getBoundingClientRect();
        if (x >= r.left && x < r.right) return cols[i];
      }
      return null;
    }

    grid.querySelectorAll('.sch-block[data-movable="1"]').forEach(function (block) {
      block.addEventListener('dragstart', function (e) { e.preventDefault(); });
      block.addEventListener('click', function (e) {
        if (suppressClick) { e.preventDefault(); suppressClick = false; }
      });

      block.addEventListener('pointerdown', function (e) {
        if (e.button !== 0 && e.pointerType === 'mouse') return;
        var sx = e.clientX, sy = e.clientY, origTop = block.offsetTop, dragging = false, target = null, lastDy = 0;
        var origCol = block.parentElement;

        function onMove(ev) {
          var dx = ev.clientX - sx, dy = ev.clientY - sy;
          if (!dragging && Math.abs(dx) + Math.abs(dy) < 6) return;
          if (!dragging) { dragging = true; block.classList.add('is-dragging'); block.setPointerCapture(e.pointerId); }
          lastDy = dy;                                   // lưu số px dọc để tính giờ mới khi thả (không đọc lại từ style vì trình duyệt chuẩn hóa chuỗi)
          block.style.transform = 'translate(' + dx + 'px,' + dy + 'px)';
          target = colAt(ev.clientX) || origCol;
          cols.forEach(function (c) { c.classList.toggle('is-target', c === target && c !== origCol); });
        }
        function onUp() {
          block.removeEventListener('pointermove', onMove);
          block.removeEventListener('pointerup', onUp);
          block.removeEventListener('pointercancel', onCancel);
          if (!dragging) return;                       // chỉ bấm: để liên kết mở trang chi tiết
          suppressClick = true;
          setTimeout(function () { suppressClick = false; }, 0);
          var finalTop = origTop + lastDy;
          var minutes = snapMinutes(finalTop, gridStartMin, pxPerMin, step);
          moveBlock(block, target || origCol, minutes);
        }
        function onCancel() {
          block.removeEventListener('pointermove', onMove);
          block.removeEventListener('pointerup', onUp);
          block.removeEventListener('pointercancel', onCancel);
          reset(block);
        }
        block.addEventListener('pointermove', onMove);
        block.addEventListener('pointerup', onUp);
        block.addEventListener('pointercancel', onCancel);
      });

      // Bàn phím: mũi tên dời 15 phút (xem trước), Enter để lưu, Esc để hủy
      var offset = 0;
      block.addEventListener('keydown', function (e) {
        var delta = (e.key === 'ArrowUp' || e.key === 'ArrowLeft') ? -step
                  : (e.key === 'ArrowDown' || e.key === 'ArrowRight') ? step : 0;
        if (delta !== 0) {
          e.preventDefault();
          offset += delta;
          block.classList.add('is-pending');
          block.style.transform = 'translateY(' + (offset * pxPerMin) + 'px)';
          var base = block.dataset.start.split('T')[1].split(':');
          var m = parseInt(base[0], 10) * 60 + parseInt(base[1], 10) + offset;
          showToast('Dời tới ' + minutesToText(m) + '. Nhấn Enter để lưu, Esc để bỏ.', { ms: 8000 });
        } else if (e.key === 'Enter' && offset !== 0) {
          e.preventDefault();
          var b = block.dataset.start.split('T')[1].split(':');
          var minutes = parseInt(b[0], 10) * 60 + parseInt(b[1], 10) + offset;
          var o = offset; offset = 0;
          if (o !== 0) moveBlock(block, block.parentElement, minutes);
        } else if (e.key === 'Escape' && offset !== 0) {
          offset = 0; reset(block); hideToast();
        }
      });
      block.addEventListener('blur', function () { if (offset !== 0) { offset = 0; reset(block); } });
    });
  }

  // ---------------------------------------------------------------- toast Hoàn tác sau khi tải lại trang
  function restoreUndoToast() {
    var raw = sessionStorage.getItem(UNDO_KEY);
    if (!raw) return;
    var info;
    try { info = JSON.parse(raw); } catch (e) { sessionStorage.removeItem(UNDO_KEY); return; }
    var left = info.expires - Date.now();
    if (left <= 0) { sessionStorage.removeItem(UNDO_KEY); return; }
    showToast('Đã dời lịch.', { undo: true, ms: left });
    setTimeout(function () { sessionStorage.removeItem(UNDO_KEY); }, left);
    undoBtn.onclick = function () {
      undoBtn.disabled = true;
      post(RESTORE_URL, { positions: info.positions }).then(function (res) {
        sessionStorage.removeItem(UNDO_KEY);
        if (res.ok) { sessionStorage.setItem('schMsg', res.message); location.reload(); }
        else { undoBtn.disabled = false; showToast(res.message || 'Không hoàn tác được.', { error: true }); }
      });
    };
  }

  // ---------------------------------------------------------------- ô thêm khách chờ
  function setupWaitlist() {
    var phone = document.getElementById('wl-phone');
    var pet = document.getElementById('wl-pet');
    var quick = document.getElementById('wl-quick');
    if (!phone || !pet) return;
    function fillPets() {
      fetch(PETS_URL + '?phone=' + encodeURIComponent(phone.value), { credentials: 'same-origin' })
        .then(function (r) { return r.json(); })
        .then(function (list) {
          pet.innerHTML = '<option value="">Nhập nhanh bé mới</option>';
          list.forEach(function (p) {
            var o = document.createElement('option');
            o.value = p.id; o.textContent = p.name + ' (' + p.weightKg + ' kg)';
            pet.appendChild(o);
          });
          toggleQuick();
        });
    }
    function toggleQuick() { quick.hidden = pet.value !== ''; }
    phone.addEventListener('change', fillPets);
    pet.addEventListener('change', toggleQuick);
    toggleQuick();
  }

  var msg = sessionStorage.getItem('schMsg');
  if (msg) { sessionStorage.removeItem('schMsg'); showToast(msg, { ms: 5000 }); }
  else restoreUndoToast();
  setupDrag();
  setupWaitlist();
})();
