// F08: tải giờ trống theo groomer và ngày, cho khách chọn một giờ.
// Giờ trống luôn do máy chủ tính (đã trừ lịch đang được người khác giữ); trang tự tải lại mỗi 30 giây.
(function () {
  const form = document.getElementById('hold-form');
  if (!form) return;

  const slotsUrl = form.dataset.slotsUrl;
  const serviceIds = form.dataset.serviceIds.split(',');
  const groomer = document.getElementById('groomer-id');
  const dateInput = document.getElementById('booking-date');
  const list = document.getElementById('slot-list');
  const empty = document.getElementById('slot-empty');
  const startAt = document.getElementById('start-at');
  const holdBtn = document.getElementById('hold-btn');
  const petSelect = document.getElementById('pet-id');
  const petManual = document.getElementById('pet-manual');
  const canSubmit = !holdBtn.disabled;     // Chưa đăng nhập thì nút luôn khóa

  let selected = startAt.value || '';       // Dạng yyyy-MM-ddTHH:mm

  // Issue #112: cập nhật thanh tiến trình giao diện
  const stepper = document.getElementById('booking-stepper');

  function updateBookingStep(currentStep) {
    if (!stepper) return;

    const steps = stepper.querySelectorAll('li');

    steps.forEach(function (step, index) {
      const number = index + 1;

      step.classList.toggle('is-done', number < currentStep);
      step.classList.toggle('is-current', number === currentStep);

      if (number === currentStep) {
        step.setAttribute('aria-current', 'step');
      } else {
        step.removeAttribute('aria-current');
      }
    });
  }

  function setSelected(value) {
    selected = value;
    startAt.value = value;
    holdBtn.disabled = !canSubmit || !value;
    list.querySelectorAll('.time-chip').forEach(function (btn) {
      const on = btn.dataset.start === value;
      btn.classList.toggle('is-selected', on);
      btn.setAttribute('aria-pressed', on ? 'true' : 'false');
    });
  }

  async function loadSlots() {
    if (!dateInput.value) {
      updateBookingStep(2);
      return;
    }

    const params = new URLSearchParams();
    serviceIds.forEach(function (id) { params.append('serviceIds', id); });
    params.set('groomerId', groomer.value);
    params.set('date', dateInput.value);

    let data;
    try {
      const res = await fetch(slotsUrl + '?' + params.toString(), { headers: { 'Accept': 'application/json' } });
      if (!res.ok) throw new Error('HTTP ' + res.status);
      data = await res.json();
    } catch (e) {
      list.textContent = 'Không tải được giờ trống. Vui lòng thử lại.';
      updateBookingStep(2);
      return;
    }

    list.replaceChildren();
    data.slots.forEach(function (slot) {
      const btn = document.createElement('button');
      btn.type = 'button';
      btn.className = 'time-chip';
      btn.dataset.start = slot.start;
      btn.textContent = slot.label;
      btn.addEventListener('click', function () { setSelected(slot.start); });
      list.appendChild(btn);
    });

    empty.hidden = data.slots.length > 0;

    // Issue #112: chuyển sang bước chọn giờ khi có giờ trống
    updateBookingStep(data.slots.length > 0 ? 3 : 2);

    // Giờ đang chọn nếu vừa bị người khác giữ thì bỏ chọn
    const stillFree = data.slots.some(function (s) { return s.start === selected; });
    setSelected(stillFree ? selected : '');
  }

  // Quay lại bước chọn groomer và ngày khi thay đổi lựa chọn
  groomer.addEventListener('change', function () {
    updateBookingStep(2);
    setSelected('');
    loadSlots();
  });

  dateInput.addEventListener('change', function () {
    updateBookingStep(2);
    setSelected('');
    loadSlots();
  });

  // Bấm một giờ gợi ý: chuyển sang ngày của giờ đó và chọn luôn
  document.querySelectorAll('[data-suggest]').forEach(function (btn) {
    btn.addEventListener('click', async function () {
      const value = btn.dataset.suggest;
      dateInput.value = value.slice(0, 10);
      selected = value;
      updateBookingStep(2);
      await loadSlots();
    });
  });

  // Chọn hồ sơ bé thì ẩn các ô nhập tay
  if (petSelect && petManual) {
    // Ô nhập tay bị ẩn thì bỏ required để không chặn gửi form (giá và thông tin bé lấy từ hồ sơ)
    const sync = function () {
      const dungHoSo = petSelect.value !== '';
      petManual.hidden = dungHoSo;
      petManual.querySelectorAll('input, select').forEach(function (el) {
        el.required = !dungHoSo;
        el.setAttribute('aria-required', dungHoSo ? 'false' : 'true');
      });
    };
    petSelect.addEventListener('change', sync);
    sync();
  }

  // Giá dự kiến theo bé: máy chủ tính (cùng cách với trang Báo giá), trang chỉ gửi lựa chọn
  const priceBox = document.getElementById('price-box');
  const priceLines = document.getElementById('price-lines');
  const priceTotal = document.getElementById('price-total');
  const priceError = document.getElementById('price-error');
  const speciesEl = document.getElementById('pet-species');
  const weightEl = document.getElementById('pet-weight');
  const coatEl = document.getElementById('pet-coat');
  const fmt = function (n) { return Math.round(n).toLocaleString('vi-VN') + ' ₫'; };
  let priceTimer = null;

  async function loadPrice() {
    if (!priceBox) return;
    const params = new URLSearchParams();
    serviceIds.forEach(function (id) { params.append('serviceIds', id); });
    if (petSelect && petSelect.value) {
      params.set('petId', petSelect.value);
    } else {
      if (!speciesEl || !weightEl || !coatEl || !weightEl.value.trim()) return;  // Chưa đủ thông tin bé: giữ giá gốc
      params.set('species', speciesEl.value);
      params.set('weightKg', weightEl.value.trim().replace(',', '.'));
      params.set('coat', coatEl.value);
    }

    let data;
    try {
      const res = await fetch(priceBox.dataset.priceUrl + '?' + params.toString(), { headers: { 'Accept': 'application/json' } });
      data = await res.json();
    } catch (e) {
      return;
    }
    if (!data.ok) {
      priceError.textContent = data.message || 'Không tính được giá theo bé.';
      priceError.hidden = false;
      return;
    }
    priceError.hidden = true;
    priceLines.replaceChildren();
    data.lines.forEach(function (l) {
      const li = document.createElement('li');
      let text = l.name + ': ' + fmt(l.basePrice);
      if (l.weightCoat > 0) text += ' + phụ thu cân nặng/lông ' + fmt(l.weightCoat);
      if (l.cat > 0) text += ' + phụ thu mèo ' + fmt(l.cat);
      li.textContent = text + ' = ';
      const strong = document.createElement('strong');
      strong.textContent = fmt(l.total);
      li.appendChild(strong);
      priceLines.appendChild(li);
    });
    priceTotal.replaceChildren(document.createTextNode('Tạm tính theo bé: '));
    const total = document.createElement('strong');
    total.textContent = fmt(data.total);
    priceTotal.appendChild(total);
  }

  function schedulePrice() {
    clearTimeout(priceTimer);
    priceTimer = setTimeout(loadPrice, 300);
  }
  [petSelect, speciesEl, coatEl].forEach(function (el) { if (el) el.addEventListener('change', schedulePrice); });
  if (weightEl) weightEl.addEventListener('input', schedulePrice);

  loadSlots();
  setInterval(loadSlots, 30000);
})();