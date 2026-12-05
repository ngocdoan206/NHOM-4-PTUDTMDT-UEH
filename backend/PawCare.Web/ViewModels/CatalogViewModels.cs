using PawCare.Web.Models;

namespace PawCare.Web.ViewModels;

public class ProductCardViewModel
{
    public int Id { get; init; }
    public string Name { get; init; }
    public string ImageUrl { get; init; }
    public string CategoryName { get; init; }
    public ItemType Type { get; init; }
    public bool IsPriceFrom { get; init; }
    public decimal Price { get; init; }
    public decimal CurrentPrice { get; init; }
    public int DiscountPercent { get; init; }
    public double AverageRating { get; init; }
    public int ReviewCount { get; init; }
}

public class CatalogFilterViewModel
{
    public string Q { get; set; }
    public List<ItemType> Types { get; set; } = [];
    public List<int> CategoryIds { get; set; } = [];
    public List<string> PriceRanges { get; set; } = [];
    public List<PetSpecies> Species { get; set; } = [];
    public List<int> Ratings { get; set; } = [];
    public string Sort { get; set; } = "name-asc";
}

public class CatalogIndexViewModel
{
    public CatalogFilterViewModel Filter { get; init; } = new();
    public IReadOnlyList<ProductCardViewModel> Products { get; init; } = [];
    public IReadOnlyList<Category> Categories { get; init; } = [];
    public int ResultCount => Products.Count;
}

public class PriceReferenceRowViewModel
{
    public string Description { get; init; }
    public decimal Amount { get; init; }
}

public class ProductDetailsViewModel
{
    public ProductCardViewModel Card { get; init; }
    public string Description { get; init; }
    public string Sku { get; init; }
    public PetSpecies? Species { get; init; }
    public int? DurationMinutes { get; init; }
    public int? Stock { get; init; }
    public int LowStockThreshold { get; init; }
    public bool IsLowStock { get; init; }
    public IReadOnlyList<string> Images { get; init; } = [];
    public IReadOnlyList<PriceReferenceRowViewModel> PriceReferences { get; init; } = [];
    public IReadOnlyList<ProductCardViewModel> RelatedProducts { get; init; } = [];
}

public class HomeViewModel
{
    public IReadOnlyList<Banner> Banners { get; init; } = [];
    public IReadOnlyList<ProductCardViewModel> FeaturedServices { get; init; } = [];
    public IReadOnlyList<ProductCardViewModel> FeaturedProducts { get; init; } = [];
}

public class CartLineViewModel
{
    public int CartItemId { get; init; }
    public int ProductId { get; init; }
    public string Name { get; init; }
    public string ImageUrl { get; init; }
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal LineTotal { get; init; }
    public bool IsAvailable { get; init; }
}

public class CartViewModel
{
    public IReadOnlyList<CartLineViewModel> Items { get; init; } = [];
    public decimal Total { get; init; }
}
