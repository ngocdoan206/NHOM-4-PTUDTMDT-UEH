using System.ComponentModel.DataAnnotations;
using PawCare.Web.Models;

namespace PawCare.Web.ViewModels;

// ==================== F03: HỒ SƠ THÚ CƯNG ====================

public class PetListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; }
    public PetSpecies Species { get; set; }
    public string Breed { get; set; }
    public decimal WeightKg { get; set; }
    public CoatLength Coat { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string AgeDisplay { get; set; }
    public string Note { get; set; }
}

public class PetFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên bé.")]
    [StringLength(50, ErrorMessage = "Tên bé tối đa 50 ký tự.")]
    [Display(Name = "Tên bé")]
    public string Name { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn loài.")]
    [Display(Name = "Loài")]
    public PetSpecies Species { get; set; } = PetSpecies.Cho;

    [StringLength(50, ErrorMessage = "Tên giống tối đa 50 ký tự.")]
    [Display(Name = "Giống")]
    public string Breed { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập cân nặng của bé.")]
    [Range(1, 70, ErrorMessage = "Cân nặng phải nằm trong khoảng từ 1 đến 70 kg.")]
    [Display(Name = "Cân nặng (kg)")]
    public decimal? WeightKg { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn độ dài lông.")]
    [Display(Name = "Độ dài lông")]
    public CoatLength Coat { get; set; } = CoatLength.Ngan;

    [Display(Name = "Ngày sinh")]
    public DateOnly? BirthDate { get; set; }

    [StringLength(500, ErrorMessage = "Lưu ý tối đa 500 ký tự.")]
    [Display(Name = "Lưu ý chăm sóc")]
    public string Note { get; set; }

    public List<string> SuggestedBreeds { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enum.IsDefined(typeof(PetSpecies), Species))
        {
            yield return new ValidationResult("Loài thú cưng không hợp lệ.", [nameof(Species)]);
        }

        if (!Enum.IsDefined(typeof(CoatLength), Coat))
        {
            yield return new ValidationResult("Độ dài lông không hợp lệ.", [nameof(Coat)]);
        }

        if (BirthDate.HasValue && BirthDate.Value > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult("Ngày sinh không được lớn hơn ngày hiện tại.", [nameof(BirthDate)]);
        }
    }
}

// ==================== F07: BÁO GIÁ TỰ ĐỘNG ====================

public class QuotePageViewModel
{
    public int? SelectedServiceId { get; set; }
    public PetSpecies SelectedSpecies { get; set; } = PetSpecies.Cho;
    public decimal WeightKg { get; set; } = 5;
    public CoatLength SelectedCoat { get; set; } = CoatLength.Ngan;
    public int? SelectedPetId { get; set; }

    public bool IsAuthenticated { get; set; }
    public List<QuoteServiceOption> Services { get; set; } = new();
    public List<PetListItemViewModel> UserPets { get; set; } = new();
    public QuoteBreakdownResult InitialQuote { get; set; }
}

public class QuoteServiceOption
{
    public int Id { get; set; }
    public string Sku { get; set; }
    public string Name { get; set; }
    public string CategoryName { get; set; }
    public PetSpecies? Species { get; set; }
    public decimal OriginalPrice { get; set; }
    public decimal AppliedPrice { get; set; }
    public bool IsOnSale { get; set; }
    public int DiscountPercent { get; set; }
    public int SurchargeMultiplier { get; set; }
    public int? DurationMinutes { get; set; }
}

public class QuoteBreakdownResult
{
    public bool Success { get; set; }
    public string ErrorMessage { get; set; }

    public int ServiceId { get; set; }
    public string ServiceName { get; set; }
    public int? DurationMinutes { get; set; }

    public decimal OriginalPrice { get; set; }
    public decimal AppliedServicePrice { get; set; }
    public bool IsOnSale { get; set; }
    public int DiscountPercent { get; set; }

    public int SurchargeMultiplier { get; set; }
    public bool IsFixedPrice => SurchargeMultiplier == 0;

    // Phụ thu cân nặng/lông đã nhân SurchargeMultiplier; phụ thu mèo cộng cố định, không nhân hệ số
    public decimal WeightCoatSurcharge { get; set; }
    public string WeightCoatRuleLabel { get; set; }

    public decimal CatSurcharge { get; set; }
    public decimal TotalPrice { get; set; }
}