using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PawCare.Web.Models;

public class QuoteRequestDto
{
    [Required(ErrorMessage = "Vui lòng chọn dịch vụ.")]
    public int ServiceId { get; set; }

    public int? PetId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn loài thú cưng.")]
    public PetSpecies Species { get; set; } = PetSpecies.Cho;

    [Required(ErrorMessage = "Vui lòng nhập cân nặng.")]
    [Range(0.1, 100.0, ErrorMessage = "Cân nặng phải từ 0,1 kg đến 100 kg.")]
    public decimal WeightKg { get; set; } = 5.0m;

    [Required(ErrorMessage = "Vui lòng chọn độ dài lông.")]
    public CoatLength Coat { get; set; } = CoatLength.Ngan;
}

public class QuoteLineItemDto
{
    public string Label { get; set; } = string.Empty;
    public string Note { get; set; }
    public decimal Amount { get; set; }
    public string FormattedAmount => $"{Amount:N0} ₫";
}

public class QuoteResultDto
{
    public bool Success { get; set; }
    public string ErrorMessage { get; set; }

    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int? PetId { get; set; }
    public string PetName { get; set; }
    public PetSpecies Species { get; set; }
    public string SpeciesLabel => Species == PetSpecies.Cho ? "Chó" : "Mèo";
    public decimal WeightKg { get; set; }
    public CoatLength Coat { get; set; }
    public string CoatLabel => Coat == CoatLength.Ngan ? "Lông ngắn" : "Lông dài";
    public int DurationMinutes { get; set; }

    public decimal BasePrice { get; set; }
    public decimal SurchargeTotal { get; set; }
    public decimal TotalPrice { get; set; }
    public string FormattedBasePrice => $"{BasePrice:N0} ₫";
    public string FormattedTotalPrice => $"{TotalPrice:N0} ₫";

    public List<QuoteLineItemDto> Breakdown { get; set; } = new();
}

public class PetQuickSelectDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public PetSpecies Species { get; set; }
    public decimal WeightKg { get; set; }
    public CoatLength Coat { get; set; }
    public string DisplayText => $"{Name} ({(Species == PetSpecies.Cho ? "Chó" : "Mèo")}, {WeightKg:0.##} kg, {(Coat == CoatLength.Ngan ? "lông ngắn" : "lông dài")})";
}

public class QuotePageViewModel
{
    public QuoteRequestDto Input { get; set; } = new();
    public QuoteResultDto InitialQuote { get; set; }
    public List<SelectListItem> Services { get; set; } = new();
    public List<PetQuickSelectDto> UserPets { get; set; } = new();
    public bool IsAuthenticated { get; set; }
}