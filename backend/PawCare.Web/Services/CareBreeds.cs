using System.Globalization;
using System.Text;
using PawCare.Web.Models;

namespace PawCare.Web.Services;

// Nhóm lông và chu kỳ chăm sóc THAM KHẢO (F22). TrimDays = 0: không đặt mốc cắt tỉa.
// BathDays/TrimDays dùng để sinh mốc; BathRange/TrimRange chỉ là chữ hiển thị (TrimRange = null nếu không cắt tỉa).
// Không có tiêu chuẩn thống nhất, số do nhóm chọn làm mức tham khảo. Riêng chó xoăn: AKC nêu tắm và cắt tỉa mỗi 4 đến 8 tuần,
// https://www.akc.org/expert-advice/health/how-to-groom-a-standard-poodle/ (đã đọc ngày 19/12/2026).
// Chưa ghi ngoại lệ theo giống nào: các trang giống của AKC không đọc được phần chăm sóc lông nên không kiểm chứng được số.
public record CoatGroup(string Key, string Name, int BathDays, int TrimDays, string TrimTitle, string Tip1, string Tip2,
    string BathRange = null, string TrimRange = null);

// Một giống: tên hiển thị, loài, nhóm lông và các cách gọi khác
public record BreedInfo(string Name, PetSpecies Species, CoatGroup Group, params string[] Aliases);

// Danh sách giống lưu trong code, không cần thêm bảng
public static class CareBreeds
{
    public static readonly CoatGroup DogShort = new("cho-ngan", "Chó lông ngắn mượt", 28, 0, null,
        "Chải lông mỗi tuần một lần để gom lông rụng.", "Lau khô kỹ các nếp da và kẽ chân sau khi tắm.", "4 đến 12 tuần");
    public static readonly CoatGroup DogCurly = new("cho-xoan", "Chó lông xoăn", 28, 42, "Cắt tỉa + tắm",
        "Chải lông hằng ngày để hạn chế rối và vón cục.", "Sấy khô hẳn sau khi tắm, nhất là phần sát da.", "4 đến 8 tuần", "4 đến 8 tuần");
    public static readonly CoatGroup DogLong = new("cho-dai", "Chó lông dài", 28, 42, "Cắt tỉa + tắm",
        "Chải từ ngọn vào gốc mỗi ngày để gỡ rối nhẹ nhàng.", "Giữ phần lông quanh mắt và bàn chân luôn gọn, khô.", "4 đến 6 tuần", "4 đến 8 tuần");
    public static readonly CoatGroup DogDouble = new("cho-kep", "Chó lông kép", 35, 0, null,
        "Không cạo lông, chỉ tỉa gọn để giữ lớp lông bảo vệ da.", "Vào mùa thay lông nên chải bằng lược gỡ lông tơ vài lần mỗi tuần.", "4 đến 8 tuần");
    public static readonly CoatGroup CatShort = new("meo-ngan", "Mèo lông ngắn", 42, 0, null,
        "Chải lông mỗi tuần để giảm búi lông trong bụng.", "Cho bé làm quen dần với tiếng máy sấy trước khi tắm.", "khoảng 6 tuần, không dày hơn 4 tuần");
    public static readonly CoatGroup CatLong = new("meo-dai", "Mèo lông dài", 35, 56, "Tỉa gọn + tắm",
        "Chải lông mỗi ngày, chú ý vùng nách, bụng và sau tai.", "Kiểm tra phần lông quanh hậu môn để giữ vệ sinh.", "5 đến 6 tuần, không dày hơn 4 tuần", "6 đến 10 tuần");

    public static readonly IReadOnlyList<BreedInfo> All = Build();

