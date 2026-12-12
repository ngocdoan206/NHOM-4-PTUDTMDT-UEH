using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.ViewComponents;

// Menu trái của trang quản trị: mục đang mở và các số đếm trên menu (chỉ đọc)
public class AdminMenuViewComponent(IDashboardService dashboardService) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(string active)
    {
        var counts = await dashboardService.GetAttentionCountsAsync();
        return View(new AdminMenuModel { Active = active ?? "", Counts = counts });
    }
}

public class AdminMenuModel
{
    public string Active { get; set; } = "";
    public AdminAttentionCounts Counts { get; set; } = new();
}
