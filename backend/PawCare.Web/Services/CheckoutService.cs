using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

// Kết quả đặt hàng: thành công thì có mã đơn, thất bại thì có thông báo cho khách
public record PlaceResult(bool Ok, string Message, string Code);

// Đặt hàng sản phẩm (F10): tính tiền, trừ kho, tạo đơn trong một transaction
// Báo giá trang Đặt hàng: phí giao theo khu vực, giảm giá theo mã (F16), tổng do máy chủ tính
public record CheckoutQuote(decimal Fee, decimal Subtotal, decimal Discount, decimal Total, bool VoucherOk, string VoucherMessage, GoiYDonHang GoiY, decimal FeeGoc);

public class CheckoutService(ApplicationDbContext db, CartService carts, VoucherService vouchers)
{
    public const int HoldMinutes = 10;
    public const int PickupHoldDays = 3;   // Tiệm giữ hàng 3 ngày kể từ khi đặt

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
        vm.Hang = await LoyaltyService.HangHienTaiAsync(db, userId);
        // Lấy tại tiệm thì miễn phí giao
        vm.PhiGiaoGoc = form.FulfillmentMethod == FulfillmentMethod.LayTaiTiem
            ? 0
            : vm.Zones.FirstOrDefault(z => z.Id == form.ShippingZoneId)?.Fee ?? 0;
        vm.ShippingFee = PhiGiao(vm.PhiGiaoGoc, vm.Hang);

