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
            BirthDate = p.BirthDate,
            AgeDisplay = CalculateAgeDisplay(p.BirthDate),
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

        return new PetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            WeightKg = pet.WeightKg,
            Coat = pet.Coat,
            BirthDate = pet.BirthDate,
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
            BirthDate = model.BirthDate,
            Note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim(),
            IsActive = true,
            CreatedAt = DateTime.Now
        };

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
        pet.BirthDate = model.BirthDate;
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

    public static string CalculateAgeDisplay(DateOnly? birthDate)
    {
        if (!birthDate.HasValue)
            return "Chưa rõ";

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (birthDate.Value > today)
            return "Chưa rõ";

        int months = (today.Year - birthDate.Value.Year) * 12 + (today.Month - birthDate.Value.Month);
        if (today.Day < birthDate.Value.Day)
            months--;

        if (months < 1)
            return "Dưới 1 tháng tuổi";
        if (months < 12)
            return $"{months} tháng tuổi";

        int years = months / 12;
        int remMonths = months % 12;
        return remMonths == 0 ? $"{years} tuổi" : $"{years} tuổi {remMonths} tháng";
    }
}
