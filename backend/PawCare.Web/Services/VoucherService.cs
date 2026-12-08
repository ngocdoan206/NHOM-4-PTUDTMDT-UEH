using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

// Kết quả kiểm tra mã: hợp lệ thì có voucher và số tiền giảm, không hợp lệ thì có thông báo cho khách
public record VoucherCheck(bool Ok, string Message, Voucher Voucher, decimal Discount);

// Mã giảm giá (F16): kiểm tra mã, tính mức giảm, giữ lượt dùng trong transaction, quản lý mã cho Admin
public class VoucherService(ApplicationDbContext db)
{
    // Mã nhập vào được bỏ khoảng trắng hai đầu và viết hoa trước khi so sánh hoặc lưu
    public static string Normalize(string code) => (code ?? string.Empty).Trim().ToUpperInvariant();

    // Xem trước (không khóa, không tăng lượt): dùng để hiện mức giảm trên trang trước khi khách đặt
    public async Task<VoucherCheck> CheckAsync(string code, string userId, decimal subtotal, DateTime now)
    {
        var normalized = Normalize(code);
        if (normalized.Length == 0) return Fail("Vui lòng nhập mã giảm giá.");

        var voucher = await db.Vouchers.AsNoTracking().FirstOrDefaultAsync(v => v.Code == normalized);
        return await EvaluateAsync(voucher, userId, subtotal, now, excludeOrderId: null);
    }

    // Giữ một lượt dùng: khóa dòng voucher, kiểm tra lại toàn bộ điều kiện rồi mới tăng UsedCount.
    // Đang có transaction (ví dụ CheckoutService.PlaceAsync) thì dùng luôn transaction đó và không commit;
    // chưa có thì tự mở và tự commit khi giữ lượt thành công.
    public async Task<VoucherCheck> ReserveAsync(string code, string userId, decimal subtotal, DateTime now, int? excludeOrderId = null)
    {
        var normalized = Normalize(code);
        if (normalized.Length == 0) return Fail("Vui lòng nhập mã giảm giá.");

        var ownTx = db.Database.CurrentTransaction == null;
        await using var tx = ownTx ? await db.Database.BeginTransactionAsync() : null;

        // Khóa dòng bằng câu lệnh tham số hóa: hai đơn cùng dùng một mã phải xếp hàng,
        // người đến sau đọc được UsedCount và đơn của người trước
        var voucher = await db.Vouchers
            .FromSqlInterpolated($"SELECT * FROM Vouchers WITH (UPDLOCK, ROWLOCK) WHERE Code = {normalized}")
            .AsNoTracking()
            .FirstOrDefaultAsync();

        var result = await EvaluateAsync(voucher, userId, subtotal, now, excludeOrderId);
        if (!result.Ok) return result;   // Tự mở transaction thì Dispose sẽ rollback; dùng transaction ngoài thì nơi gọi quyết định

        var id = voucher.Id;
        await db.Vouchers.Where(v => v.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.UsedCount, v => v.UsedCount + 1));

