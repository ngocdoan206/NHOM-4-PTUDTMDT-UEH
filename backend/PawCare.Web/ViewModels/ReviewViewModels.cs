using System.ComponentModel.DataAnnotations;

namespace PawCare.Web.ViewModels;

// Vì sao khách đang xem có (hoặc chưa) được đánh giá mặt hàng (F18)
public enum ReviewEligibility
{
    ChuaDangNhap = 1,
    ChuaCoDonHoanTat = 2,   // Chưa có đơn Hoàn tất nào chứa mặt hàng này
    DaDanhGiaHet = 3,       // Mọi đơn hoàn tất chứa mặt hàng đã được đánh giá
    DuocDanhGia = 4
}

// Khối "Đánh giá" trên trang chi tiết mặt hàng
public class ProductReviewSectionViewModel
{
    public IReadOnlyList<ReviewItemViewModel> Reviews { get; init; } = [];
    public ReviewEligibility Eligibility { get; init; }
    public int? OrderId { get; init; }        // Đơn hoàn tất cũ nhất chưa đánh giá, chỉ có khi được đánh giá
    public string OrderCode { get; init; }
}

// Một đánh giá hiển thị công khai (tên khách đã rút gọn)
public class ReviewItemViewModel
{
    public string CustomerName { get; init; }
    public int Rating { get; init; }
    public string Comment { get; init; }
    public DateTime CreatedAt { get; init; }
}

// Dữ liệu form gửi đánh giá; máy chủ kiểm tra lại toàn bộ điều kiện trong ReviewService
public class ReviewForm
{
    public int ProductId { get; set; }
    public int OrderId { get; set; }

    [Range(1, 5, ErrorMessage = "Vui lòng chọn từ 1 đến 5 sao.")]
    public int Rating { get; set; }

    [StringLength(1000, ErrorMessage = "Nhận xét tối đa 1000 ký tự.")]
    public string Comment { get; set; }
}
