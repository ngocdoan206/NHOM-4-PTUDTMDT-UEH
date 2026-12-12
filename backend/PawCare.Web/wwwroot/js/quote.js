(function () {
    const serviceEl = document.getElementById('quoteServiceId');
    const speciesEl = document.getElementById('quoteSpecies');
    const weightEl = document.getElementById('quoteWeight');
    const coatEl = document.getElementById('quoteCoat');
    const petSelectEl = document.getElementById('petProfileSelect');

    if (!serviceEl || !speciesEl || !weightEl || !coatEl) return;

    const loadingBadge = document.getElementById('quoteLoadingBadge');
    const errorAlert = document.getElementById('quoteErrorAlert');
    const breakdownBox = document.getElementById('quoteBreakdownBox');
    const bookBtn = document.getElementById('btnBookFromQuote');

    let activeController = null;
    let debounceTimer = null;

    function formatVnd(amount) {
        return Math.round(amount).toLocaleString('vi-VN') + ' đ';
    }

    function normalizeWeightString(raw) {
        return (raw || '').trim().replace(/\s+/g, '').replace(',', '.');
    }

    function updateBookLink() {
        if (!bookBtn) return;
        // Trang Đặt lịch nhận serviceIds và bé: petId (hồ sơ bé) hoặc species, weightKg, coat (nhập tay)
        const params = new URLSearchParams();
        params.set('serviceIds', serviceEl.value);
        if (petSelectEl && petSelectEl.value) {
            params.set('petId', petSelectEl.value);
        } else {
            params.set('species', speciesEl.value);
            const w = normalizeWeightString(weightEl.value);
            if (w) params.set('weightKg', w);
            params.set('coat', coatEl.value);
        }
        bookBtn.href = '/Booking?' + params.toString();
    }

    function showError(msg) {
        errorAlert.textContent = msg || 'Không thể tính báo giá. Vui lòng kiểm tra lại thông tin.';
        errorAlert.classList.remove('d-none');
        breakdownBox.classList.add('d-none');
    }

    function renderQuote(data) {
        errorAlert.classList.add('d-none');
        breakdownBox.classList.remove('d-none');

        document.getElementById('qServiceName').textContent = data.serviceName;

        const origEl = document.getElementById('qOriginalPrice');
        origEl.textContent = formatVnd(data.originalPrice);
        if (data.isOnSale) {
            origEl.classList.add('text-decoration-line-through', 'text-muted');
            document.getElementById('qSaleRow').classList.remove('d-none');
            document.getElementById('qDiscountBadge').textContent = '-' + data.discountPercent + '%';
            document.getElementById('qAppliedPrice').textContent = formatVnd(data.appliedServicePrice);
        } else {
            origEl.classList.remove('text-decoration-line-through', 'text-muted');
            document.getElementById('qSaleRow').classList.add('d-none');
        }

        const wcRow = document.getElementById('qWeightCoatRow');
        if (data.weightCoatSurcharge > 0) {
            wcRow.classList.remove('d-none');
            document.getElementById('qWeightCoatLabel').textContent = data.weightCoatRuleLabel || '';
            document.getElementById('qWeightCoatSurcharge').textContent = '+' + formatVnd(data.weightCoatSurcharge);
        } else {
            wcRow.classList.add('d-none');
        }

        const catRow = document.getElementById('qCatRow');
        if (data.catSurcharge > 0) {
            catRow.classList.remove('d-none');
            document.getElementById('qCatSurcharge').textContent = '+' + formatVnd(data.catSurcharge);
        } else {
            catRow.classList.add('d-none');
        }

        const multRow = document.getElementById('qMultiplierRow');
        if (data.surchargeMultiplier > 1) {
            multRow.classList.remove('d-none');
            document.getElementById('qMultiplierVal').textContent = data.surchargeMultiplier;
        } else {
            multRow.classList.add('d-none');
        }

        const fixedRow = document.getElementById('qFixedNoteRow');
        if (data.isFixedPrice) {
            fixedRow.classList.remove('d-none');
        } else {
            fixedRow.classList.add('d-none');
        }

        document.getElementById('qTotalPrice').textContent = formatVnd(data.totalPrice);
        updateBookLink();
    }

    async function fetchQuote() {
        const normalizedWeight = normalizeWeightString(weightEl.value);
        const weightNum = Number(normalizedWeight);
        if (!normalizedWeight || Number.isNaN(weightNum) || weightNum < 1 || weightNum > 70) {
            showError('Cân nặng phải nằm trong khoảng từ 1 đến 70 kg (ví dụ: 6.5 hoặc 6,5).');
            return;
        }

        if (activeController) {
            activeController.abort();
        }
        activeController = new AbortController();

        const params = new URLSearchParams({
            serviceId: serviceEl.value,
            species: speciesEl.value,
            weight: normalizedWeight,
            furLength: coatEl.value
        });
        if (petSelectEl && petSelectEl.value) {
            params.set('petId', petSelectEl.value);
        }

        loadingBadge.classList.remove('d-none');
        try {
            const response = await fetch('/BaoGia/Tinh?' + params.toString(), {
                method: 'GET',
                headers: { 'Accept': 'application/json' },
                signal: activeController.signal
            });

            const payload = await response.json();
            if (!response.ok || !payload.success) {
                showError(payload.errorMessage);
                return;
            }

            renderQuote(payload);
        } catch (err) {
            if (err.name === 'AbortError') return;
            showError('Không thể kết nối máy chủ để tính báo giá. Vui lòng thử lại.');
        } finally {
            loadingBadge.classList.add('d-none');
        }
    }

    function scheduleQuote(delayMs) {
        clearTimeout(debounceTimer);
        debounceTimer = setTimeout(fetchQuote, delayMs);
    }

    if (petSelectEl) {
        petSelectEl.addEventListener('change', function () {
            const selectedId = Number(petSelectEl.value);
            const pets = window.PAWCARE_USER_PETS || [];
            const pet = pets.find(p => p.id === selectedId);
            if (pet) {
                speciesEl.value = pet.species;
                weightEl.value = String(pet.weightKg);
                coatEl.value = pet.coat;
            }
            scheduleQuote(0);
        });
    }

    // Nếu người dùng tự sửa loài/cân nặng/lông sau khi chọn bé -> chuyển về chế độ nhập thủ công
    [speciesEl, weightEl, coatEl].forEach(el => {
        el.addEventListener('change', function () {
            if (petSelectEl && petSelectEl.value) {
                petSelectEl.value = '';
            }
        });
    });

    serviceEl.addEventListener('change', () => scheduleQuote(0));
    speciesEl.addEventListener('change', () => scheduleQuote(0));
    coatEl.addEventListener('change', () => scheduleQuote(0));
    weightEl.addEventListener('input', () => scheduleQuote(300));
})();