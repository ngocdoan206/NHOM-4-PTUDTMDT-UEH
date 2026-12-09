using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// F07: Xem báo giá tự động (/BaoGia & /BaoGia/Tinh)
[Route("BaoGia")]
public class QuoteController(
    IPricingService pricingService,
    IPetService petService,
    UserManager<ApplicationUser> userManager) : Controller
{
    // GET: /BaoGia (hỗ trợ nhận sẵn tham số từ khối Báo giá nhanh ở trang chủ)
    [HttpGet("")]
    public async Task<IActionResult> Index(
        int? serviceId = null,
        PetSpecies? species = null,
        decimal? weight = null,
        CoatLength? furLength = null,
        int? petId = null)
    {
        var services = await pricingService.GetActiveServicesForQuoteAsync();
        var userId = userManager.GetUserId(User);
        bool isAuth = !string.IsNullOrEmpty(userId);

        var userPets = isAuth
            ? await petService.GetUserPetsAsync(userId)
            : new List<PetListItemViewModel>();

        int? chosenServiceId = serviceId.HasValue && services.Any(s => s.Id == serviceId.Value)
            ? serviceId.Value
            : services.FirstOrDefault()?.Id;

        var chosenSpecies = species ?? PetSpecies.Cho;
        decimal chosenWeight = (weight.HasValue && weight.Value >= 0.1m && weight.Value <= 100m) ? weight.Value : 5m;
        var chosenCoat = furLength ?? CoatLength.Ngan;
        int? chosenPetId = null;

        if (isAuth && petId.HasValue)
        {
            var ownedPet = userPets.FirstOrDefault(p => p.Id == petId.Value);
            if (ownedPet != null)
            {
                chosenPetId = ownedPet.Id;
                chosenSpecies = ownedPet.Species;
                chosenWeight = ownedPet.WeightKg;
                chosenCoat = ownedPet.Coat;
            }
        }

        QuoteBreakdownResult initialQuote = null;
        if (chosenServiceId.HasValue)
        {
            initialQuote = await pricingService.CalculateServiceQuoteAsync(
                chosenServiceId.Value, chosenSpecies, chosenWeight, chosenCoat);
        }

        var vm = new QuotePageViewModel
        {
            SelectedServiceId = chosenServiceId,
            SelectedSpecies = chosenSpecies,
            WeightKg = chosenWeight,
            SelectedCoat = chosenCoat,
            SelectedPetId = chosenPetId,
            IsAuthenticated = isAuth,
            Services = services,
            UserPets = userPets,
            InitialQuote = initialQuote
        };

        return View(vm);
    }

    // GET: /BaoGia/Tinh?serviceId=1&species=Cho&weight=6.5&furLength=Ngan&petId=2
    [HttpGet("Tinh")]
    public async Task<IActionResult> Tinh(
        [FromQuery] int serviceId,
        [FromQuery] PetSpecies species,
        [FromQuery] decimal weight,
        [FromQuery] CoatLength furLength,
        [FromQuery] int? petId = null)
    {
        if (serviceId <= 0)
            return BadRequest(new { success = false, errorMessage = "Vui lòng chọn dịch vụ cần báo giá." });

        // Nếu truyền petId: bắt buộc đã đăng nhập và đúng chủ sở hữu; sai trả về 404
        if (petId.HasValue)
        {
            var userId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized(new { success = false, errorMessage = "Vui lòng đăng nhập để sử dụng hồ sơ bé." });

            var ownedPet = await petService.GetActiveOwnedPetAsync(petId.Value, userId);
            if (ownedPet == null)
                return NotFound(new { success = false, errorMessage = "Không tìm thấy hồ sơ bé thuộc tài khoản của bạn." });

            // Đồng bộ thông số trực tiếp từ hồ sơ bé ở server để bảo đảm nhất quán
            species = ownedPet.Species;
            weight = ownedPet.WeightKg;
            furLength = ownedPet.Coat;
        }

        var quote = await pricingService.CalculateServiceQuoteAsync(serviceId, species, weight, furLength);
        if (!quote.Success)
            return BadRequest(quote);

        return Ok(quote);
    }
}