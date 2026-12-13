using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

public interface IDashboardService
{
    Task<AdminDashboardViewModel> GetDashboardAsync(string period, DateOnly anchorDate);
    Task<AdminAttentionCounts> GetAttentionCountsAsync();
}

public class DashboardService(ApplicationDbContext db) : IDashboardService
{
    // Các trạng thái tính doanh thu: từ "Đã xác nhận" đến "Hoàn tất" (không tính ChoThanhToan, DaHuy, KhongDen)
    private static readonly OrderStatus[] RevenueStatuses =
    {
        OrderStatus.DaXacNhan,
        OrderStatus.DaCheckIn,
        OrderStatus.DangThucHien,
        OrderStatus.SanSangDon,
        OrderStatus.HoanTat
    };

    // Đơn thật: Dashboard không tính đơn mẫu (mã "DEMO-")
    private IQueryable<Order> RealOrders => db.Orders.Where(o => !o.Code.StartsWith(SeedData.DemoOrderPrefix));
    private IQueryable<OrderItem> RealOrderItems => db.OrderItems.Where(i => !i.Order.Code.StartsWith(SeedData.DemoOrderPrefix));

    public async Task<AdminDashboardViewModel> GetDashboardAsync(string period, DateOnly anchorDate)
    {
        period = (period ?? "day").Trim().ToLowerInvariant();
        if (period is not ("day" or "week" or "month"))
            period = "day";

        DateOnly startDate;
        DateOnly endDateInclusive;
        string rangeLabel;

        if (period == "week")
        {
            // Tuần tính từ Thứ Hai đến Chủ nhật
            int diffFromMonday = ((int)anchorDate.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            startDate = anchorDate.AddDays(-diffFromMonday);
            endDateInclusive = startDate.AddDays(6);
            rangeLabel = $"Tuần {startDate:dd/MM/yyyy} – {endDateInclusive:dd/MM/yyyy}";
        }
        else if (period == "month")
        {
            startDate = new DateOnly(anchorDate.Year, anchorDate.Month, 1);
            int daysInMonth = DateTime.DaysInMonth(anchorDate.Year, anchorDate.Month);
            endDateInclusive = new DateOnly(anchorDate.Year, anchorDate.Month, daysInMonth);
            rangeLabel = $"Tháng {anchorDate:MM/yyyy} ({startDate:dd/MM} – {endDateInclusive:dd/MM})";
        }
        else
        {
            startDate = anchorDate;
            endDateInclusive = anchorDate;
            rangeLabel = $"Ngày {anchorDate:dd/MM/yyyy}";
        }

        DateTime startDt = startDate.ToDateTime(TimeOnly.MinValue);
        DateTime endDt = endDateInclusive.AddDays(1).ToDateTime(TimeOnly.MinValue);

        // 1 & 6. Doanh thu & dữ liệu biểu đồ trong kỳ (từ Đã xác nhận đến Hoàn tất theo ngày đặt đơn)
        var revenueOrders = await RealOrders
            .AsNoTracking()
            .Where(o => o.CreatedAt >= startDt && o.CreatedAt < endDt)
            .Where(o => RevenueStatuses.Contains(o.Status))
            .Select(o => new
            {
                o.CreatedAt,
                o.Total
            })
            .ToListAsync();

        decimal totalRevenue = revenueOrders.Sum(x => x.Total);
        var series = BuildRevenueSeries(
            period,
            startDate,
            endDateInclusive,
            revenueOrders.Select(x => (x.CreatedAt, x.Total)).ToList());

        // 2. Số đơn hàng & số đơn lịch hẹn trong kỳ (không tính đơn hủy / không đến)
        var orderStats = await RealOrders
            .AsNoTracking()
            .Where(o => o.CreatedAt >= startDt && o.CreatedAt < endDt)
            .Where(o => o.Status != OrderStatus.DaHuy && o.Status != OrderStatus.KhongDen)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Appointments = g.Count(o => o.Appointments.Any())
            })
            .FirstOrDefaultAsync();

        // 3. Sản phẩm bán chạy nhất & Top 5 trong kỳ
        var topProductsRaw = await RealOrderItems
            .AsNoTracking()
            .Where(oi => oi.Product != null && oi.Product.Type == ItemType.SanPham)
            .Where(oi => oi.Order.CreatedAt >= startDt && oi.Order.CreatedAt < endDt)
            .Where(oi => RevenueStatuses.Contains(oi.Order.Status))
            .GroupBy(oi => new { oi.ProductId, oi.Product.Name, oi.Product.Sku })
            .Select(g => new
            {
                g.Key.ProductId,
                g.Key.Sku,
                ProductName = g.Key.Name,
                QuantitySold = g.Sum(x => x.Quantity),
                Revenue = g.Sum(x => x.Quantity * x.UnitPrice)
            })
            .OrderByDescending(x => x.QuantitySold)
            .ThenByDescending(x => x.Revenue)
            .Take(5)
            .ToListAsync();

