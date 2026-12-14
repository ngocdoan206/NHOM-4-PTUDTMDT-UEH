// ==================================================
// HIỆN DẦN KHI CUỘN - ISSUE #112
// ==================================================

document.addEventListener("DOMContentLoaded", () => {
  const revealElements =
    document.querySelectorAll(".scroll-reveal");

  if (!revealElements.length) return;

  const reducedMotion = window.matchMedia(
    "(prefers-reduced-motion: reduce)"
  );

  let observer = null;

  function showElement(element) {
    element.classList.remove("reveal-pending");
    element.classList.add("is-visible");
  }

  function initReveal() {
    if (observer) {
      observer.disconnect();
    }

    // Không tạo chuyển động nếu người dùng yêu cầu
    // reduced motion hoặc trình duyệt không hỗ trợ.
    if (
      reducedMotion.matches ||
      !("IntersectionObserver" in window)
    ) {
      revealElements.forEach(showElement);
      return;
    }

    observer = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (entry.isIntersecting) {
            showElement(entry.target);

            // Chỉ chạy hiệu ứng một lần
            observer.unobserve(entry.target);
          }
        });
      },
      {
        threshold: 0.1
      }
    );

    revealElements.forEach((element) => {
      if (element.classList.contains("is-visible")) {
        return;
      }

      element.classList.add(
        "reveal-pending",
        "reveal-ready"
      );

      observer.observe(element);
    });
  }

  // Khi người dùng dùng bàn phím để focus
  // vào nội dung, hiển thị ngay nội dung đó.
  revealElements.forEach((element) => {
    element.addEventListener("focusin", () => {
      showElement(element);

      if (observer) {
        observer.unobserve(element);
      }
    });
  });

  reducedMotion.addEventListener("change", initReveal);

  initReveal();
});
