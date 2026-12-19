namespace PawCare.Web.Services;

// Nguồn tham khảo của trang Lộ trình: một danh sách duy nhất, mỗi hàng cùng khuôn.
// Chỉ ghi nguồn đã mở được và đọc đúng nội dung. CheckedOn: ngày đã mở và đọc, không hiện lên trang.
// Topic: một dòng nói nguồn dùng cho việc gì (không chép nguyên văn), đúng với nội dung đã đọc.
// Chưa thêm (nhóm tự mở và báo lại sau): Rover, Adoptapet, Catster, Chewy (https://www.chewy.com/education/dog/grooming/keeping-pet-calm-grooming).
public record CareSource(string Name, string Url, string Topic, DateOnly CheckedOn);

public static class CareSources
{
    private static readonly DateOnly Checked = new(2026, 12, 19);

    public static readonly IReadOnlyList<CareSource> All = new[]
    {
        new CareSource("AKC (American Kennel Club)", "https://www.akc.org/expert-advice/health/how-to-groom-a-standard-poodle/",
            "Tần suất tắm và cắt tỉa cho chó xù", Checked),
        new CareSource("VCA Animal Hospitals", "https://vcahospitals.com/know-your-pet/grooming-and-coat-care-for-your-cat",
            "Chải lông và chăm sóc bộ lông của mèo", Checked),
        new CareSource("Cats Protection (Anh)", "https://www.cats.org.uk/cats-blog/should-i-bathe-my-cat",
            "Chải lông và khi nào mèo cần tắm", Checked),
    };
}