        var topProducts = topProductsRaw
            .Select((p, idx) => new TopProductRowDto
            {
                Rank = idx + 1,
                ProductId = p.ProductId,
                Sku = p.Sku,
                ProductName = p.ProductName,
                QuantitySold = p.QuantitySold,
                Revenue = p.Revenue
            })
            .ToList();

        // 4. Sản phẩm chờ giao tại thời điểm hiện tại (Chờ lấy hàng + Đang giao, không phụ thuộc bộ lọc kỳ)
        var pendingDeliveryStats = await RealOrderItems
            .AsNoTracking()
            .Where(oi => oi.Product != null && oi.Product.Type == ItemType.SanPham)
            .Where(oi => !oi.Order.Appointments.Any())
            .Where(oi => oi.Order.Status != OrderStatus.HoanTat && oi.Order.Status != OrderStatus.DaHuy
                         && oi.Order.Status != OrderStatus.ChoThanhToan && oi.Order.Status != OrderStatus.KhongDen)
            .Where(oi => oi.Order.DeliveryStatus == null
                || oi.Order.DeliveryStatus == DeliveryStatus.ChoLayHang
                || oi.Order.DeliveryStatus == DeliveryStatus.DangGiao)
            .GroupBy(oi => oi.Order.DeliveryStatus == DeliveryStatus.DangGiao ? "DangGiao" : "ChoLayHang")
            .Select(g => new
            {
                Bucket = g.Key,
                Qty = g.Sum(x => x.Quantity)
            })
            .ToListAsync();

        int awaitingPickupQty = pendingDeliveryStats.FirstOrDefault(x => x.Bucket == "ChoLayHang")?.Qty ?? 0;
        int shippingQty = pendingDeliveryStats.FirstOrDefault(x => x.Bucket == "DangGiao")?.Qty ?? 0;

        // 5. Số khách hàng có đơn trong kỳ & số tài khoản mới (loại trừ Admin)
        var adminRoleId = await db.Roles
            .AsNoTracking()
            .Where(r => r.Name == SeedData.AdminRole)
            .Select(r => r.Id)
            .FirstOrDefaultAsync();

        var adminUserIds = adminRoleId != null
            ? await db.UserRoles
                .AsNoTracking()
                .Where(ur => ur.RoleId == adminRoleId)
                .Select(ur => ur.UserId)
                .ToListAsync()
            : new List<string>();

        int activeCustomersCount = await RealOrders
            .AsNoTracking()
            .Where(o => o.CreatedAt >= startDt && o.CreatedAt < endDt)
            .Where(o => o.Status != OrderStatus.DaHuy && o.Status != OrderStatus.KhongDen)
            .Where(o => o.UserId == null || !adminUserIds.Contains(o.UserId))
            .Select(o => o.UserId != null
                ? "U:" + o.UserId
                : (!string.IsNullOrEmpty(o.GuestPhone)
                    ? "P:" + o.GuestPhone
                    : (!string.IsNullOrEmpty(o.ReceiverPhone) ? "P:" + o.ReceiverPhone : "O:" + o.Id)))
            .Distinct()
            .CountAsync();

        int newCustomersCount = await db.Users
            .AsNoTracking()
            .Where(u => !adminUserIds.Contains(u.Id))
            .Where(u => !db.Orders.Any(o => o.UserId == u.Id && o.Code.StartsWith(SeedData.DemoOrderPrefix)))
            .Where(u => u.CreatedAt >= startDt && u.CreatedAt < endDt)
            .CountAsync();

        // 6. Danh sách sản phẩm sắp hết hàng (Stock <= LowStockThreshold)
        var lowStockProducts = await db.Products
            .AsNoTracking()
            .Where(p => p.Type == ItemType.SanPham && p.IsActive)
            .Where(p => p.Stock.HasValue && p.Stock.Value <= p.LowStockThreshold)
            .OrderBy(p => p.Stock)
            .ThenBy(p => p.Name)
            .Select(p => new LowStockProductRowDto
            {
                ProductId = p.Id,
                Sku = p.Sku,
                ProductName = p.Name,
                Stock = p.Stock ?? 0,
                LowStockThreshold = p.LowStockThreshold
            })
            .ToListAsync();

        var attention = await GetAttentionCountsAsync();

