namespace PawCare.Web.ViewModels;

public class AdminDashboardViewModel
{
    public string Period { get; set; } = "day"; // "day", "week", "month"
    public DateOnly AnchorDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly RangeStartDate { get; set; }
    public DateOnly RangeEndDate { get; set; }
    public string RangeLabel { get; set; } = string.Empty;

    // 1. Doanh thu: tổng tiền các đơn từ "Đã xác nhận" đến "Hoàn tất", không tính hủy và không đến
    public decimal TotalRevenue { get; set; }

    // 2. Số đơn, kèm số đơn lịch hẹn
    public int TotalOrders { get; set; }
    public int AppointmentOrders { get; set; }
    public int ProductOrders => Math.Max(0, TotalOrders - AppointmentOrders);

    // 3. Sản phẩm bán chạy nhất, kèm bảng Top 5
    public TopProductRowDto BestSellingProduct { get; set; }
    public List<TopProductRowDto> TopProducts { get; set; } = new();

    // 4. Sản phẩm chờ giao: số sản phẩm trong đơn Chờ lấy hàng / Đang giao (tính tại thời điểm hiện tại)
    public int PendingDeliveryProductQty { get; set; }
    public int AwaitingPickupQty { get; set; }
    public int ShippingQty { get; set; }

    // 5. Khách hàng có đơn trong kỳ, kèm số tài khoản mới
    public int ActiveCustomersCount { get; set; }
    public int NewCustomersCount { get; set; }

    // 6. Danh sách sản phẩm sắp hết hàng (tính tại thời điểm hiện tại)
    public List<LowStockProductRowDto> LowStockProducts { get; set; } = new();

    // 7. Dữ liệu biểu đồ cột doanh thu Chart.js + Xem dạng bảng
    public List<RevenueChartPointDto> RevenueSeries { get; set; } = new();
    public bool HasRevenueData => RevenueSeries.Any(x => x.Revenue > 0);
}

public class TopProductRowDto
{
    public int Rank { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int QuantitySold { get; set; }
    public decimal Revenue { get; set; }
}

public class LowStockProductRowDto
{
    public int ProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Stock { get; set; }
    public int LowStockThreshold { get; set; }
}

public class RevenueChartPointDto
{
    public string Label { get; set; } = string.Empty;
    public string FullLabel { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public int OrderCount { get; set; }
}