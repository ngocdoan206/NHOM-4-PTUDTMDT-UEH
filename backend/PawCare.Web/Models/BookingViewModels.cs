using PawCare.Web.Services;

namespace PawCare.Web.Models;

// Trang Đặt lịch (Bước 2 – đặt nhiều bé). Trang là một wizard: màn 1 chọn bé + dịch vụ, màn 2 cách xếp + groomer + giờ.
// Dữ liệu tĩnh (bé, dịch vụ, groomer) được nhúng vào trang dưới dạng JSON để booking-wizard.js vẽ lại không cần tải trang.
public class BookingPageViewModel
{
    public List<BookingPetItem> Pets { get; set; } = new();            // Hồ sơ bé của khách (F03)
    public List<BookingServiceItem> Services { get; set; } = new();    // Dịch vụ đang bán
    public List<BookingGroomerItem> Groomers { get; set; } = new();    // Groomer đang làm việc
    public BookingPrefill Prefill { get; set; } = new();               // Lựa chọn điền sẵn (từ Báo giá, Đổi giờ, Đặt tiếp)
    public DateOnly MinDate { get; set; }
    public DateOnly MaxDate { get; set; }
    public string Error { get; set; }                                  // Lỗi khi giữ chỗ không dùng JS
    public string GioiHanLoi { get; set; }                             // Đã đủ số lần hẹn chưa diễn ra
    public HanMuc HanMuc { get; set; } = BookingRules.TinhHanMuc(0);   // Bước 3: hạn mức theo số lần không đến
    public int LanHenSapToi { get; set; }
    public int LanHenConLai => Math.Max(0, HanMuc.ToiDaLanHen - LanHenSapToi);
}

public record BookingPetItem(int Id, string Name, PetSpecies Species, decimal WeightKg, CoatLength Coat);

// ThanhPhan: các phần Tắm / Cắt tỉa / Tai / Móng (cờ bit) để trang làm mờ dịch vụ trùng phần
public record BookingServiceItem(int Id, string Name, int Minutes, int ThanhPhan, decimal Price, bool IsPriceFrom, bool IsCombo);

public record BookingGroomerItem(int Id, string Name, string Title, string PhotoUrl, List<string> Specialties, string BioShort,
                                 List<int> ServiceIds);

public class BookingPrefill
{
    public List<BeChon> Chon { get; set; } = new();
    public int CachXep { get; set; } = (int)Models.CachXep.NoiTiep;
    public int GroomerId { get; set; }
    public string Ngay { get; set; }                     // yyyy-MM-dd
    public string Gio { get; set; }                      // HH:mm, chọn sẵn mốc (từ trợ lý); chỉ dùng khi có Ngay
    public QuickAddPrefill ThemNhanh { get; set; }       // Mở sẵn ô "Thêm nhanh bé" (từ trang Báo giá, chưa có hồ sơ bé)
    public List<int> DichVuCho { get; set; } = new();    // Dịch vụ chọn sẵn cho bé thêm nhanh
    public bool ManHai { get; set; }                     // Mở thẳng màn 2 (Đổi giờ)
    public string ThongBaoNgay { get; set; }             // Ngày mang sang không hợp lệ nên không chọn sẵn
}

public class BeChon
{
    public int PetId { get; set; }
    public List<int> ServiceIds { get; set; } = new();
    public int GroomerId { get; set; }
}

public record QuickAddPrefill(int Species, decimal? WeightKg, int Coat, string Breed = null, string Group = null);

// Dữ liệu khách gửi khi bấm "Giữ chỗ 10 phút". Chỉ nhận lựa chọn; giá, thời lượng và groomer do máy chủ quyết định.
// Chon: mỗi bé một chuỗi "petId-dv1.dv2-groomerId" (groomerId chỉ dùng khi Cùng lúc, 0 = bất kỳ)
public class HoldForm
{
    public List<string> Chon { get; set; } = new();
    public CachXep CachXep { get; set; } = CachXep.NoiTiep;
    public int GroomerId { get; set; }                   // Nối tiếp: 0 = bất kỳ
    public string StartAt { get; set; }                  // yyyy-MM-ddTHH:mm
}

// Ô "Thêm nhanh bé" trên trang Đặt lịch
public class QuickPetForm
{
    public string Name { get; set; }
    public PetSpecies Species { get; set; }
    public decimal WeightKg { get; set; }
    public CoatLength Coat { get; set; }
    public string Breed { get; set; }     // Không bắt buộc; nếu có phải nằm trong danh sách CareBreeds (hoặc "Giống khác / giống lai")
    public string Group { get; set; }     // Nhóm lông khi Breed là "Giống khác / giống lai"
}

// Dải tiêu đề có tranh minh họa (_PageHero). Highlight: cụm chữ trong tiêu đề được gạch chân kiểu nét cọ (.u-brush).
public record PageHero(string Title, string Description, string Image, string ImageAlt, string Highlight = null, bool Compact = false);
