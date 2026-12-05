using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

public class ProductsController(ICatalogService catalogService) : Controller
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

        return View(await catalogService.SearchAsync(filter, cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var product = await catalogService.GetDetailsAsync(id, cancellationToken);
        if (product == null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("NotFound");
        }
        return View(product);
    }
}
