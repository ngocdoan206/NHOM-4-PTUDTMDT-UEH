using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

// Kết quả đặt hàng: thành công thì có mã đơn, thất bại thì có thông báo cho khách
public record PlaceResult(bool Ok, string Message, string Code);

// Đặt hàng sản phẩm (F10): tính tiền, trừ kho, tạo đơn trong một transaction
public class CheckoutService(ApplicationDbContext db, CartService carts)
{
    public const int HoldMinutes = 10;

    // Dựng dữ liệu trang Đặt hàng; chưa có form thì điền sẵn họ tên, số điện thoại của tài khoản
    public async Task<CheckoutPageViewModel> BuildPageAsync(string userId, CheckoutForm form = null)
    {
        var vm = new CheckoutPageViewModel
        {
            Cart = await carts.GetAsync(userId),
            Zones = await db.ShippingZones.OrderBy(z => z.Fee).ToListAsync()
        };

        if (form == null)
        {
            var user = await db.Users.FindAsync(userId);
            form = new CheckoutForm { ReceiverName = user?.FullName, ReceiverPhone = user?.PhoneNumber };
        }
        vm.Form = form;
        vm.ShippingFee = vm.Zones.FirstOrDefault(z => z.Id == form.ShippingZoneId)?.Fee ?? 0;
        return vm;
    }

    // Phí giao theo khu vực, dùng cho ô "phí giao" cập nhật ngay khi khách chọn khu vực
    public async Task<(decimal Fee, decimal Subtotal, decimal Total)?> QuoteAsync(string userId, int zoneId)
    {
        var zone = await db.ShippingZones.FindAsync(zoneId);
        if (zone == null) return null;
        var cart = await carts.GetAsync(userId);
        return (zone.Fee, cart.Subtotal, cart.Subtotal + zone.Fee);
    }

    public async Task<PlaceResult> PlaceAsync(string userId, CheckoutForm form)
    {
        // "Trả tại tiệm" chỉ dành cho lịch hẹn, đơn sản phẩm chỉ có COD hoặc VNPay
        if (form.PaymentMethod != PaymentMethod.COD && form.PaymentMethod != PaymentMethod.VNPay)
            return Fail("Đơn sản phẩm chỉ thanh toán bằng COD hoặc VNPay.");

        var zone = await db.ShippingZones.FindAsync(form.ShippingZoneId);
        if (zone == null) return Fail("Khu vực giao hàng không hợp lệ.");

        var now = BookingRules.Now();
        await using var tx = await db.Database.BeginTransactionAsync();

        var cartItems = await db.CartItems.Include(c => c.Product)
            .Where(c => c.UserId == userId).ToListAsync();
        if (cartItems.Count == 0) return Fail("Giỏ hàng của bạn đang trống.");

        var order = new Order
        {
            Code = await NewCodeAsync(now),
            UserId = userId,
            ReceiverName = form.ReceiverName.Trim(),
            ReceiverPhone = form.ReceiverPhone.Trim(),
            ShippingAddress = form.ShippingAddress.Trim(),
            ShippingZoneId = zone.Id,
            PaymentMethod = form.PaymentMethod,
            Note = form.Note?.Trim(),
            ShippingFee = zone.Fee,
            Discount = 0,                       // F16 (voucher) sẽ tính ở đây
            DeliveryStatus = DeliveryStatus.ChoLayHang,
            CreatedAt = now
        };

        foreach (var c in cartItems)
        {
            var p = c.Product;
            if (!p.IsActive || p.Type != ItemType.SanPham)
                return Fail($"\"{p.Name}\" không còn bán, vui lòng xóa khỏi giỏ hàng.");

            // Trừ kho có điều kiện: chỉ trừ được khi còn đủ hàng, nên hai khách mua món cuối thì chỉ một người được
            var qty = c.Quantity;
            var productId = p.Id;
            var rows = await db.Products
                .Where(x => x.Id == productId && x.Stock >= qty)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Stock, x => x.Stock - qty));
            if (rows == 0)
                return Fail($"\"{p.Name}\" không đủ hàng, vui lòng quay lại giỏ hàng để chỉnh số lượng.");

            // Lưu snapshot đơn giá lúc đặt, lấy từ CSDL chứ không lấy từ trình duyệt
            order.Items.Add(new OrderItem { ProductId = p.Id, Quantity = qty, UnitPrice = p.CurrentPrice(now) });
        }

        order.Subtotal = order.Items.Sum(i => i.UnitPrice * i.Quantity);
        order.Total = order.Subtotal - order.Discount + order.ShippingFee;

        if (order.PaymentMethod == PaymentMethod.COD)
        {
            order.Status = OrderStatus.DaXacNhan;       // COD: xác nhận ngay
        }
        else
        {
            order.Status = OrderStatus.ChoThanhToan;    // VNPay: giữ hàng 10 phút chờ thanh toán
            order.HoldExpiresAt = now.AddMinutes(HoldMinutes);
        }

        db.Orders.Add(order);
        db.CartItems.RemoveRange(cartItems);            // Đặt xong thì xóa giỏ
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new PlaceResult(true, null, order.Code);
    }

    // Chỉ chủ đơn xem được đơn; người khác nhận null (controller trả 404)
    public Task<Order> GetOrderAsync(string userId, string code) =>
        db.Orders
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.ShippingZone)
            .FirstOrDefaultAsync(o => o.Code == code && o.UserId == userId);

    // Mã đơn dạng PC + yyMMdd + 6 số ngẫu nhiên, kiểm tra không trùng
    private async Task<string> NewCodeAsync(DateTime now)
    {
        while (true)
        {
            var code = "PC" + now.ToString("yyMMdd") + RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            if (!await db.Orders.AnyAsync(o => o.Code == code)) return code;
        }
    }

    private static PlaceResult Fail(string message) => new(false, message, null);
}
