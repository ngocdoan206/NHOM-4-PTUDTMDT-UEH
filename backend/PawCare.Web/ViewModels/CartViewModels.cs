namespace PawCare.Web.ViewModels;

// Một dòng trong giỏ hàng, mọi con số đều do máy chủ tính
public class CartLineViewModel
{
    public int ProductId { get; set; }
    public string Name { get; set; }
    public string ImageUrl { get; set; }
    public decimal UnitPrice { get; set; }        // Giá đang áp dụng (giá khuyến mãi nếu có)
    public decimal? OriginalPrice { get; set; }   // Giá niêm yết, chỉ có khi đang khuyến mãi (để gạch ngang)
    public int Quantity { get; set; }
    public int Stock { get; set; }
    public bool IsUnavailable { get; set; }       // Sản phẩm đã bị ẩn hoặc không còn bán
    public bool IsOverStock { get; set; }         // Tồn kho tụt xuống dưới số lượng trong giỏ

    public decimal LineTotal => UnitPrice * Quantity;
    public bool HasProblem => IsUnavailable || IsOverStock;
}

// Sản phẩm gợi ý bổ sung
public class CartSuggestionViewModel
{
    public int ProductId { get; set; }
    public string Name { get; set; }
    public string ImageUrl { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal? OriginalPrice { get; set; }
}

public class CartViewModel
{
    public List<CartLineViewModel> Lines { get; set; } = new();
    public List<CartSuggestionViewModel> Suggestions { get; set; } = new();
    public decimal Subtotal { get; set; }          // Tạm tính
    public PawCare.Web.Services.GoiYDonHang GoiY { get; set; } = PawCare.Web.Services.GoiYDonHang.KhachChuaDangNhap; // Điểm của đơn, hiện dưới tạm tính
    public decimal? MinShippingFee { get; set; }   // Phí giao thấp nhất trong ShippingZones, hiện dưới tạm tính (null nếu chưa có khu vực nào)
    public bool HasProblem => Lines.Any(l => l.HasProblem); // Có dòng lỗi thì khóa nút Đặt hàng
}
