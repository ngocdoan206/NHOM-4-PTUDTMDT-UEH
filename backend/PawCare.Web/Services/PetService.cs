using System.Data;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

public interface IPetService
{
    Task<List<PetListItemViewModel>> GetUserPetsAsync(string userId);
    Task<Pet> GetActiveOwnedPetAsync(int petId, string userId);
    Task<PetFormViewModel> BuildCreateFormAsync();
    Task<PetFormViewModel> BuildEditFormAsync(int petId, string userId);
    Task<int> CreateAsync(string userId, PetFormViewModel model);
    Task<bool> UpdateAsync(int petId, string userId, PetFormViewModel model);
    Task<bool> SoftDeleteAsync(int petId, string userId);
    Task<List<string>> GetSuggestedBreedsAsync();
}

public class PetService(ApplicationDbContext db) : IPetService
{
    public async Task<List<PetListItemViewModel>> GetUserPetsAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return new List<PetListItemViewModel>();

        var pets = await db.Pets
            .AsNoTracking()
            .Where(p => p.OwnerId == userId && p.IsActive)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return pets.Select(p => new PetListItemViewModel
        {
            Id = p.Id,
            Name = p.Name,
            Species = p.Species,
            Breed = p.Breed,
            WeightKg = p.WeightKg,
            Coat = p.Coat,
            AgeDisplay = TinhTuoi(p.AgeMonthsAtRecord, p.AgeRecordedOn, HomNay()),
            Note = p.Note
        }).ToList();
    }

    public async Task<Pet> GetActiveOwnedPetAsync(int petId, string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return null;

        return await db.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == petId && p.OwnerId == userId && p.IsActive);
    }

    public async Task<PetFormViewModel> BuildCreateFormAsync()
    {
        return new PetFormViewModel
        {
            SuggestedBreeds = await GetSuggestedBreedsAsync()
        };
    }

    public async Task<PetFormViewModel> BuildEditFormAsync(int petId, string userId)
    {
        var pet = await GetActiveOwnedPetAsync(petId, userId);
        if (pet == null)
            return null;

        var thang = TinhSoThang(pet.AgeMonthsAtRecord, pet.AgeRecordedOn, HomNay());
        return new PetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            WeightKg = pet.WeightKg,
            Coat = pet.Coat,
            AgeUnknown = thang == null,
            AgeYears = thang / 12,
            AgeMonths = thang % 12,
            Note = pet.Note,
            SuggestedBreeds = await GetSuggestedBreedsAsync()
        };
    }

    public async Task<int> CreateAsync(string userId, PetFormViewModel model)
    {
        var pet = new Pet
        {
            OwnerId = userId,
            Name = model.Name.Trim(),
            Species = model.Species,
            Breed = string.IsNullOrWhiteSpace(model.Breed) ? null : model.Breed.Trim(),
            WeightKg = Math.Round(model.WeightKg!.Value, 2),
            Coat = model.Coat,
            Note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim(),
            IsActive = true,
            CreatedAt = DateTime.Now
        };
        GhiTuoi(pet, model, HomNay());

        db.Pets.Add(pet);
        await db.SaveChangesAsync();
        return pet.Id;
    }

    public async Task<bool> UpdateAsync(int petId, string userId, PetFormViewModel model)
    {
        var pet = await db.Pets
            .FirstOrDefaultAsync(p => p.Id == petId && p.OwnerId == userId && p.IsActive);

        if (pet == null)
            return false;

        pet.Name = model.Name.Trim();
        pet.Species = model.Species;
        pet.Breed = string.IsNullOrWhiteSpace(model.Breed) ? null : model.Breed.Trim();
        pet.WeightKg = Math.Round(model.WeightKg!.Value, 2);
        pet.Coat = model.Coat;
        GhiTuoi(pet, model, HomNay());
        pet.Note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim();

        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SoftDeleteAsync(int petId, string userId)
    {
        var pet = await db.Pets
            .FirstOrDefaultAsync(p => p.Id == petId && p.OwnerId == userId && p.IsActive);

        if (pet == null)
            return false;

        // Xóa mềm: giữ nguyên toàn bộ lịch hẹn cũ gắn với PetId này
        pet.IsActive = false;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<List<string>> GetSuggestedBreedsAsync()
    {
        return await db.BreedCareCycles
            .AsNoTracking()
            .Select(b => b.Breed)
            .Distinct()
            .OrderBy(b => b)
            .ToListAsync();
    }

    private static DateOnly HomNay() => DateOnly.FromDateTime(BookingRules.Now());

    // Số tháng tuổi hiện tại = tuổi lúc ghi + số tháng tròn đã trôi qua kể từ ngày ghi. Chưa ghi tuổi thì trả về null.
    public static int? TinhSoThang(int? thangLucGhi, DateOnly? ngayGhi, DateOnly homNay)
    {
        if (!thangLucGhi.HasValue)
            return null;
        if (!ngayGhi.HasValue || ngayGhi.Value >= homNay)
            return thangLucGhi.Value;

        int troiQua = (homNay.Year - ngayGhi.Value.Year) * 12 + (homNay.Month - ngayGhi.Value.Month);
        if (homNay.Day < ngayGhi.Value.Day)
            troiQua--;
        return thangLucGhi.Value + Math.Max(troiQua, 0);
    }

    // Hàm tính tuổi duy nhất của hệ thống: dưới 12 tháng hiện "N tháng tuổi", từ 12 tháng hiện "X tuổi" hoặc "X tuổi Y tháng"
    public static string TinhTuoi(int? thangLucGhi, DateOnly? ngayGhi, DateOnly homNay)
    {
        var thang = TinhSoThang(thangLucGhi, ngayGhi, homNay);
        if (thang == null)
            return "Chưa rõ tuổi";
        if (thang < 1)
            return "Dưới 1 tháng tuổi";
        if (thang < 12)
            return $"{thang} tháng tuổi";

        int nam = thang.Value / 12;
        int le = thang.Value % 12;
        return le == 0 ? $"{nam} tuổi" : $"{nam} tuổi {le} tháng";
    }

    // Ghi tuổi từ biểu mẫu. Tuổi nhập khác tuổi đang hiển thị thì mới đặt lại mốc ghi; giữ nguyên thì không đụng tới.
    public static void GhiTuoi(Pet pet, PetFormViewModel model, DateOnly homNay)
    {
        if (model.AgeUnknown || (model.AgeYears == null && model.AgeMonths == null))
        {
            pet.AgeMonthsAtRecord = null;
            pet.AgeRecordedOn = null;
            return;
        }

        int nhap = (model.AgeYears ?? 0) * 12 + (model.AgeMonths ?? 0);
        var dangHien = TinhSoThang(pet.AgeMonthsAtRecord, pet.AgeRecordedOn, homNay);
        if (dangHien == nhap && pet.AgeRecordedOn.HasValue)
            return;

        pet.AgeMonthsAtRecord = nhap;
        pet.AgeRecordedOn = homNay;
    }
}

// Giới hạn chống lạm dụng khi tạo hồ sơ bé (F1: chặn lạm dụng). Kiểm tra ở máy chủ, dùng cho cả trang Hồ sơ bé và "Thêm nhanh bé".
public static class PetLimits
{
    public const int MaxActivePets = 10;     // Số bé đang dùng tối đa mỗi tài khoản
    public const int MaxCreatesPerMinute = 5; // Số bé tạo trong 1 phút (tính cả bé đã xóa, chặn vòng tạo rồi xóa)

    // Trả về câu báo lỗi nếu vượt giới hạn, không thì null
    public static async Task<string> CheckCreateAsync(ApplicationDbContext db, string userId)
    {
        var active = await db.Pets.CountAsync(p => p.OwnerId == userId && p.IsActive);
        if (active >= MaxActivePets)
            return $"Mỗi tài khoản tối đa {MaxActivePets} bé. Hãy xóa hồ sơ không dùng nữa trước khi thêm.";
        var tu = DateTime.Now.AddMinutes(-1);
        var gan = await db.Pets.CountAsync(p => p.OwnerId == userId && p.CreatedAt >= tu);
        if (gan >= MaxCreatesPerMinute)
            return "Bạn thêm bé quá nhanh. Vui lòng thử lại sau ít phút.";
        return null;
    }

    // Kiểm tra giới hạn rồi tạo bé trong một transaction, khóa dòng người dùng (như BookingService.GiuChoAsync):
    // hai yêu cầu song song của cùng tài khoản xếp hàng nên không vượt giới hạn. Trả về câu báo lỗi nếu bị chặn (chưa tạo gì), không thì null.
    public static async Task<string> TaoCoGioiHanAsync(ApplicationDbContext db, string userId, Func<Task> tao)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM AspNetUsers WITH (UPDLOCK, ROWLOCK) WHERE Id = {userId}");
        var loi = await CheckCreateAsync(db, userId);
        if (loi != null) return loi;
        await tao();
        await tx.CommitAsync();
        return null;
    }
}