        if (ownTx) await tx.CommitAsync();
        return result;
    }

    // Áp mã cho một đơn đang giữ chỗ (lịch hẹn ở bước Xác nhận): giữ lượt, ghi giảm giá và tính lại tổng.
    // Tổng = Tạm tính − Giảm giá + Phí giao. Đơn đã có mã khác thì trả lượt mã cũ trước.
    public async Task<CartResult> ApplyToOrderAsync(int orderId, string userId, string code, DateTime now)
    {
        var ownTx = db.Database.CurrentTransaction == null;
        await using var tx = ownTx ? await db.Database.BeginTransactionAsync() : null;

        var order = await db.Orders.AsNoTracking()
            .Where(o => o.Id == orderId && o.UserId == userId)
            .Select(o => new { o.Id, o.Status, o.HoldExpiresAt, o.Subtotal, o.VoucherId, VoucherCode = o.Voucher.Code })
            .FirstOrDefaultAsync();
        if (order == null) return new(false, "Không tìm thấy đơn hàng.");
        if (order.Status != OrderStatus.ChoThanhToan || order.HoldExpiresAt == null || order.HoldExpiresAt <= now)
            return new(false, "Đơn đã hết hạn giữ chỗ hoặc đã được xử lý nên không áp mã được.");
        if (order.VoucherCode != null && order.VoucherCode == Normalize(code))
            return new(false, $"Đơn đã áp mã {order.VoucherCode}.");

        var check = await ReserveAsync(code, userId, order.Subtotal, now, excludeOrderId: order.Id);
        if (!check.Ok) return new(false, check.Message);

        if (order.VoucherId != null) await ReturnUseAsync(order.VoucherId.Value);

        // Cập nhật có điều kiện: nếu đơn vừa hết hạn hoặc vừa được xử lý thì không ghi, hoàn tác cả lượt vừa giữ
        var voucherId = check.Voucher.Id;
        var discount = check.Discount;
        var rows = await db.Orders
            .Where(o => o.Id == order.Id && o.Status == OrderStatus.ChoThanhToan && o.HoldExpiresAt > now)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.VoucherId, (int?)voucherId)
                .SetProperty(o => o.Discount, discount)
                .SetProperty(o => o.Total, o => o.Subtotal - discount + o.ShippingFee)
                .SetProperty(o => o.UpdatedAt, (DateTime?)now));
        if (rows == 0) return new(false, "Đơn đã hết hạn giữ chỗ hoặc đã được xử lý nên không áp mã được.");

        if (ownTx) await tx.CommitAsync();
        return new(true, $"Đã áp mã {check.Voucher.Code}: giảm {discount:N0} ₫.");
    }

    // Trả một lượt dùng (đơn bị hủy hoặc đổi mã)
    public Task ReturnUseAsync(int voucherId) =>
        db.Vouchers.Where(v => v.Id == voucherId && v.UsedCount > 0)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.UsedCount, v => v.UsedCount - 1));

    // Mức giảm: theo % thì làm tròn xuống và không vượt mức tối đa; số tiền cố định thì không vượt giá trị đơn
    public static decimal CalculateDiscount(Voucher v, decimal subtotal)
    {
        var discount = v.DiscountType == DiscountType.PhanTram
            ? Math.Floor(subtotal * v.Value / 100m)
            : v.Value;
        if (v.DiscountType == DiscountType.PhanTram && v.MaxDiscount != null) discount = Math.Min(discount, v.MaxDiscount.Value);
        return Math.Max(0, Math.Min(discount, subtotal));
    }

    // Kiểm tra lần lượt các điều kiện, dừng ở điều kiện đầu tiên không đạt
    private async Task<VoucherCheck> EvaluateAsync(Voucher v, string userId, decimal subtotal, DateTime now, int? excludeOrderId)
    {
        if (v == null) return Fail("Mã giảm giá không tồn tại.");
        if (!v.IsActive) return Fail("Mã giảm giá đã bị tắt.");
        if (now < v.StartAt) return Fail($"Mã giảm giá chỉ dùng được từ {v.StartAt:dd/MM/yyyy}.");
        if (now > v.EndAt) return Fail("Mã giảm giá đã hết hạn.");
        if (v.UsageLimit != null && v.UsedCount >= v.UsageLimit) return Fail("Mã giảm giá đã hết lượt dùng.");

        if (v.PerUserLimit != null)
        {
            // Lượt của khách: đếm các đơn chưa hủy đã dùng mã (không tính đơn đang áp mã lại)
            var used = await db.Orders.CountAsync(o => o.UserId == userId && o.VoucherId == v.Id
                                                     && o.Status != OrderStatus.DaHuy
                                                     && (excludeOrderId == null || o.Id != excludeOrderId));
            if (used >= v.PerUserLimit) return Fail("Bạn đã dùng hết lượt của mã giảm giá này.");
        }

        if (v.Audience == VoucherAudience.KhachMoi
            && await db.Orders.AnyAsync(o => o.UserId == userId && o.Status == OrderStatus.HoanTat))
            return Fail("Mã giảm giá chỉ dành cho khách mới (chưa có đơn hoàn tất).");

        // Đơn tối thiểu tính trên tiền hàng/dịch vụ, chưa gồm phí giao
        if (subtotal < v.MinOrder) return Fail($"Đơn chưa đạt giá trị tối thiểu {v.MinOrder:N0} ₫ để dùng mã.");

        return new VoucherCheck(true, null, v, CalculateDiscount(v, subtotal));
    }

    private static VoucherCheck Fail(string message) => new(false, message, null, 0);

    // ---------------------------------------------------------------- Admin

    public Task<List<Voucher>> ListAsync() =>
        db.Vouchers.AsNoTracking().OrderByDescending(v => v.IsActive).ThenByDescending(v => v.Id).ToListAsync();

    // Tạo mã: chuẩn hóa rồi mới kiểm tra trùng; hiệu lực từ 00:00 ngày bắt đầu đến 23:59:59 ngày kết thúc
    public async Task<CartResult> CreateAsync(VoucherForm form)
    {
        var code = Normalize(form.Code);
        if (await db.Vouchers.AnyAsync(v => v.Code == code)) return new(false, $"Mã {code} đã tồn tại.");

        db.Vouchers.Add(new Voucher
        {
            Code = code,
            DiscountType = form.DiscountType,
            Value = form.Value,
            MaxDiscount = form.DiscountType == DiscountType.PhanTram ? form.MaxDiscount : null,
            MinOrder = form.MinOrder,
            UsageLimit = form.UsageLimit,
            PerUserLimit = form.PerUserLimit,
            Audience = form.Audience,
            StartAt = form.StartDate.ToDateTime(TimeOnly.MinValue),
            EndAt = form.EndDate.ToDateTime(new TimeOnly(23, 59, 59)),
            IsActive = true
        });
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Hai Admin tạo cùng mã một lúc: chỉ mục duy nhất trên Code chặn bản thứ hai
            return new(false, $"Mã {code} đã tồn tại.");
        }
        return new(true, $"Đã tạo mã {code}.");
    }

    public async Task<CartResult> ToggleAsync(int id)
    {
        var v = await db.Vouchers.FindAsync(id);
        if (v == null) return new(false, "Không tìm thấy mã giảm giá.");
        v.IsActive = !v.IsActive;
        await db.SaveChangesAsync();
        return new(true, v.IsActive ? $"Đã bật mã {v.Code}." : $"Đã tắt mã {v.Code}.");
    }
}
