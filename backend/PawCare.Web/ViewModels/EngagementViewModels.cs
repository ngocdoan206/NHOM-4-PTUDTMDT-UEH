
#nullable enable
namespace PawCare.Web.ViewModels
{
    public class FavoritesPageVm
    {
        public List<ProductCardViewModel> Favorites { get; set; } = new();
        public List<ProductCardViewModel> RecentlyViewed { get; set; } = new();
    }
}