        // Khách đã nhập mã: xem trước mức giảm trên tạm tính (chưa gồm phí giao)
        if (!string.IsNullOrWhiteSpace(form.VoucherCode))
        {
            var check = await vouchers.CheckAsync(form.VoucherCode, userId, vm.Cart.Subtotal, BookingRules.Now());
            vm.VoucherOk = check.Ok;
            vm.Discount = check.Discount;
            vm.VoucherMessage = check.Ok ? $"Áp mã {check.Voucher.Code}: giảm {check.Discount:N0} ₫." : check.Message;
        }
        vm.VoucherOptions = await vouchers.ListForCustomerAsync(userId, vm.Cart.Subtotal, BookingRules.Now(),
            vm.VoucherOk ? form.VoucherCode : null);
        // Điểm tính trên tiền hàng sau giảm giá, không gồm phí giao (như lúc đơn hoàn tất)
        vm.GoiY = await LoyaltyService.GoiYDonAsync(db, userId, vm.Cart.Subtotal - vm.Discount);
        return vm;
    }

    // Phí giao theo khu vực và giảm giá theo mã, dùng để cập nhật trang ngay khi khách chọn khu vực hoặc áp mã.
    // Chưa chọn khu vực thì phí giao 0 ₫.
    public async Task<CheckoutQuote> QuoteAsync(string userId, int zoneId, string voucherCode,
        FulfillmentMethod method = FulfillmentMethod.GiaoTanNoi)
    {
        var zone = method == FulfillmentMethod.LayTaiTiem ? null : await db.ShippingZones.FindAsync(zoneId);
        var feeGoc = zone?.Fee ?? 0;
        var fee = PhiGiao(feeGoc, await LoyaltyService.HangHienTaiAsync(db, userId));
        var cart = await carts.GetAsync(userId);

        decimal discount = 0;
        bool ok = false;
        string message = null;
        if (!string.IsNullOrWhiteSpace(voucherCode))
        {
            var check = await vouchers.CheckAsync(voucherCode, userId, cart.Subtotal, BookingRules.Now());
            ok = check.Ok;
            discount = check.Discount;
            message = check.Ok ? $"Áp mã {check.Voucher.Code}: giảm {check.Discount:N0} ₫." : check.Message;
        }
        var goiY = await LoyaltyService.GoiYDonAsync(db, userId, cart.Subtotal - discount);
        return new CheckoutQuote(fee, cart.Subtotal, discount, cart.Subtotal - discount + fee, ok, message, goiY, feeGoc);
    }

    public async Task<PlaceResult> PlaceAsync(string userId, CheckoutForm form)
    {
        var pickup = form.FulfillmentMethod == FulfillmentMethod.LayTaiTiem;

        // Giao tận nơi: COD hoặc VNPay. Lấy tại tiệm: trả khi lấy hàng hoặc VNPay (COD chỉ dùng cho giao tận nơi)
        if (pickup)
        {
            if (form.PaymentMethod != PaymentMethod.TraTaiTiem && form.PaymentMethod != PaymentMethod.VNPay)
                return Fail("Đơn lấy tại tiệm chỉ thanh toán khi lấy hàng hoặc bằng VNPay.");
        }
        else if (form.PaymentMethod != PaymentMethod.COD && form.PaymentMethod != PaymentMethod.VNPay)
        {
            return Fail("Đơn giao tận nơi chỉ thanh toán bằng COD hoặc VNPay.");
        }

        ShippingZone zone = null;
        if (!pickup)
        {
            zone = await db.ShippingZones.FindAsync(form.ShippingZoneId);
            if (zone == null) return Fail("Khu vực giao hàng không hợp lệ.");
        }

        var now = BookingRules.Now();
        await using var tx = await db.Database.BeginTransactionAsync();
        var hang = await LoyaltyService.HangHienTaiAsync(db, userId);
        var phiGoc = zone?.Fee ?? 0;

        var cartItems = await db.CartItems.Include(c => c.Product)
            .Where(c => c.UserId == userId).ToListAsync();
        if (cartItems.Count == 0) return Fail("Giỏ hàng của bạn đang trống.");

        var order = new Order
        {
            Code = await NewCodeAsync(now),
            UserId = userId,
            ReceiverName = form.ReceiverName.Trim(),
            ReceiverPhone = PhoneHelper.Normalize(form.ReceiverPhone), // Lưu dạng 0xxxxxxxxx
            ShippingAddress = pickup ? null : form.ShippingAddress.Trim(),
            ShippingZoneId = zone?.Id,
            FulfillmentMethod = form.FulfillmentMethod,
            PickupDueAt = pickup ? now.AddDays(PickupHoldDays) : null,
            PaymentMethod = form.PaymentMethod,
            Note = form.Note?.Trim(),
            ShippingFee = PhiGiao(phiGoc, hang),          // Hạng Bạc trở lên được miễn phí giao tận nơi
            PhiGiaoDuocMien = phiGoc - PhiGiao(phiGoc, hang),
            DeliveryStatus = DeliveryStatus.ChoLayHang,   // Lấy tại tiệm: hiển thị là "Chờ lấy"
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

        // F16: giữ lượt voucher ngay trong transaction đang mở (khóa dòng voucher, kiểm tra lại rồi tăng lượt).
        // Mức giảm tính trên tiền hàng, chưa gồm phí giao. Mã không hợp lệ thì dừng, transaction tự rollback cả phần trừ kho.
        if (!string.IsNullOrWhiteSpace(form.VoucherCode))
        {
            var check = await vouchers.ReserveAsync(form.VoucherCode, userId, order.Subtotal, now);
            if (!check.Ok) return Fail(check.Message);
            order.VoucherId = check.Voucher.Id;
            order.Discount = check.Discount;
        }

        order.Total = order.Subtotal - order.Discount + order.ShippingFee;

        if (order.PaymentMethod is PaymentMethod.COD or PaymentMethod.TraTaiTiem)
        {
            order.Status = OrderStatus.DaXacNhan;       // COD hoặc trả khi lấy hàng: xác nhận ngay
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

    // Phí giao sau ưu đãi theo hạng thành viên, dùng chung cho trang đặt hàng, báo giá và đặt hàng
    private static decimal PhiGiao(decimal phiGoc, ThongTinHang hang) => LoyaltyRules.PhiGiaoSauUuDai(phiGoc, hang);

    private static PlaceResult Fail(string message) => new(false, message, null);
}