    private static List<BreedInfo> Build()
    {
        var list = new List<BreedInfo>();
        void Add(PetSpecies species, CoatGroup group, params string[] names)
        {
            // Mỗi mục: "Tên hiển thị|cách gọi khác|..."
            foreach (var item in names)
            {
                var parts = item.Split('|');
                list.Add(new BreedInfo(parts[0], species, group, parts[1..]));
            }
        }

        Add(PetSpecies.Cho, DogShort, "Pug", "Chihuahua", "Beagle", "Dachshund (Lạp xưởng)|Dachshund|Lạp xưởng", "Phú Quốc", "Chó ta");
        Add(PetSpecies.Cho, DogCurly, "Poodle", "Toy Poodle", "Bichon Frise");
        Add(PetSpecies.Cho, DogLong, "Shih Tzu", "Maltese", "Yorkshire Terrier|Yorkshire", "Lhasa Apso", "Bắc Kinh (Pekingese)|Bắc Kinh|Pekingese");
        Add(PetSpecies.Cho, DogDouble, "Husky", "Alaska (Malamute)|Alaska|Malamute", "Samoyed", "Golden Retriever|Golden", "Labrador", "Corgi",
            "Phốc sóc (Pomeranian)|Phốc sóc|Pomeranian", "Becgie (German Shepherd)|Becgie|German Shepherd", "Shiba Inu|Shiba", "Akita");
        Add(PetSpecies.Meo, CatShort, "Anh lông ngắn", "Mèo ta", "Xiêm", "Scottish Fold", "Bengal", "Munchkin lông ngắn");
        Add(PetSpecies.Meo, CatLong, "Anh lông dài", "Ba Tư", "Ragdoll", "Maine Coon", "Munchkin lông dài");
        return list;
    }


    // Mục cuối danh sách gợi ý: khách chọn thêm "Nhóm lông" để tính lộ trình theo nhóm đó
    public const string OtherBreed = "Giống khác / giống lai";

    // Nhóm lông cho mục "Giống khác": khóa, nhãn hiển thị
    public static IReadOnlyList<(string Key, string Label, CoatGroup Group)> OtherGroups(PetSpecies species) => species == PetSpecies.Meo
        ? new[] { ("meo-ngan", "Ngắn", CatShort), ("meo-dai", "Dài", CatLong) }
        : new[] { ("cho-ngan", "Ngắn", DogShort), ("cho-xoan", "Xoăn", DogCurly), ("cho-dai", "Dài", DogLong), ("cho-kep", "Lông kép", DogDouble) };

    public static bool IsOtherBreed(string name) => Normalize(name) == Normalize(OtherBreed);

    // Nhóm theo khóa, đúng loài; không có thì null
    public static CoatGroup FindGroup(PetSpecies species, string key) =>
        OtherGroups(species).Where(g => g.Key == key).Select(g => g.Group).FirstOrDefault();

    // Nhóm lông gợi ý từ độ dài lông (chỉ để điền sẵn ô Nhóm lông, không dùng để tính lộ trình khi thiếu giống)
    public static string SuggestGroupKey(PetSpecies species, CoatLength coat) => GroupFor(species, coat).Key;
    // Giống theo loài và tên khách gõ (không phân biệt dấu, hoa thường); không có thì null
    public static BreedInfo Find(PetSpecies species, string name)
    {
        var key = Normalize(name);
        if (key.Length == 0) return null;
        return All.FirstOrDefault(b => b.Species == species
            && (Normalize(b.Name) == key || b.Aliases.Any(a => Normalize(a) == key)));
    }

    // "Không rõ giống": suy nhóm lông từ loài và độ dài lông khách chọn
    public static CoatGroup GroupFor(PetSpecies species, CoatLength coat) => species == PetSpecies.Meo
        ? (coat == CoatLength.Dai ? CatLong : CatShort)
        : (coat == CoatLength.Dai ? DogLong : DogShort);

    // Bỏ dấu, hạ chữ thường, gộp khoảng trắng: "  Poođle " và "poodle" so sánh được với nhau
    public static string Normalize(string s)
    {
        var d = (s ?? "").Trim().ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in d)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
