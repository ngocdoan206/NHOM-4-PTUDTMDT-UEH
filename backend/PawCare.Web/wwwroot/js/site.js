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