        return new AdminDashboardViewModel
        {
            Period = period,
            AnchorDate = anchorDate,
            RangeStartDate = startDate,
            RangeEndDate = endDateInclusive,
            RangeLabel = rangeLabel,
            TotalRevenue = totalRevenue,
            TotalOrders = orderStats?.Total ?? 0,
            AppointmentOrders = orderStats?.Appointments ?? 0,
            BestSellingProduct = topProducts.FirstOrDefault(),
            TopProducts = topProducts,
            PendingDeliveryProductQty = awaitingPickupQty + shippingQty,
            AwaitingPickupQty = awaitingPickupQty,
            ShippingQty = shippingQty,
            ActiveCustomersCount = activeCustomersCount,
            NewCustomersCount = newCustomersCount,
            LowStockProducts = lowStockProducts,
            RevenueSeries = series,
            PendingPaymentCount = attention.PendingPayment,
            AwaitingPickupOrderCount = attention.AwaitingPickupOrders,
            PriceToConfirmCount = attention.PriceToConfirm
        };
    }

    // Các số đếm "Cần xử lý" và số trên menu trái (chỉ đọc)
    public async Task<AdminAttentionCounts> GetAttentionCountsAsync()
    {
        var now = BookingRules.Now();
        var todayStart = now.Date;
        var todayEnd = todayStart.AddDays(1);

        // Đơn chờ thanh toán còn hạn giữ chỗ
        int pendingPayment = await RealOrders
            .AsNoTracking()
            .Where(o => o.Status == OrderStatus.ChoThanhToan && o.HoldExpiresAt != null && o.HoldExpiresAt > now)
            .CountAsync();

        // Đơn có sản phẩm chờ lấy hàng (cùng điều kiện với thẻ "Chờ lấy hàng" của Dashboard)
        int awaitingPickupOrders = await RealOrders
            .AsNoTracking()
            .Where(o => !o.Appointments.Any())
            .Where(o => o.Items.Any(i => i.Product != null && i.Product.Type == ItemType.SanPham))
            .Where(o => o.Status != OrderStatus.HoanTat && o.Status != OrderStatus.DaHuy
                        && o.Status != OrderStatus.ChoThanhToan && o.Status != OrderStatus.KhongDen)
            .Where(o => o.DeliveryStatus == null || o.DeliveryStatus == DeliveryStatus.ChoLayHang)
            .CountAsync();

        // Lịch đã điều chỉnh giá nhưng khách chưa xác nhận
        int priceToConfirm = await db.Appointments
            .AsNoTracking()
            .Where(a => a.AdjustedPrice != null && !a.IsAdjustmentConfirmed)
            .CountAsync();

        int lowStock = await db.Products
            .AsNoTracking()
            .Where(p => p.Type == ItemType.SanPham && p.IsActive)
            .Where(p => p.Stock.HasValue && p.Stock.Value <= p.LowStockThreshold)
            .CountAsync();

        int todayAppointments = await db.Appointments
            .AsNoTracking()
            .Where(a => a.StartAt >= todayStart && a.StartAt < todayEnd)
            .Where(a => a.Status != OrderStatus.DaHuy && a.Status != OrderStatus.KhongDen)
            .CountAsync();

        return new AdminAttentionCounts
        {
            PendingPayment = pendingPayment,
            AwaitingPickupOrders = awaitingPickupOrders,
            PriceToConfirm = priceToConfirm,
            LowStock = lowStock,
            TodayAppointments = todayAppointments
        };
    }

    private static List<RevenueChartPointDto> BuildRevenueSeries(
        string period,
        DateOnly startDate,
        DateOnly endDateInclusive,
        List<(DateTime OrderTime, decimal Total)> items)
    {
        var result = new List<RevenueChartPointDto>();

        if (period == "day")
        {
            var grouped = items
                .GroupBy(x => x.OrderTime.Hour)
                .ToDictionary(g => g.Key, g => (Rev: g.Sum(i => i.Total), Cnt: g.Count()));

            for (int h = 0; h < 24; h++)
            {
                grouped.TryGetValue(h, out var val);
                result.Add(new RevenueChartPointDto
                {
                    Label = $"{h:00}:00",
                    FullLabel = $"{h:00}:00 – {h:00}:59 ({startDate:dd/MM/yyyy})",
                    Revenue = val.Rev,
                    OrderCount = val.Cnt
                });
            }
        }
        else if (period == "week")
        {
            string[] dayNames = { "Thứ 2", "Thứ 3", "Thứ 4", "Thứ 5", "Thứ 6", "Thứ 7", "Chủ nhật" };
            var grouped = items
                .GroupBy(x => DateOnly.FromDateTime(x.OrderTime))
                .ToDictionary(g => g.Key, g => (Rev: g.Sum(i => i.Total), Cnt: g.Count()));

            for (int i = 0; i < 7; i++)
            {
                var d = startDate.AddDays(i);
                grouped.TryGetValue(d, out var val);
                result.Add(new RevenueChartPointDto
                {
                    Label = $"{dayNames[i]} ({d:dd/MM})",
                    FullLabel = $"{dayNames[i]}, ngày {d:dd/MM/yyyy}",
                    Revenue = val.Rev,
                    OrderCount = val.Cnt
                });
            }
        }
        else
        {
            var grouped = items
                .GroupBy(x => DateOnly.FromDateTime(x.OrderTime))
                .ToDictionary(g => g.Key, g => (Rev: g.Sum(i => i.Total), Cnt: g.Count()));

            int totalDays = endDateInclusive.DayNumber - startDate.DayNumber + 1;
            for (int i = 0; i < totalDays; i++)
            {
                var d = startDate.AddDays(i);
                grouped.TryGetValue(d, out var val);
                result.Add(new RevenueChartPointDto
                {
                    Label = d.ToString("dd/MM", CultureInfo.InvariantCulture),
                    FullLabel = $"Ngày {d:dd/MM/yyyy}",
                    Revenue = val.Rev,
                    OrderCount = val.Cnt
                });
            }
        }

        return result;
    }
}