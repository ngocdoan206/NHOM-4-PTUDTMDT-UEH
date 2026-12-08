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
    if (!dateInput.value) return;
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

    // Giờ đang chọn nếu vừa bị người khác giữ thì bỏ chọn
    const stillFree = data.slots.some(function (s) { return s.start === selected; });
    setSelected(stillFree ? selected : '');
  }

  groomer.addEventListener('change', function () { setSelected(''); loadSlots(); });
  dateInput.addEventListener('change', function () { setSelected(''); loadSlots(); });

  // Bấm một giờ gợi ý: chuyển sang ngày của giờ đó và chọn luôn
  document.querySelectorAll('[data-suggest]').forEach(function (btn) {
    btn.addEventListener('click', async function () {
      const value = btn.dataset.suggest;
      dateInput.value = value.slice(0, 10);
      selected = value;
      await loadSlots();
    });
  });

  // Chọn hồ sơ bé thì ẩn các ô nhập tay
  if (petSelect && petManual) {
    const sync = function () { petManual.hidden = petSelect.value !== ''; };
    petSelect.addEventListener('change', sync);
    sync();
  }

  loadSlots();
  setInterval(loadSlots, 30000);
})();
