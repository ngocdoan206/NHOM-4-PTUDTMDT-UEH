using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Web.Controllers;

public class HomeController(ICatalogService catalog) : Controller
{
    // Trang chủ (F19): banner, flash sale, dịch vụ hot, sản phẩm bán chạy, báo giá nhanh, feedback
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await catalog.GetHomeAsync(cancellationToken));
    }

    public IActionResult About()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
