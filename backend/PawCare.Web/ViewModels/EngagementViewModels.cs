#nullable enable
namespace PawCare.Web.ViewModels
{
    public class ProductCardVm
    {
        public int Id { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal CurrentPrice { get; set; }
        public bool IsPriceFrom { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsService { get; set; }
        public bool IsFavorited { get; set; }
    }

    public class FavoritesPageVm
    {
        public List<ProductCardVm> Favorites { get; set; } = new();
        public List<ProductCardVm> RecentlyViewed { get; set; } = new();
    }
}