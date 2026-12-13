using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Web.Controllers
{
    public class ThanhToanController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly VnPayService _vnPay;

        public ThanhToanController(ApplicationDbContext db, VnPayService vnPay)
        {
            _db = db;
            _vnPay = vnPay;
        }

        // 1. Khách bấm "Thanh toán VNPay" -> /ThanhToan/TaoThanhToan?orderId=5
        [Authorize]
        public async Task<IActionResult> TaoThanhToan(int orderId)
        {
            var don = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId);
            if (don == null) return NotFound();

            // Chỉ chủ đơn được thanh toán đơn của mình
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (don.UserId != userId) return Forbid();

            // Máy chưa cài khóa VNPay: quay về trang trước kèm thông báo, không hiện trang lỗi hệ thống
            if (!_vnPay.IsConfigured)
            {
                const string thongBao = "Thanh toán VNPay tạm thời chưa khả dụng. Vui lòng chọn cách thanh toán khác hoặc thử lại sau.";
                var laLichHen = await _db.Appointments.AnyAsync(a => a.OrderId == don.Id);
                if (laLichHen)
                {
                    TempData["Loi"] = thongBao;   // trang Giữ chỗ hiển thị TempData["Loi"]
                    return RedirectToAction("Held", "Booking", new { id = don.Id });
                }
                TempData["OrderError"] = thongBao; // trang chi tiết đơn hiển thị TempData["OrderError"]
                return RedirectToAction("Details", "Orders", new { code = don.Code });
            }

            if (don.PaymentMethod != PaymentMethod.VNPay || don.Status != OrderStatus.ChoThanhToan)
                return KetQuaLoi(don.Code, "Đơn này không ở trạng thái chờ thanh toán VNPay.");

            if (don.HoldExpiresAt.Value < BookingRules.Now())
                return KetQuaLoi(don.Code, "Đơn đã hết 10 phút giữ chỗ. Vui lòng đặt lại.");

            // Mỗi lần bấm thanh toán = 1 dòng Payment với mã tham chiếu mới
            var txnRef = VnPayService.TaoTxnRef(don.Code);
            if (!await _db.Payments.AnyAsync(p => p.TxnRef == txnRef))
            {
                _db.Payments.Add(new Payment
                {
                    OrderId = don.Id,
                    TxnRef = txnRef,
                    Amount = don.TienThanhToanOnline,
                    Status = PaymentStatus.ChoXuLy
                });
                try { await _db.SaveChangesAsync(); }
                catch (DbUpdateException)
                {
                    // Lần bấm song song vừa lưu đúng mã này thì đi tiếp; lỗi khác thì báo như cũ
                    _db.ChangeTracker.Clear();
                    if (!await _db.Payments.AnyAsync(p => p.TxnRef == txnRef)) throw;
                }
            }

            // Địa chỉ trả về tự ghép theo nơi web đang chạy (localhost hoặc Somee)
            var returnUrl = Url.Action(nameof(VnPayReturn), "ThanhToan", null, Request.Scheme);
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

            var link = _vnPay.TaoLinkThanhToan(txnRef, (long)don.TienThanhToanOnline,
                                               $"Thanh toan don {don.Code}", ip, returnUrl);
            return Redirect(link);
        }

        // 2. VNPay đưa trình duyệt của khách quay về đây
        [AllowAnonymous]
        public async Task<IActionResult> VnPayReturn()
        {
            var kq = _vnPay.DocKetQua(Request.Query);
            if (kq.ChuKyHopLe)
                await CapNhatKetQua(kq);   // localhost không nhận được IPN nên Return cũng cập nhật

            if (kq.ChuKyHopLe)   // chữ ký sai thì không tra cứu, không hiện thông tin đơn
            {
                var payment = await _db.Payments.Include(p => p.Order)
                                                .FirstOrDefaultAsync(p => p.TxnRef == kq.TxnRef);
                ViewBag.MaDon = payment?.Order?.Code;
                ViewBag.OrderId = payment?.OrderId;
                var don = payment?.Order;
                var conGiuCho = don != null && don.Status == OrderStatus.ChoThanhToan
                                && don.HoldExpiresAt > BookingRules.Now();
                ViewBag.ConGiuCho = conGiuCho;
                ViewBag.DonDaHuy = don?.Status == OrderStatus.DaHuy;

                // Thất bại hoặc khách hủy mà đơn còn giữ chỗ: chủ đơn được về trang chọn lại cách thanh toán
                if (!kq.ThanhCong && conGiuCho && don.UserId == User.FindFirstValue(ClaimTypes.NameIdentifier))
                {
                    TempData["VnPayLoi"] = kq.MaPhanHoi == "24" ? "Bạn đã hủy thanh toán" : "Thanh toán chưa thành công";
                    return await _db.Appointments.AnyAsync(a => a.OrderId == don.Id)
                        ? RedirectToAction("Held", "Booking", new { id = don.Id })
                        : RedirectToAction("Details", "Orders", new { code = don.Code });
                }
            }
            return View("KetQua", kq);
        }

        // 3. Máy chủ VNPay gọi thẳng vào đây (chỉ chạy được khi web có địa chỉ công khai, ví dụ Somee)
        [AllowAnonymous]
        public async Task<IActionResult> VnPayIpn()
        {
            try
            {
                var kq = _vnPay.DocKetQua(Request.Query);
                if (!kq.ChuKyHopLe)
                    return Json(new { RspCode = "97", Message = "Invalid signature" });

                var ma = await CapNhatKetQua(kq);
                return ma switch
                {
                    "00" => Json(new { RspCode = "00", Message = "Confirm Success" }),
                    "01" => Json(new { RspCode = "01", Message = "Order not found" }),
                    "02" => Json(new { RspCode = "02", Message = "Order already confirmed" }),
                    "04" => Json(new { RspCode = "04", Message = "Invalid amount" }),
                    _    => Json(new { RspCode = "99", Message = "Unknown error" })
                };
            }
            catch
            {
                return Json(new { RspCode = "99", Message = "Unknown error" });
            }
        }

        // Dùng chung cho Return và IPN. Gọi 2 lần vẫn chỉ cập nhật 1 lần.
        private async Task<string> CapNhatKetQua(VnPayKetQua kq)
        {
            var orderId = await _db.Payments.Where(p => p.TxnRef == kq.TxnRef)
                .Select(p => (int?)p.OrderId).FirstOrDefaultAsync();
            if (orderId == null) return "01";                       // không có giao dịch này

            // Khóa dòng đơn để Return, IPN và thao tác đổi cách trả không ghi đè nhau (không cộng tiền 2 lần)
            await using var tx = await _db.Database.BeginTransactionAsync();
            await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM Orders WITH (UPDLOCK, ROWLOCK) WHERE Id = {orderId.Value}");

            var payment = await _db.Payments
                .Include(p => p.Order).ThenInclude(o => o.Appointments)
                .FirstAsync(p => p.TxnRef == kq.TxnRef);

            if (kq.SoTien != (long)payment.Amount) return "04";     // số tiền không khớp
            if (payment.Status != PaymentStatus.ChoXuLy) return "02"; // đã xử lý rồi

            payment.ResponseCode = kq.MaPhanHoi;
            payment.TransactionNo = kq.MaGiaoDichVnPay;

            if (kq.ThanhCong)
            {
                payment.Status = PaymentStatus.ThanhCong;
                payment.PaidAt = BookingRules.Now();

                var don = payment.Order;
                if (don.Status == OrderStatus.ChoThanhToan)
                {
                    don.Status = OrderStatus.DaXacNhan;
                    don.HoldExpiresAt = null;     // đã thanh toán, không còn giữ chỗ
                    don.PaidAmount += payment.Amount;   // Bước 3: ghi số đã thanh toán (cọc hoặc cả đơn) để tính hoàn khi hủy
                    don.UpdatedAt = BookingRules.Now();
                    foreach (var lh in don.Appointments.Where(a => a.Status == OrderStatus.ChoThanhToan))
                        lh.Status = OrderStatus.DaXacNhan;
                                        // Các lần bấm thanh toán trước đó của cùng đơn mà chưa có kết quả -> đánh dấu thất bại
                    var lanThuCu = await _db.Payments
                        .Where(p => p.OrderId == don.Id && p.Id != payment.Id && p.Status == PaymentStatus.ChoXuLy)
                        .ToListAsync();
                    foreach (var p in lanThuCu) p.Status = PaymentStatus.ThatBai;
                }
                else
                {
                    GhiTienDenMuon(don, payment);
                }
            }
            else
            {
                payment.Status = PaymentStatus.ThatBai;  // đơn vẫn "Chờ thanh toán" đến hết 10 phút
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return "00";
        }

        // Tiền VNPay về khi đơn không còn chờ thanh toán (khách đã đổi cách trả, hoặc đơn đã hủy)
        private static void GhiTienDenMuon(Order don, Payment payment)
        {
            if (don.Status == OrderStatus.DaHuy)
            {
                // Đơn đã hủy: ghi số đã trả và chờ tiệm hoàn tay
                payment.Provider = don.PaymentMethod == PaymentMethod.VNPay ? Payment.DenSauHuy : Payment.DenSauDoiCach;
                don.PaidAmount += payment.Amount;
                don.RefundAmount += payment.Amount;
                don.RefundStatus = TrangThaiHoan.ChoHoan;
            }
            else if (don.PaymentMethod != PaymentMethod.VNPay)
            {
                payment.Provider = Payment.DenSauDoiCach;
                // Chỉ ghi vào đơn khi tiệm chưa thu: chưa check-in, chưa giao. Trường hợp còn lại chỉ gắn nhãn cho Admin kiểm tra.
                if (don.Status != OrderStatus.DaXacNhan || don.DeliveryStatus == DeliveryStatus.DaGiao) return;
                don.PaidAmount += payment.Amount;
                don.PaymentMethod = PaymentMethod.VNPay;          // trạng thái xử lý giữ nguyên
            }
            else return;
            don.UpdatedAt = BookingRules.Now();
        }

        private IActionResult KetQuaLoi(string maDon, string thongBao)
        {
            ViewBag.MaDon = maDon;
            return View("KetQua", new VnPayKetQua { ChuKyHopLe = true, ThanhCong = false, ThongBao = thongBao });
        }
    }
}
