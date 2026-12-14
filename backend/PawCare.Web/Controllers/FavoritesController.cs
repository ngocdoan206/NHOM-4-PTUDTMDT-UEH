using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers
{
    // F23: danh sách yêu thích và các mặt hàng đã xem gần đây
    [Authorize]
    public class FavoritesController : Controller
    {
        private readonly FavoriteService _favoriteService;
        private readonly ICatalogService _catalogService;

        public FavoritesController(FavoriteService favoriteService, ICatalogService catalogService)
        {
            _favoriteService = favoriteService;
            _catalogService = catalogService;
        }

        // Hiện mục đã lưu và tối đa 8 mục xem gần nhất
        [HttpGet("/Favorites")]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var favIds = await _favoriteService.GetOrderedFavoriteProductIdsAsync(userId);
            var recentIds = await _favoriteService.GetRecentProductIdsAsync(userId, take: 8);
            var favSet = favIds.ToHashSet();

            var vm = new FavoritesPageVm
            {
                Favorites = await _catalogService.GetCardsByIdsAsync(favIds, favSet, cancellationToken),
                RecentlyViewed = await _catalogService.GetCardsByIdsAsync(recentIds, favSet, cancellationToken)
            };

            return View(vm);
        }

        // Bật hoặc tắt yêu thích. Gọi bằng JavaScript thì trả JSON; không có JavaScript thì quay về trang cũ (chỉ nhận đường dẫn nội bộ).
        [HttpPost("/Favorites/Toggle")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int productId, string? returnUrl)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            bool? isFavorited = await _favoriteService.ToggleFavoriteAsync(userId, productId);

            if (isFavorited is null)
                return NotFound();

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" ||
                Request.Headers.Accept.Any(a => a != null && a.Contains("application/json")))
            {
                return Json(new { isFavorited = isFavorited.Value, productId });
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction(nameof(Index));
        }
    }
}