// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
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