using System.Globalization;
using System.Text;
using PawCare.Web.Models;

namespace PawCare.Web.Services;

// Nhóm lông và chu kỳ chăm sóc THAM KHẢO (F22). TrimDays = 0: không đặt mốc cắt tỉa.
public record CoatGroup(string Key, string Name, int BathDays, int TrimDays, string TrimTitle, string Tip1, string Tip2);

// Một giống: tên hiển thị, loài, nhóm lông và các cách gọi khác
public record BreedInfo(string Name, PetSpecies Species, CoatGroup Group, params string[] Aliases);

// Danh sách giống lưu trong code, không cần thêm bảng
public static class CareBreeds
{
    public static readonly CoatGroup DogShort = new("cho-ngan", "Chó lông ngắn mượt", 28, 0, null,
        "Chải lông mỗi tuần một lần để gom lông rụng.", "Lau khô kỹ các nếp da và kẽ chân sau khi tắm.");
    public static readonly CoatGroup DogCurly = new("cho-xoan", "Chó lông xoăn", 14, 28, "Cắt tỉa + tắm",
        "Chải lông hằng ngày để hạn chế rối và vón cục.", "Sấy khô hẳn sau khi tắm, nhất là phần sát da.");
    public static readonly CoatGroup DogLong = new("cho-dai", "Chó lông dài", 14, 42, "Cắt tỉa + tắm",
        "Chải từ ngọn vào gốc mỗi ngày để gỡ rối nhẹ nhàng.", "Giữ phần lông quanh mắt và bàn chân luôn gọn, khô.");
    public static readonly CoatGroup DogDouble = new("cho-kep", "Chó lông kép", 28, 0, null,
        "Không cạo lông, chỉ tỉa gọn để giữ lớp lông bảo vệ da.", "Vào mùa thay lông nên chải bằng lược gỡ lông tơ vài lần mỗi tuần.");
    public static readonly CoatGroup CatShort = new("meo-ngan", "Mèo lông ngắn", 42, 0, null,
        "Chải lông mỗi tuần để giảm búi lông trong bụng.", "Cho bé làm quen dần với tiếng máy sấy trước khi tắm.");
    public static readonly CoatGroup CatLong = new("meo-dai", "Mèo lông dài", 28, 56, "Tỉa gọn + tắm",
        "Chải lông mỗi ngày, chú ý vùng nách, bụng và sau tai.", "Kiểm tra phần lông quanh hậu môn để giữ vệ sinh.");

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
