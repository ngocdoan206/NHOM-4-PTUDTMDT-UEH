using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace PawCare.Web.Models;

// Hồ sơ thú cưng của chủ nuôi (F03), là đầu vào cho báo giá (F07) và lộ trình chăm sóc (F22)
public class Pet
{
    public int Id { get; set; }

    [Required]
    public string OwnerId { get; set; }
    public ApplicationUser Owner { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; }

    public PetSpecies Species { get; set; }

    [StringLength(50)]
    public string Breed { get; set; }

    [Precision(5, 2), Range(1, 70,ErrorMessage = "Cân nặng phải từ 1 đến 70 kg.")]
    public decimal WeightKg { get; set; }

    public CoatLength Coat { get; set; }

    // Tuổi lúc ghi hồ sơ (tháng, 0–360) và ngày ghi; tuổi hiện tại = số tháng này + số tháng đã trôi qua kể từ ngày ghi
    [Range(0, 360)]
    public int? AgeMonthsAtRecord { get; set; }
    public DateOnly? AgeRecordedOn { get; set; }

    [StringLength(500)]
    public string Note { get; set; }          // Lưu ý của chủ: dị ứng, nhát người...

    public bool IsActive { get; set; } = true; // "Xóa" hồ sơ = ẩn, để không mất lịch sử lịch hẹn cũ
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

// Chu kỳ chăm sóc tham khảo theo giống, dùng để đề xuất lộ trình (F22)
public class BreedCareCycle
{
    public int Id { get; set; }
    public PetSpecies Species { get; set; }

    [Required, StringLength(50)]
    public string Breed { get; set; }

    public int GroomingCycleDays { get; set; } // Ví dụ Poodle: cắt tỉa mỗi 21–28 ngày
    public int BathCycleDays { get; set; }

    [StringLength(300)]
    public string Note { get; set; }
}
