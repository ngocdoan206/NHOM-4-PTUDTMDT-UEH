// F14 - Hỗ trợ tương tác & kiểm tra quy tắc ca làm trên giao diện Admin Groomers
document.addEventListener("DOMContentLoaded", () => {
  const fillButtons = document.querySelectorAll(".js-fill-shift");
  const daySelect = document.getElementById("ShiftDayOfWeek");
  const startInput = document.getElementById("ShiftStartTime");
  const endInput = document.getElementById("ShiftEndTime");
  const bStartInput = document.getElementById("ShiftBreakStart");
  const bEndInput = document.getElementById("ShiftBreakEnd");
  const shiftForm = document.getElementById("shift-form");
  const errorBox = document.getElementById("shift-client-error");

  fillButtons.forEach((btn) => {
    btn.addEventListener("click", () => {
      if (daySelect) daySelect.value = btn.getAttribute("data-day");
      if (startInput) startInput.value = btn.getAttribute("data-start");
      if (endInput) endInput.value = btn.getAttribute("data-end");
      if (bStartInput) bStartInput.value = btn.getAttribute("data-bstart") || "";
      if (bEndInput) bEndInput.value = btn.getAttribute("data-bend") || "";
      if (errorBox) {
        errorBox.textContent = "";
        errorBox.classList.add("d-none");
      }
      daySelect?.focus();
    });
  });

  function toMinutes(hhmm) {
    if (!hhmm || !hhmm.includes(":")) return null;
    const [h, m] = hhmm.split(":").map(Number);
    return h * 60 + m;
  }

  function showShiftError(msg) {
    if (!errorBox) return;
    errorBox.textContent = msg;
    errorBox.classList.remove("d-none");
  }

  if (shiftForm) {
    shiftForm.addEventListener("submit", (e) => {
      const sMin = toMinutes(startInput.value);
      const eMin = toMinutes(endInput.value);
      const bsMin = toMinutes(bStartInput.value);
      const beMin = toMinutes(bEndInput.value);

      if (sMin === null || eMin === null) {
        e.preventDefault();
        showShiftError("Vui lòng nhập đầy đủ giờ bắt đầu và kết thúc ca.");
        return;
      }

      if (sMin % 15 !== 0 || eMin % 15 !== 0) {
        e.preventDefault();
        showShiftError("Giờ bắt đầu và kết thúc ca phải là bội số của 15 phút.");
        return;
      }

      if (sMin < 360 || eMin > 1320) {
        e.preventDefault();
        showShiftError("Ca làm việc phải nằm trong khung giờ 06:00 – 22:00.");
        return;
      }

      if (eMin - sMin < 60) {
        e.preventDefault();
        showShiftError("Ca làm việc phải dài tối thiểu 60 phút (1 tiếng).");
        return;
      }

      if ((bsMin === null) !== (beMin === null)) {
        e.preventDefault();
        showShiftError("Vui lòng nhập đủ cả giờ bắt đầu và kết thúc nghỉ trưa (hoặc để trống cả hai).");
        return;
      }

      if (bsMin !== null && beMin !== null) {
        if (bsMin % 15 !== 0 || beMin % 15 !== 0) {
          e.preventDefault();
          showShiftError("Giờ nghỉ trưa phải là bội số của 15 phút.");
          return;
        }
        if (beMin <= bsMin) {
          e.preventDefault();
          showShiftError("Giờ kết thúc nghỉ phải lớn hơn giờ bắt đầu nghỉ.");
          return;
        }
        if (bsMin <= sMin || beMin >= eMin) {
          e.preventDefault();
          showShiftError("Giờ nghỉ trưa phải nằm hoàn toàn bên trong ca làm việc.");
          return;
        }
      }
    });
  }
});