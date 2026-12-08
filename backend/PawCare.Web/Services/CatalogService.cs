#nullable enable
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services
{
    public class CatalogService
    {
        private readonly ApplicationDbContext _db;

        public CatalogService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<List<ProductCardVm>> GetCardsByIdsAsync(IEnumerable<int> ids, HashSet<int> favoriteIds)
        {
            var idList = ids.Distinct().ToList();
            if (idList.Count == 0) return new List<ProductCardVm>();

            var products = await _db.Products
                .Where(p => idList.Contains(p.Id) && p.IsActive)
                .ToListAsync();

            var dict = products.ToDictionary(p => p.Id);
            var now = DateTime.Now;

            return idList
                .Where(id => dict.ContainsKey(id))
                .Select(id =>
                {
                    var p = dict[id];
                    return new ProductCardVm
                    {
                        Id = p.Id,
                        Sku = p.Sku,
                        Name = p.Name,
                        Price = p.Price,
                        CurrentPrice = p.CurrentPrice(now),
                        IsPriceFrom = p.IsPriceFrom,
                        ImageUrl = p.ImageUrl,
                        IsService = p.Type == ItemType.DichVu,
                        IsFavorited = favoriteIds.Contains(p.Id)
                    };
                })
                .ToList();
        }
    }
}