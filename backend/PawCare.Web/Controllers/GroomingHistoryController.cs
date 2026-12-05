using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;

namespace PawCare.Web.Controllers;

// F21: khách xem phiếu kết quả trong lịch sử làm đẹp của từng bé. Chỉ chủ của bé mới xem được.
[Authorize]
public class GroomingHistoryController(ApplicationDbContext db) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    // Danh sách bé của khách; chỉ có một bé thì vào thẳng lịch sử của bé đó
    public async Task<IActionResult> Index()
    {
        var pets = await db.Pets.Where(p => p.OwnerId == UserId && p.IsActive).OrderBy(p => p.Name).AsNoTracking().ToListAsync();
        if (pets.Count == 1) return RedirectToAction(nameof(Pet), new { id = pets[0].Id });
        return View(pets);
    }

    // Lịch sử làm đẹp của một bé
    public async Task<IActionResult> Pet(int id)
    {
        // Kiểm tra quyền sở hữu: bé của người khác trả 404 như không tồn tại (chống IDOR)
        var pet = await db.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == UserId);
        if (pet == null) return NotFound();

        var appointments = await db.Appointments
            .Include(a => a.Service).Include(a => a.Groomer).Include(a => a.Report)
            .Where(a => a.PetId == id && (a.Status == OrderStatus.HoanTat || a.Status == OrderStatus.SanSangDon || a.Report != null))
            .OrderByDescending(a => a.StartAt)
            .AsNoTracking()
            .ToListAsync();

        // Các dịch vụ cùng một đơn gộp thành một buổi; phiếu nằm ở dịch vụ cuối của buổi
        var sessions = appointments
            .GroupBy(a => a.OrderId)
            .Select(g => new GroomingSessionItem
            {
                Date = g.Min(a => a.StartAt),
                Services = string.Join(" + ", g.OrderBy(a => a.StartAt).Select(a => a.Service.Name)),
                GroomerName = g.First().Groomer.Name,
                Report = g.Select(a => a.Report).FirstOrDefault(r => r != null)
            })
            .OrderByDescending(s => s.Date)
            .ToList();

        ViewBag.Pet = pet;
        return View(sessions);
    }
}
