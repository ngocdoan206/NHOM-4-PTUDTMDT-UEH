using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

public class ProductsController(ICatalogService catalogService, ReviewService reviewService, FavoriteService favoriteService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] CatalogFilterViewModel filter, CancellationToken cancellationToken)
    {
        filter.Types = filter.Types.Where(Enum.IsDefined).Distinct().ToList();
        filter.CategoryIds = filter.CategoryIds.Where(id => id > 0).Distinct().ToList();
        filter.Species = filter.Species.Where(Enum.IsDefined).Distinct().ToList();
        filter.Ratings = filter.Ratings.Where(rating => rating is >= 1 and <= 5).Distinct().ToList();
        filter.PriceRanges = filter.PriceRanges
            .Where(range => CatalogService.ValidPriceRanges.Contains(range, StringComparer.Ordinal))
            .Distinct(StringComparer.Ordinal).ToList();
        if (!CatalogService.ValidSortOptions.Contains(filter.Sort, StringComparer.Ordinal)) filter.Sort = "name-asc";

        var model = await catalogService.SearchAsync(filter, cancellationToken);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(userId))
        {
            var favIds = await favoriteService.GetUserFavoriteIdsAsync(userId);
            foreach (var card in model.Products)
            {
                card.IsFavorited = favIds.Contains(card.Id);
            }
        }

        // Cùng một địa chỉ trả hai dạng (trang đầy đủ hoặc phần lọc + danh sách), nên báo cho bộ nhớ đệm phân biệt theo tiêu đề này
        Response.Headers.Vary = "X-Requested-With";

        // Bộ lọc tự động (shop-catalog.js) chỉ cần phần lọc và danh sách
        if (Request.Headers["X-Requested-With"] == "fetch")
        {
            Response.Headers.CacheControl = "no-store";
            return PartialView("_CatalogLayout", model);
        }

        return View(model);
    }

    // Gợi ý cho ô tìm kiếm (goi-y.js): trả JSON, giá là giá đang áp dụng (đang flash sale thì là giá giảm)
    [HttpGet]
    public async Task<IActionResult> GoiY(string q, CancellationToken cancellationToken)
    {
        var now = BookingRules.Now();
        var ds = await catalogService.SuggestAsync(q, cancellationToken);
        return Json(ds.Select(p => new
        {
            ten = p.Name,
            loai = p.Type == ItemType.DichVu ? "Dịch vụ" : "Sản phẩm",
            gia = (p.IsPriceFrom ? "Từ " : "") + TextHelper.FormatCurrency(p.CurrentPrice(now)),
            anh = string.IsNullOrEmpty(p.ImageUrl) ? null : Url.Content("~/" + p.ImageUrl.TrimStart('~', '/')),
            url = Url.Action(nameof(Details), new { id = p.Id })
        }));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, int? orderId, CancellationToken cancellationToken)
    {
        var product = await catalogService.GetDetailsAsync(id, cancellationToken);
        if (product == null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("NotFound");
        }

        // F18: danh sách đánh giá và trạng thái form của người đang xem (chưa đăng nhập thì userId = null).
        // orderId đến từ nút "★ Đánh giá" ở trang đơn; service chỉ dùng nếu đơn đó còn được đánh giá.
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        product.ReviewSection = await reviewService.GetSectionAsync(userId, id, orderId, cancellationToken);

        // F23: trạng thái yêu thích + ghi lượt xem và nạp "Đã xem gần đây" (tối đa 8)
        if (!string.IsNullOrEmpty(userId))
        {
            await favoriteService.RecordViewAsync(userId, id);
            var favIds = await favoriteService.GetUserFavoriteIdsAsync(userId);
            product.Card.IsFavorited = favIds.Contains(id);
            foreach (var related in product.RelatedProducts)
            {
                related.IsFavorited = favIds.Contains(related.Id);
            }

            var recentIds = await favoriteService.GetRecentProductIdsAsync(userId, excludeProductId: id, take: 8);
            product.RecentlyViewed = await catalogService.GetCardsByIdsAsync(recentIds, favIds, cancellationToken);
        }

        return View(product);
    }
}