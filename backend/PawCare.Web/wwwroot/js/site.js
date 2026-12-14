// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Chặn giá trị số lượng nhập tay vượt mức tồn kho đang hiển thị.
document.addEventListener("change", function (event) {
  const sort = event.target.closest("#catalog-sort");
  if (sort) {
    sort.form?.requestSubmit();
    return;
  }

  const quantity = event.target.closest("#quantity");
  if (!quantity) return;

  const min = Number(quantity.min || 1);
  const max = Number(quantity.max || 99);
  const value = Number.parseInt(quantity.value, 10);
  quantity.value = String(Number.isFinite(value) ? Math.min(max, Math.max(min, value)) : min);
});

// Header: bảng ☰ (menu chính), bảng 🔍 (ô tìm kiếm) và menu tài khoản.
// - Nút có data-header-toggle mở/đóng phần tử có id ghi trong aria-controls, cập nhật aria-expanded.
// - Menu tài khoản là details/summary nên vẫn mở được bằng bàn phím khi không có JS.
// - Bấm ra ngoài hoặc nhấn Esc thì đóng; Esc trả focus về nút đã mở.
(function () {
  document.documentElement.classList.add("js");

  const toggles = Array.from(document.querySelectorAll("[data-header-toggle]"));
  const accountMenus = Array.from(document.querySelectorAll("[data-account-menu]"));
  const panelOf = (button) => document.getElementById(button.getAttribute("aria-controls"));

  function closeToggle(button, returnFocus) {
    const panel = panelOf(button);
    if (!panel || button.getAttribute("aria-expanded") !== "true") return;
    button.setAttribute("aria-expanded", "false");
    panel.classList.remove("is-open");
    if (returnFocus) button.focus();
  }

  function closeAccount(menu, returnFocus) {
    if (!menu.open) return;
    menu.open = false;
    if (returnFocus) menu.querySelector("summary")?.focus();
  }

  function closeAll(except) {
    toggles.forEach((button) => { if (button !== except) closeToggle(button, false); });
    accountMenus.forEach((menu) => { if (menu !== except) closeAccount(menu, false); });
  }

  toggles.forEach((button) => {
    button.addEventListener("click", () => {
      const panel = panelOf(button);
      if (!panel) return;
      if (button.getAttribute("aria-expanded") === "true") {
        closeToggle(button, false);
        return;
      }
      closeAll(button);
      button.setAttribute("aria-expanded", "true");
      panel.classList.add("is-open");
      // Mở ô tìm kiếm thì đưa con trỏ vào ô nhập luôn
      if (panel.matches("form")) panel.querySelector("input")?.focus();
    });
  });

  accountMenus.forEach((menu) => {
    menu.addEventListener("toggle", () => { if (menu.open) closeAll(menu); });
  });

  // Bấm ra ngoài phần đang mở (và ngoài nút mở nó) thì đóng
  document.addEventListener("click", (event) => {
    toggles.forEach((button) => {
      const panel = panelOf(button);
      if (panel && !panel.contains(event.target) && !button.contains(event.target)) closeToggle(button, false);
    });
    accountMenus.forEach((menu) => { if (!menu.contains(event.target)) closeAccount(menu, false); });
  });

  document.addEventListener("keydown", (event) => {
    if (event.key !== "Escape") return;
    toggles.forEach((button) => closeToggle(button, true));
    accountMenus.forEach((menu) => closeAccount(menu, true));
  });

  // Ô tìm kiếm nằm trong bảng ☰ (dưới 1280px) và là bảng riêng của 🔍 (từ 1280px).
  // Đổi khổ màn hình thì đóng hết để không còn trạng thái lệch.
  window.matchMedia("(min-width: 1280px)").addEventListener("change", () => closeAll(null));
})();

// F23: Xử lý bấm nút yêu thích (trái tim)
document.addEventListener("submit", async function (e) {
    const form = e.target.closest("form[data-fav-form]");
    if (!form) return;

    e.preventDefault();
    const btn = form.querySelector(".btn-fav");
    if (!btn || btn.disabled) return;

    btn.disabled = true;
    try {
        const response = await fetch(form.action, {
            method: "POST",
            body: new FormData(form),
            headers: {
                "X-Requested-With": "XMLHttpRequest",
                "Accept": "application/json"
            }
        });

        if (response.redirected) {
            window.location.href = response.url;
            return;
        }

        if (response.ok) {
            const data = await response.json();
            btn.classList.toggle("is-favorited", data.isFavorited);
            btn.setAttribute("aria-pressed", data.isFavorited ? "true" : "false");
            btn.textContent = data.isFavorited ? "♥" : "♡";
        }
    } catch {
        form.submit(); // Fallback về submit thường nếu fetch lỗi
    } finally {
        btn.disabled = false;
    }
});

// Chống bấm hai lần (data-mot-lan): form khóa nút sau khi gửi, liên kết bỏ qua lần bấm thứ hai
document.addEventListener("submit", function (e) {
    const form = e.target.closest("form[data-mot-lan]");
    if (!form || e.defaultPrevented) return;
    if (form.dataset.dangGui) { e.preventDefault(); return; }
    form.dataset.dangGui = "1";
    setTimeout(function () { form.querySelectorAll("button[type=submit]").forEach(function (b) { b.disabled = true; }); }, 0);
});
document.addEventListener("click", function (e) {
    const a = e.target.closest("a[data-mot-lan]");
    if (!a) return;
    if (a.getAttribute("aria-disabled") === "true") { e.preventDefault(); return; }
    a.setAttribute("aria-disabled", "true");
});
// Quay lại bằng nút Back (trang lấy từ bộ nhớ đệm) thì mở khóa lại
window.addEventListener("pageshow", function (e) {
    if (!e.persisted) return;
    document.querySelectorAll("form[data-dang-gui]").forEach(function (f) {
        delete f.dataset.dangGui;
        f.querySelectorAll("button[type=submit]").forEach(function (b) { b.disabled = false; });
    });
    document.querySelectorAll("a[data-mot-lan]").forEach(function (a) { a.removeAttribute("aria-disabled"); });
});
