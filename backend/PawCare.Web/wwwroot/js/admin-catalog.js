// F13 - Xử lý tương tác giao diện Quản lý Dịch vụ & Sản phẩm (Admin)
document.addEventListener("DOMContentLoaded", () => {
  // 1. Hộp thoại xác nhận Ẩn / Hiện trên trang danh sách
  const toggleButtons = document.querySelectorAll(".js-toggle-active-btn");
  const modalEl = document.getElementById("confirmToggleModal");
  if (toggleButtons.length > 0 && modalEl && typeof bootstrap !== "undefined") {
    const confirmModal = new bootstrap.Modal(modalEl);
    const msgEl = document.getElementById("confirmToggleMessage");
    const formEl = document.getElementById("confirmToggleForm");

    toggleButtons.forEach((btn) => {
      btn.addEventListener("click", () => {
        const id = btn.getAttribute("data-id");
        const name = btn.getAttribute("data-name");
        const isActive = btn.getAttribute("data-active") === "true";

        formEl.action = `/Admin/SanPhamDichVu/DoiTrangThai/${id}`;
        msgEl.textContent = isActive
          ? `Bạn có chắc muốn ẨN "${name}"? Mặt hàng này sẽ không còn hiển thị cho khách hàng nhưng dữ liệu đơn hàng cũ vẫn được giữ nguyên.`
          : `Bạn có muốn HIỂN THỊ LẠI "${name}" trên website cho khách hàng không?`;

        confirmModal.show();
      });
    });
  }

  // 2. Xem trước ảnh đại diện trước khi lưu
  const imageInput = document.getElementById("ImageFileInput");
  const imagePreview = document.getElementById("ImagePreview");
  const imageClientError = document.getElementById("ImageClientError");
  const allowedTypes = ["image/jpeg", "image/png", "image/webp"];
  const maxBytes = 5 * 1024 * 1024;

  if (imageInput && imagePreview) {
    imageInput.addEventListener("change", () => {
      if (imageClientError) {
        imageClientError.textContent = "";
        imageClientError.classList.add("d-none");
      }

      const file = imageInput.files && imageInput.files[0];
      if (!file) return;

      if (!allowedTypes.includes(file.type)) {
        if (imageClientError) {
          imageClientError.textContent = "Định dạng không hỗ trợ. Vui lòng chọn ảnh JPG, PNG hoặc WEBP.";
          imageClientError.classList.remove("d-none");
        }
        imageInput.value = "";
        return;
      }

      if (file.size > maxBytes) {
        if (imageClientError) {
          imageClientError.textContent = "Dung lượng ảnh vượt quá 5 MB. Vui lòng chọn ảnh nhẹ hơn.";
          imageClientError.classList.remove("d-none");
        }
        imageInput.value = "";
        return;
      }

      const objectUrl = URL.createObjectURL(file);
      imagePreview.src = objectUrl;
      imagePreview.onload = () => URL.revokeObjectURL(objectUrl);
    });
  }

  // 3. Chuyển đổi các trường nhập khi thêm mới Dịch vụ vs Sản phẩm
  const typeSelect = document.getElementById("ItemTypeSelect");
  const categorySelect = document.getElementById("CategorySelect");
  const hiddenServiceCats = document.getElementById("HiddenServiceCategories");
  const hiddenProductCats = document.getElementById("HiddenProductCategories");
  const priceLabel = document.getElementById("PriceLabel");
  const serviceBlocks = document.querySelectorAll(".js-service-only");
  const productBlocks = document.querySelectorAll(".js-product-only");

  if (typeSelect && categorySelect && hiddenServiceCats && hiddenProductCats) {
    typeSelect.addEventListener("change", () => {
      const isService = typeSelect.value === "1";

      serviceBlocks.forEach((el) => el.classList.toggle("d-none", !isService));
      productBlocks.forEach((el) => el.classList.toggle("d-none", isService));

      if (priceLabel) {
        priceLabel.textContent = isService
          ? "Giá cơ bản dịch vụ (VNĐ) *"
          : "Giá bán niêm yết (VNĐ) *";
      }

      // Cập nhật danh sách danh mục tương ứng
      const sourceOptions = isService ? hiddenServiceCats.options : hiddenProductCats.options;
      categorySelect.innerHTML = '<option value="">-- Chọn danh mục --</option>';
      Array.from(sourceOptions).forEach((opt) => {
        const cloned = document.createElement("option");
        cloned.value = opt.value;
        cloned.textContent = opt.textContent;
        categorySelect.appendChild(cloned);
      });
    });
  }

  // 4. Trạng thái loading khi bấm Lưu biểu mẫu
  const catalogForm = document.getElementById("admin-catalog-form");
  const btnSave = document.getElementById("BtnSaveCatalog");
  if (catalogForm && btnSave) {
    catalogForm.addEventListener("submit", () => {
      btnSave.disabled = true;
      btnSave.textContent = "Đang lưu dữ liệu...";
      // Khôi phục nút nếu validation client chặn submit
      setTimeout(() => {
        if (!catalogForm.checkValidity()) {
          btnSave.disabled = false;
          btnSave.textContent = "Lưu dữ liệu";
        }
      }, 300);
    });
  }
});