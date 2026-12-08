using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers
{
    [Authorize]
    public class FavoritesController : Controller
    {
        private readonly FavoriteService _favoriteService;
        private readonly CatalogService _catalogService;

        public FavoritesController(FavoriteService favoriteService, CatalogService catalogService)
        {
            _favoriteService = favoriteService;
            _catalogService = catalogService;
        }

        [HttpGet("/Favorites")]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var favIds = await _favoriteService.GetOrderedFavoriteProductIdsAsync(userId);
            var recentIds = await _favoriteService.GetRecentProductIdsAsync(userId, take: 8);
            var favSet = favIds.ToHashSet();

            var vm = new FavoritesPageVm
            {
                Favorites = await _catalogService.GetCardsByIdsAsync(favIds, favSet),
                RecentlyViewed = await _catalogService.GetCardsByIdsAsync(recentIds, favSet)
            };

            return View(vm);
        }

        [HttpPost("/Favorites/Toggle")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int productId, string? returnUrl)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            bool isFavorited = await _favoriteService.ToggleFavoriteAsync(userId, productId);

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" ||
                Request.Headers.Accept.Any(a => a != null && a.Contains("application/json")))
            {
                return Json(new { isFavorited, productId });
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction(nameof(Index));
        }
    }
}