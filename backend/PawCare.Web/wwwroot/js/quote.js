// F07 - Xử lý tương tác trang Báo giá tự động (gọi API /BaoGia/Tinh, không tự tính tiền ở client)
document.addEventListener("DOMContentLoaded", () => {
  const form = document.getElementById("quote-form");
  if (!form) return;

  const petSelect = document.getElementById("PetId");
  const serviceSelect = document.getElementById("ServiceId");
  const speciesRadios = document.querySelectorAll('input[name="Species"]');
  const weightInput = document.getElementById("WeightKg");
  const coatSelect = document.getElementById("Coat");

  const errorBox = document.getElementById("quote-error");
  const resServiceName = document.getElementById("res-service-name");
  const resPetInfo = document.getElementById("res-pet-info");
  const resDuration = document.getElementById("res-duration");
  const resBreakdownBody = document.getElementById("res-breakdown-body");
  const resTotalPrice = document.getElementById("res-total-price");
  const btnProceedBooking = document.getElementById("btn-proceed-booking");

  let debounceTimer = null;

  function showError(message) {
    errorBox.textContent = message;
    errorBox.classList.remove("d-none");
  }

  function clearError() {
    errorBox.textContent = "";
    errorBox.classList.add("d-none");
  }

  function getSelectedSpecies() {
    const checked = document.querySelector('input[name="Species"]:checked');
    return checked ? parseInt(checked.value, 10) : 1;
  }

  // Khi chọn hồ sơ bé từ dropdown -> tự động điền loài, cân nặng, độ dài lông
  if (petSelect) {
    petSelect.addEventListener("change", () => {
      const selectedOption = petSelect.options[petSelect.selectedIndex];
      if (petSelect.value && selectedOption) {
        const sp = selectedOption.getAttribute("data-species");
        const wt = selectedOption.getAttribute("data-weight");
        const ct = selectedOption.getAttribute("data-coat");

        speciesRadios.forEach((r) => {
          r.checked = r.value === sp;
        });
        if (wt) weightInput.value = wt;
        if (ct) coatSelect.value = ct;
      }
      requestQuote();
    });
  }

  // Nếu người dùng tự chỉnh tay thông số -> bỏ chọn hồ sơ bé để tránh sai lệch
  function onManualSpecChange() {
    if (petSelect && petSelect.value) {
      petSelect.value = "";
    }
    requestQuote();
  }

  serviceSelect.addEventListener("change", requestQuote);
  speciesRadios.forEach((r) => r.addEventListener("change", onManualSpecChange));
  coatSelect.addEventListener("change", onManualSpecChange);
  weightInput.addEventListener("input", () => {
    clearTimeout(debounceTimer);
    debounceTimer = setTimeout(onManualSpecChange, 250);
  });

  async function requestQuote() {
    const rawWeight = weightInput.value.trim().replace(",", ".");
    const weightVal = parseFloat(rawWeight);

    if (isNaN(weightVal) || weightVal < 0.1 || weightVal > 100) {
      showError("Cân nặng thú cưng phải từ 0,1 kg đến 100 kg.");
      return;
    }

    const params = new URLSearchParams({
      serviceId: serviceSelect.value,
      species: getSelectedSpecies().toString(),
      weightKg: rawWeight,
      coat: coatSelect.value
    });

    if (petSelect && petSelect.value) {
      params.append("petId", petSelect.value);
    }

    try {
      const response = await fetch(`/BaoGia/Tinh?${params.toString()}`, {
        method: "GET",
        headers: { "Accept": "application/json" }
      });

      const data = await response.json();

      if (!response.ok || !data.success) {
        showError(data.errorMessage || "Không thể tính báo giá. Vui lòng kiểm tra lại thông tin.");
        return;
      }

      clearError();
      renderQuoteResult(data);
    } catch (err) {
      showError("Lỗi kết nối máy chủ khi tính báo giá. Vui lòng thử lại.");
    }
  }

  function renderQuoteResult(data) {
    resServiceName.textContent = data.serviceName;
    resPetInfo.textContent = data.petName
      ? `${data.petName} (${data.speciesLabel} · ${data.weightKg} kg · ${data.coatLabel})`
      : `${data.speciesLabel} · ${data.weightKg} kg · ${data.coatLabel}`;
    resDuration.textContent = `Khoảng ${data.durationMinutes} phút`;
    resTotalPrice.textContent = data.formattedTotalPrice;

    // Render chi tiết các khoản cấu thành giá (dùng DOM API an toàn chống XSS)
    resBreakdownBody.innerHTML = "";
    (data.breakdown || []).forEach((item) => {
      const tr = document.createElement("tr");

      const tdLabel = document.createElement("td");
      const titleDiv = document.createElement("div");
      titleDiv.textContent = item.label;
      tdLabel.appendChild(titleDiv);

      if (item.note) {
        const noteSmall = document.createElement("small");
        noteSmall.className = "card-note";
        noteSmall.textContent = item.note;
        tdLabel.appendChild(noteSmall);
      }

      const tdAmount = document.createElement("td");
      tdAmount.className = "text-end fw-semibold";
      tdAmount.textContent = item.formattedAmount;

      tr.appendChild(tdLabel);
      tr.appendChild(tdAmount);
      resBreakdownBody.appendChild(tr);
    });

    // Cập nhật liên kết chuyển tiếp sang F08 (/Booking)
    if (btnProceedBooking) {
      const bookingParams = new URLSearchParams({ serviceId: data.serviceId });
      if (data.petId) bookingParams.append("petId", data.petId);
      btnProceedBooking.href = `/Booking?${bookingParams.toString()}`;
    }
  }
});