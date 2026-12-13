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
            _db.Payments.Add(new Payment
            {
                OrderId = don.Id,
                TxnRef = txnRef,
                Amount = don.TienThanhToanOnline,
                Status = PaymentStatus.ChoXuLy
            });
            await _db.SaveChangesAsync();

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
            var payment = await _db.Payments
                .Include(p => p.Order).ThenInclude(o => o.Appointments)
                .FirstOrDefaultAsync(p => p.TxnRef == kq.TxnRef);

            if (payment == null) return "01";                       // không có giao dịch này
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
            }
            else
            {
                payment.Status = PaymentStatus.ThatBai;  // đơn vẫn "Chờ thanh toán" đến hết 10 phút
            }

            await _db.SaveChangesAsync();
            return "00";
        }

        private IActionResult KetQuaLoi(string maDon, string thongBao)
        {
            ViewBag.MaDon = maDon;
            return View("KetQua", new VnPayKetQua { ChuKyHopLe = true, ThanhCong = false, ThongBao = thongBao });
        }
    }
}
