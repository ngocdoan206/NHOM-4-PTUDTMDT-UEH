using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Web.Controllers;

public class QuoteController(IPricingService pricingService) : Controller
{
    [HttpGet("/BaoGia")]
    public async Task<IActionResult> Index(
        int? serviceId,
        int? petId,
        PetSpecies? species,
        decimal? weightKg,
        CoatLength? coat)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var services = await pricingService.GetActiveServicesAsync();
        var userPets = userId != null
            ? await pricingService.GetUserPetsForQuoteAsync(userId)
            : new List<PetQuickSelectDto>();

        var defaultServiceId = serviceId ?? services.FirstOrDefault()?.Id ?? 0;
        var selectedPet = petId.HasValue ? userPets.FirstOrDefault(p => p.Id == petId.Value) : null;

        var input = new QuoteRequestDto
        {
            ServiceId = defaultServiceId,
            PetId = selectedPet?.Id,
            Species = selectedPet?.Species ?? species ?? PetSpecies.Cho,
            WeightKg = selectedPet?.WeightKg ?? (weightKg is >= 0.1m and <= 100m ? weightKg.Value : 5.0m),
            Coat = selectedPet?.Coat ?? coat ?? CoatLength.Ngan
        };

        QuoteResultDto initialQuote = null;
        if (defaultServiceId > 0)
        {
            initialQuote = await pricingService.CalculateQuoteAsync(input, userId);
        }

        var vm = new QuotePageViewModel
        {
            Input = input,
            InitialQuote = initialQuote,
            IsAuthenticated = User.Identity?.IsAuthenticated ?? false,
            UserPets = userPets,
            Services = services.Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = s.IsPriceFrom
                    ? $"{s.Name} (từ {s.CurrentPrice(DateTime.Now):N0} ₫)"
                    : $"{s.Name} ({s.CurrentPrice(DateTime.Now):N0} ₫ – giá cố định)",
                Selected = s.Id == defaultServiceId
            }).ToList()
        };

        return View(vm);
    }

    [HttpGet("/BaoGia/Tinh")]
    [HttpPost("/BaoGia/Tinh")]
    public async Task<IActionResult> Tinh([FromQuery] QuoteRequestDto queryInput, [FromBody] QuoteRequestDto bodyInput)
    {
        var request = bodyInput ?? queryInput;

        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault() ?? "Dữ liệu đầu vào không hợp lệ.";

            return BadRequest(new QuoteResultDto
            {
                Success = false,
                ErrorMessage = firstError
            });
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var result = await pricingService.CalculateQuoteAsync(request, userId);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }
}