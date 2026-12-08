#nullable enable
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers
{
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly FavoriteService _favoriteService;
        private readonly CatalogService _catalogService;

        public ProductsController(
            ApplicationDbContext db,
            FavoriteService favoriteService,
            CatalogService catalogService)
        {
            _db = db;
            _favoriteService = favoriteService;
            _catalogService = catalogService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var favSet = await _favoriteService.GetUserFavoriteIdsAsync(userId);
            var now = DateTime.Now;

            var products = await _db.Products
                .Where(p => p.IsActive)
                .OrderBy(p => p.Id)
                .ToListAsync();

            var items = products.Select(p => new ProductCardVm
            {
                Id = p.Id,
                Sku = p.Sku,
                Name = p.Name,
                Price = p.Price,
                CurrentPrice = p.CurrentPrice(now),
                IsPriceFrom = p.IsPriceFrom,
                ImageUrl = p.ImageUrl,
                IsService = p.Type == ItemType.DichVu,
                IsFavorited = favSet.Contains(p.Id)
            }).ToList();

            return View(items);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var product = await _db.Products
                .Include(p => p.Category)
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

            if (product == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(userId))
            {
                await _favoriteService.RecordViewAsync(userId, product.Id);
            }

            var favSet = await _favoriteService.GetUserFavoriteIdsAsync(userId);
            var recentIds = await _favoriteService.GetRecentProductIdsAsync(userId, excludeProductId: product.Id, take: 8);
            var recentlyViewed = await _catalogService.GetCardsByIdsAsync(recentIds, favSet);

            ViewBag.IsFavorited = favSet.Contains(product.Id);
            ViewBag.RecentlyViewed = recentlyViewed;

            return View(product);
        }
    }
}