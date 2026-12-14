// Gợi ý kết quả khi gõ ở ô tìm kiếm trên header. Máy chủ trả JSON (/Products/GoiY);
// mọi chữ từ máy chủ và từ người dùng đều chèn bằng textContent nên không chạy được mã.
(function () {
  const form = document.getElementById("header-search");
  const input = document.getElementById("search-input");
  if (!form || !input || !form.dataset.goiY) return;

  const list = document.createElement("ul");
  list.id = "goi-y-list";
  list.className = "goi-y";
  list.setAttribute("role", "listbox");
  list.setAttribute("aria-label", "Gợi ý tìm kiếm");
  list.hidden = true;
  form.appendChild(list);

  input.setAttribute("role", "combobox");
  input.setAttribute("aria-autocomplete", "list");
  input.setAttribute("aria-controls", list.id);
  input.setAttribute("aria-expanded", "false");
  input.setAttribute("autocomplete", "off");
  input.maxLength = 50;

  let timer = 0;
  let request = null;   // yêu cầu đang chạy, hủy khi người dùng gõ tiếp
  let active = -1;      // mục đang chọn bằng ↑ ↓; -1 là chưa chọn

  // Bỏ dấu từng ký tự để vị trí trong chuỗi bỏ dấu trùng với vị trí trong tên gốc
  const boDau = (s) => Array.from(s.normalize("NFC"),
    (c) => c.normalize("NFD")[0].replace(/[đĐ]/, "d").toLowerCase()).join("");

  function el(tag, className, text) {
    const e = document.createElement(tag);
    if (className) e.className = className;
    if (text) e.textContent = text;
    return e;
  }

  // Tên mặt hàng, in đậm phần khớp với từ khóa
  function tenDam(ten, q) {
    const span = el("span", "goi-y-ten");
    const chu = Array.from(ten.normalize("NFC"));
    const i = boDau(ten).indexOf(boDau(q));
    if (i < 0) { span.textContent = ten; return span; }
    const n = Array.from(boDau(q)).length;
    span.append(chu.slice(0, i).join(""), el("mark", "", chu.slice(i, i + n).join("")), chu.slice(i + n).join(""));
    return span;
  }

  function option(url, className) {
    const li = el("li", className);
    li.setAttribute("role", "option");
    li.setAttribute("aria-selected", "false");
    li.id = "goi-y-" + list.children.length;
    li.dataset.url = url;
    list.appendChild(li);
    return li;
  }

  function close() {
    clearTimeout(timer);
    request?.abort();
    list.hidden = true;
    active = -1;
    input.setAttribute("aria-expanded", "false");
    input.removeAttribute("aria-activedescendant");
  }

  function show(items, q) {
    list.replaceChildren();
    active = -1;
    input.removeAttribute("aria-activedescendant");
    const tatCa = form.getAttribute("action") + "?q=" + encodeURIComponent(q);

    items.forEach((m) => {
      const li = option(m.url, "");
      if (m.anh) {
        const img = el("img");
        img.src = m.anh;
        img.alt = "";
        li.appendChild(img);
      }
      const chu = el("span", "goi-y-chu");
      chu.append(tenDam(m.ten, q), el("span", "goi-y-loai", m.loai));
      li.append(chu, el("span", "goi-y-gia", m.gia));
    });

    option(tatCa, "goi-y-tat-ca").textContent = items.length
      ? `Xem tất cả kết quả cho “${q}”`
      : "Không tìm thấy, nhấn Enter để tìm tất cả";

    list.hidden = false;
    input.setAttribute("aria-expanded", "true");
  }

  async function load(q) {
    request?.abort();
    request = new AbortController();
    try {
      const res = await fetch(form.dataset.goiY + "?q=" + encodeURIComponent(q), { signal: request.signal });
      if (res.ok) show(await res.json(), q);
    } catch { /* bị hủy hoặc mất mạng: bỏ qua, Enter vẫn tìm như cũ */ }
  }

  function select(i) {
    const options = list.children;
    if (active >= 0) options[active]?.setAttribute("aria-selected", "false");
    active = (i + options.length) % options.length;
    options[active].setAttribute("aria-selected", "true");
    options[active].scrollIntoView({ block: "nearest" });
    input.setAttribute("aria-activedescendant", options[active].id);
  }

  input.addEventListener("input", () => {
    clearTimeout(timer);
    request?.abort();
    const q = input.value.trim().slice(0, 50);
    if (q.length < 2) { close(); return; }
    timer = setTimeout(() => load(q), 250);
  });

  input.addEventListener("keydown", (e) => {
    if (e.isComposing) return;   // đang gõ tiếng Việt bằng bộ gõ
    if (list.hidden) return;
    if (e.key === "ArrowDown" || e.key === "ArrowUp") {
      e.preventDefault();
      select(active < 0 && e.key === "ArrowUp" ? -1 : active + (e.key === "ArrowDown" ? 1 : -1));
    } else if (e.key === "Enter" && active >= 0) {
      e.preventDefault();
      window.location.href = list.children[active].dataset.url;
    } else if (e.key === "Escape") {
      // Esc lần đầu chỉ đóng gợi ý, chưa đóng menu ☰ / bảng tìm kiếm (site.js)
      e.preventDefault();
      e.stopPropagation();
      close();
    }
  });

  // mousedown: giữ con trỏ trong ô nhập khi bấm vào gợi ý
  list.addEventListener("mousedown", (e) => e.preventDefault());
  list.addEventListener("click", (e) => {
    const li = e.target.closest("[role=option]");
    if (li) window.location.href = li.dataset.url;
  });

  document.addEventListener("click", (e) => { if (!form.contains(e.target)) close(); });
  input.addEventListener("blur", close);
})();
