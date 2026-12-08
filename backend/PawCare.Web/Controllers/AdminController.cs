using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Data;
using PawCare.Web.Services;

namespace PawCare.Web.Controllers;

[Authorize(Roles = SeedData.AdminRole)]
[Route("Admin")]
public class AdminController(IDashboardService dashboardService) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string period = "day", DateOnly? date = null)
    {
        var anchor = date ?? DateOnly.FromDateTime(PawCare.Web.Services.BookingRules.Now().Date);
        var vm = await dashboardService.GetDashboardAsync(period, anchor);
        return View(vm);
    }

    [HttpGet("DashboardData")]
    public async Task<IActionResult> DashboardData(string period = "day", DateOnly? date = null)
    {
        var anchor = date ?? DateOnly.FromDateTime(PawCare.Web.Services.BookingRules.Now().Date);
        var vm = await dashboardService.GetDashboardAsync(period, anchor);
        return Ok(vm);
    }
}