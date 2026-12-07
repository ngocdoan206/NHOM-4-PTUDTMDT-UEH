
// PawCare - effects.js
// Issue #112: Hero carousel

document.addEventListener("DOMContentLoaded", () => {
  const carousel = document.querySelector(".hero-carousel");

  if (!carousel) return;

  const slides = carousel.querySelectorAll(".hero-slide");
  const dots = carousel.querySelectorAll(".hero-dot");
  const prev = carousel.querySelector(".hero-prev");
  const next = carousel.querySelector(".hero-next");
  const pause = carousel.querySelector(".hero-pause");
  const controls = carousel.querySelector(".hero-controls");

  if (slides.length < 2 || !controls || !prev || !next || !pause) return;

  const reducedMotion = window.matchMedia(
    "(prefers-reduced-motion: reduce)"
  );

  let currentIndex = 0;
  let timer = null;
  let userPaused = reducedMotion.matches;
  let hovered = false;
  let focused = false;

  // Hiển thị slide theo vị trí
  function showSlide(index) {
    currentIndex = (index + slides.length) % slides.length;

    slides.forEach((slide, i) => {
      slide.hidden = i !== currentIndex;
    });

    dots.forEach((dot, i) => {
      dot.classList.toggle("is-active", i === currentIndex);

      if (i === currentIndex) {
        dot.setAttribute("aria-current", "true");
      } else {
        dot.removeAttribute("aria-current");
      }
    });
  }

  // Dừng tự động chuyển slide
  function stopAutoPlay() {
    clearInterval(timer);
    timer = null;
  }

  // Tự động chuyển sau 6 giây
  function startAutoPlay() {
    stopAutoPlay();

    if (
      reducedMotion.matches ||
      userPaused ||
      hovered ||
      focused ||
      document.hidden
    ) return;

    timer = setInterval(() => {
      showSlide(currentIndex + 1);
    }, 6000);
  }

  function updatePauseButton() {
    pause.disabled = reducedMotion.matches;
    pause.textContent = userPaused ? "▶" : "Ⅱ";

    pause.setAttribute(
      "aria-label",
      userPaused
        ? "Bật tự động chuyển slide"
        : "Dừng tự động chuyển slide"
    );
  }

  // Nút chuyển slide
  prev.addEventListener("click", () => {
    showSlide(currentIndex - 1);
    startAutoPlay();
  });

  next.addEventListener("click", () => {
    showSlide(currentIndex + 1);
    startAutoPlay();
  });

  dots.forEach((dot, index) => {
    dot.addEventListener("click", () => {
      showSlide(index);
      startAutoPlay();
    });
  });

  // Nút tạm dừng
  pause.addEventListener("click", () => {
    userPaused = !userPaused;
    updatePauseButton();
    startAutoPlay();
  });

  // Tạm dừng khi rê chuột
  carousel.addEventListener("mouseenter", () => {
    hovered = true;
    stopAutoPlay();
  });

  carousel.addEventListener("mouseleave", () => {
    hovered = false;
    startAutoPlay();
  });

  // Tạm dừng khi thao tác bằng bàn phím
  carousel.addEventListener("focusin", () => {
    focused = true;
    stopAutoPlay();
  });

  carousel.addEventListener("focusout", (event) => {
    if (!carousel.contains(event.relatedTarget)) {
      focused = false;
      startAutoPlay();
    }
  });

  // Không tự động chạy khi người dùng giảm chuyển động
  reducedMotion.addEventListener("change", () => {
    userPaused = true;
    updatePauseButton();
    startAutoPlay();
  });

  // Không chạy khi người dùng chuyển tab
  document.addEventListener("visibilitychange", startAutoPlay);

  // Khởi tạo
  controls.hidden = false;
  showSlide(0);
  updatePauseButton();
  startAutoPlay();
});

// ==================================================
// SCROLL REVEAL - ISSUE #112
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
