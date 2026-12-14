// Trang nội dung và chân trang (Bước 6a). Không có JS thì mọi câu hỏi và cột chân trang vẫn xem được.
(function () {
  // Ô tìm nhanh ở trang FAQ: lọc ngay khi gõ, không phân biệt hoa thường và dấu tiếng Việt
  const o = document.getElementById("faq-tim");
  if (o) {
    const boDau = (s) => s.toLowerCase().normalize("NFD").replace(/[̀-ͯ]/g, "")
      .replace(/đ/g, "d").replace(/\s+/g, " ").trim();
    const nhom = Array.from(document.querySelectorAll(".faq-nhom")).map((phan) => ({
      phan,
      cau: Array.from(phan.querySelectorAll(".faq-item")).map((el) => ({ el, chu: boDau(el.textContent) }))
    }));
    const trong = document.getElementById("faq-trong");

    const loc = () => {
      const tu = boDau(o.value);
      let tong = 0;
      nhom.forEach(({ phan, cau }) => {
        let con = 0;
        cau.forEach(({ el, chu }) => {
          el.hidden = !chu.includes(tu);
          if (!el.hidden) con++;
        });
        phan.hidden = con === 0;
        tong += con;
      });
      trong.hidden = tong > 0;
    };

    o.addEventListener("input", loc);
    document.getElementById("faq-tim-khung").hidden = false;
    loc();
  }

  // Chân trang: dưới 768px các cột thu lại thành accordion, từ 768px luôn mở và không bấm đóng được
  const cot = Array.from(document.querySelectorAll(".chan-muc"));
  const hep = window.matchMedia("(max-width: 767px)");
  const apDung = () => cot.forEach((muc) => {
    muc.open = !hep.matches;
    const nut = muc.querySelector("summary");
    if (hep.matches) nut.removeAttribute("tabindex");
    else nut.setAttribute("tabindex", "-1");
  });
  cot.forEach((muc) => muc.querySelector("summary").addEventListener("click", (e) => {
    if (!hep.matches) e.preventDefault();
  }));
  hep.addEventListener("change", apDung);
  apDung();
})();
