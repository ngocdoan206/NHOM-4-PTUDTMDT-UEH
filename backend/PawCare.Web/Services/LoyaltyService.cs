using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

public record KetQuaDiem(bool Ok, string Message);

// Khách hàng thân thiết: sổ cái điểm, đổi điểm lấy voucher, thu hồi, điều chỉnh, hạng và quà hạng Vàng.
// Số dư không lưu sẵn mà tính từ các lô điểm trong sổ cái (LoyaltyTransaction.ConLai), nên mọi thay đổi đều có một dòng sổ cái.
public class LoyaltyService(ApplicationDbContext db)
{
    // ================================================================ Hàm dùng chung

    // Lấy tài khoản điểm của khách, chưa có thì tạo mới (chỉ thêm vào context, người gọi tự SaveChanges)
    public static async Task<LoyaltyAccount> LayTaiKhoanAsync(ApplicationDbContext ctx, string userId, DateTime now)
    {
        var acc = await ctx.LoyaltyAccounts.FirstOrDefaultAsync(a => a.UserId == userId);
        if (acc == null)
        {
            acc = new LoyaltyAccount { UserId = userId, Tier = HangThanhVien.ThanhVien, TierSince = now, UpdatedAt = now };
            ctx.LoyaltyAccounts.Add(acc);
        }
        return acc;
    }

    // Số dư: lô còn hạn và đã qua thời gian chờ là dùng được; lô còn trong thời gian chờ là điểm chờ. Không bao giờ âm.
    public static async Task<SoDuDiem> SoDuAsync(ApplicationDbContext ctx, string userId, DateTime now)
    {
        var lo = await ctx.LoyaltyTransactions.AsNoTracking()
            .Where(t => t.UserId == userId && t.ConLai > 0 && (t.ExpiresAt == null || t.ExpiresAt > now))
            .Select(t => new { t.ConLai, t.AvailableAt })
            .ToListAsync();
        var dung = lo.Where(l => l.AvailableAt == null || l.AvailableAt <= now).Sum(l => l.ConLai);
        var cho = lo.Where(l => l.AvailableAt != null && l.AvailableAt > now).Sum(l => l.ConLai);
        return new SoDuDiem(Math.Max(0, dung), Math.Max(0, cho));
    }

    // Chi tiêu 12 tháng gần nhất: tổng tiền tính điểm của các bút toán Cộng, trừ phần đã thu hồi
    public static async Task<decimal> ChiTieu12ThangAsync(ApplicationDbContext ctx, string userId, DateTime now)
    {
        var tu = now.AddMonths(-LoyaltyRules.ThangTinhHang);
        var tong = await ctx.LoyaltyTransactions
            .Where(t => t.UserId == userId && (t.Type == LoyaltyTxType.Cong || t.Type == LoyaltyTxType.ThuHoi)
                        && t.ThoiDiemHoanTat >= tu)
            .SumAsync(t => (decimal?)t.SoTienTinhDiem) ?? 0m;
        return Math.Max(0m, tong);
    }

    // Hạng đang áp dụng của khách (hạng lưu trong tài khoản; chưa có tài khoản là hạng Thành viên)
    public static async Task<ThongTinHang> HangHienTaiAsync(ApplicationDbContext ctx, string userId)
    {
        var tier = await ctx.LoyaltyAccounts.AsNoTracking().Where(a => a.UserId == userId)
            .Select(a => (HangThanhVien?)a.Tier).FirstOrDefaultAsync();
        return LoyaltyRules.ThongTin(tier ?? HangThanhVien.ThanhVien);
    }

    // Trừ điểm vào các lô còn hạn, lô sắp hết hạn dùng trước. Trả về số điểm chưa trừ được.
    private static async Task<int> TruLoAsync(ApplicationDbContext ctx, string userId, int so, DateTime now, bool gomCaDiemCho)
    {
        var con = so;
        var q = ctx.LoyaltyTransactions
            .Where(t => t.UserId == userId && t.ConLai > 0 && (t.ExpiresAt == null || t.ExpiresAt > now));
        if (!gomCaDiemCho) q = q.Where(t => t.AvailableAt == null || t.AvailableAt <= now);
        var lo = await q.OrderBy(t => t.ExpiresAt).ThenBy(t => t.Id).ToListAsync();
        foreach (var l in lo)
        {
            if (con <= 0) break;
            var tru = Math.Min(l.ConLai, con);
            l.ConLai -= tru;
            con -= tru;
        }
        return con;
    }

    // Ghi nhận khi đơn chuyển sang Hoàn tất. Là hàm duy nhất cho cả hai đường Hoàn tất của AdminOrderService.
    // Gọi trước SaveChanges của lần đổi trạng thái để điểm và đơn nằm chung một transaction.
    // Chỉ đơn có tài khoản mới có điểm. Chỉ mục duy nhất (OrderId, Cộng) là khóa cuối chống cộng đôi.
    public static async Task GhiNhanHoanTatAsync(ApplicationDbContext ctx, Order order)
    {
        if (string.IsNullOrEmpty(order.UserId)) return;
        if (await ctx.LoyaltyTransactions.AnyAsync(t => t.OrderId == order.Id && t.Type == LoyaltyTxType.Cong)) return;

        var now = BookingRules.Now();
        var acc = await LayTaiKhoanAsync(ctx, order.UserId, now);

        // Hạng áp cho đơn là hạng trước khi ghi nhận đơn này
        var tien = Math.Max(0m, order.Subtotal - order.Discount);
        var diem = LoyaltyRules.DiemTichLuy(tien, LoyaltyRules.ThongTin(acc.Tier));

        // Điểm nợ (do thu hồi không đủ) được trừ trước ở lần cộng này
        var traNo = Math.Min(acc.DiemNo, diem);
        acc.DiemNo -= traNo;

        ctx.LoyaltyTransactions.Add(new LoyaltyTransaction
        {
            UserId = order.UserId, Type = LoyaltyTxType.Cong, Points = diem, ConLai = diem - traNo,
            AvailableAt = now.AddDays(LoyaltyRules.ChoDiemNgay), ExpiresAt = now.AddMonths(LoyaltyRules.HanDiemThang),
            OrderId = order.Id, SoTienTinhDiem = tien, ThoiDiemHoanTat = now, CreatedAt = now,
            Note = $"Hoàn tất đơn {order.Code}"
        });
        if (traNo > 0)
        {
            ctx.LoyaltyTransactions.Add(new LoyaltyTransaction
            {
                UserId = order.UserId, Type = LoyaltyTxType.ThuHoi, Points = -traNo, OrderId = order.Id, CreatedAt = now,
                Note = $"Trừ điểm nợ vào đơn {order.Code}"
            });
        }

        // Lên hạng ngay khi chi tiêu 12 tháng (kể cả đơn này) đạt ngưỡng
        var chiTieu = await ChiTieu12ThangAsync(ctx, order.UserId, now) + tien;
        var dat = LoyaltyRules.HangTheoChiTieu(chiTieu);
        if (dat.Hang > acc.Tier)
        {
            acc.Tier = dat.Hang;
            acc.TierSince = now;
            acc.TierGraceUntil = null;
        }
        else if (dat.Hang == acc.Tier)
        {
            acc.TierGraceUntil = null;   // Chi tiêu đã đủ giữ hạng nên bỏ ân hạn
        }
        acc.UpdatedAt = now;
    }

    // ================================================================ Khách

    public async Task<LoyaltyPageViewModel> BuildPageAsync(string userId)
    {
        var now = BookingRules.Now();
        var acc = await db.LoyaltyAccounts.AsNoTracking().FirstOrDefaultAsync(a => a.UserId == userId);
        var hang = LoyaltyRules.ThongTin(acc?.Tier ?? HangThanhVien.ThanhVien);
        var soDu = await SoDuAsync(db, userId, now);
        var chiTieu = await ChiTieu12ThangAsync(db, userId, now);
        var tiep = LoyaltyRules.HangTiepTheo(hang);

        var vm = new LoyaltyPageViewModel
        {
            DiemDungDuoc = soDu.DungDuoc, DiemDangCho = soDu.DangCho, DiemNo = acc?.DiemNo ?? 0,
            ChiTieu12Thang = chiTieu, Hang = hang, HangTiep = tiep, AnHanDen = acc?.TierGraceUntil, TienDoPhanTram = 100
        };
        if (tiep != null)
        {
            vm.ConThieu = Math.Max(0, tiep.NguongChiTieu - chiTieu);
            var khoang = tiep.NguongChiTieu - hang.NguongChiTieu;
            vm.TienDoPhanTram = khoang <= 0 ? 100 : (int)Math.Clamp((chiTieu - hang.NguongChiTieu) * 100 / khoang, 0, 100);
        }

        // Quà hằng năm của hạng Vàng: cấp ngay khi khách mở trang nếu năm hạng này chưa nhận (tác vụ nền cũng làm việc này)
        if (acc != null && hang.QuaVang) await CapQuaVangNeuChuaAsync(acc, now);

        var han = now.AddDays(30);
        var sap = await db.LoyaltyTransactions.AsNoTracking()
            .Where(t => t.UserId == userId && t.ConLai > 0 && t.ExpiresAt != null && t.ExpiresAt > now && t.ExpiresAt <= han)
            .Select(t => new { t.ConLai, t.ExpiresAt }).ToListAsync();
        vm.DiemSapHetHan = sap.Sum(x => x.ConLai);
        vm.NgaySapHetHan = sap.Count == 0 ? null : sap.Min(x => x.ExpiresAt);

        vm.MaChuaDung = await db.Vouchers.CountAsync(v => v.OwnerUserId == userId && v.Source == VoucherSource.Loyalty
                                                          && v.IsActive && v.EndAt > now && v.UsedCount == 0);
        var dauThang = new DateTime(now.Year, now.Month, 1);
        vm.LanDoiThangNay = await db.LoyaltyTransactions.CountAsync(t => t.UserId == userId
                                                                        && t.Type == LoyaltyTxType.DoiVoucher && t.CreatedAt >= dauThang);

        vm.LichSu = await db.LoyaltyTransactions.AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
            .Take(50)
            .Select(t => new LichSuDiem(t.CreatedAt, t.Note, t.Points, t.ExpiresAt, t.AvailableAt))
            .ToListAsync();

        vm.VoucherCuaToi = await db.Vouchers.AsNoTracking()
            .Where(v => v.OwnerUserId == userId)
            .OrderByDescending(v => v.Id).Take(20).ToListAsync();
        return vm;
    }

    // Đổi điểm lấy voucher: trừ điểm và tạo voucher trong một transaction.
    // Dòng tài khoản bị khóa ngay đầu transaction nên hai lần đổi cùng lúc của một khách chạy nối tiếp nhau.
    public async Task<(bool Ok, string Message, Voucher Voucher)> DoiDiemAsync(string userId, int diem)
    {
        var loi = LoyaltyRules.KiemTraSoDiemDoi(diem);
        if (loi != null) return (false, loi, null);

        var now = BookingRules.Now();
        await using var tx = await db.Database.BeginTransactionAsync();

        var khoa = await db.LoyaltyAccounts.Where(a => a.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.UpdatedAt, now));
        if (khoa == 0) return (false, "Bạn chưa có điểm để đổi.", null);

        var acc = await db.LoyaltyAccounts.AsNoTracking().FirstAsync(a => a.UserId == userId);
        if (acc.DiemNo > 0)
            return (false, $"Bạn đang nợ {acc.DiemNo:N0} điểm do thu hồi, chưa đổi điểm được cho đến khi trừ hết.", null);

        var chuaDung = await db.Vouchers.CountAsync(v => v.OwnerUserId == userId && v.Source == VoucherSource.Loyalty
                                                         && v.IsActive && v.EndAt > now && v.UsedCount == 0);
        if (chuaDung >= LoyaltyRules.MaChuaDungToiDa)
            return (false, $"Bạn đang có {chuaDung} mã điểm chưa dùng, hãy dùng bớt trước khi đổi thêm (tối đa {LoyaltyRules.MaChuaDungToiDa}).", null);

        var dauThang = new DateTime(now.Year, now.Month, 1);
        var daDoi = await db.LoyaltyTransactions.CountAsync(t => t.UserId == userId
                                                                && t.Type == LoyaltyTxType.DoiVoucher && t.CreatedAt >= dauThang);
        if (daDoi >= LoyaltyRules.LanDoiToiDaMoiThang)
            return (false, $"Bạn đã đổi {daDoi} lần trong tháng này (tối đa {LoyaltyRules.LanDoiToiDaMoiThang} lần).", null);

        var soDu = await SoDuAsync(db, userId, now);
        if (soDu.DungDuoc < diem)
            return (false, $"Điểm dùng được của bạn là {soDu.DungDuoc:N0} (còn {soDu.DangCho:N0} điểm đang chờ), chưa đủ để đổi {diem:N0} điểm.", null);

        await TruLoAsync(db, userId, diem, now, gomCaDiemCho: false);

        string ma;
        do { ma = LoyaltyRules.MaVoucherNgauNhien(); } while (await db.Vouchers.AnyAsync(v => v.Code == ma));
        var giaTri = LoyaltyRules.GiaTriVoucher(diem);
        var voucher = new Voucher
        {
            Code = ma, DiscountType = DiscountType.SoTien, Value = giaTri, MinOrder = LoyaltyRules.DonToiThieuVoucher(diem),
            UsageLimit = 1, PerUserLimit = 1, Audience = VoucherAudience.TatCa,
            StartAt = now, EndAt = now.AddDays(LoyaltyRules.HanVoucherNgay), IsActive = true,
            OwnerUserId = userId, Source = VoucherSource.Loyalty
        };
        db.Vouchers.Add(voucher);
        await db.SaveChangesAsync();   // Lấy Id voucher để ghi vào sổ cái

        db.LoyaltyTransactions.Add(new LoyaltyTransaction
        {
            UserId = userId, Type = LoyaltyTxType.DoiVoucher, Points = -diem, VoucherId = voucher.Id, CreatedAt = now,
            Note = $"Đổi {diem:N0} điểm lấy mã {ma} (giảm {giaTri:N0} ₫)"
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return (true, $"Đã đổi {diem:N0} điểm lấy mã {ma}: giảm {giaTri:N0} ₫ cho đơn từ {voucher.MinOrder:N0} ₫.", voucher);
    }

    // ================================================================ Admin

    public async Task<AdminDiemIndexViewModel> TimKhachAsync(string q)
    {
        var now = BookingRules.Now();
        q = q?.Trim();
        var users = string.IsNullOrEmpty(q)
            ? await db.LoyaltyAccounts.AsNoTracking().OrderByDescending(a => a.UpdatedAt).Take(20)
                .Join(db.Users, a => a.UserId, u => u.Id, (a, u) => new { u.Id, u.Email, u.FullName }).ToListAsync()
            : await db.Users.AsNoTracking()
                .Where(u => u.Email.Contains(q) || u.FullName.Contains(q) || u.PhoneNumber.Contains(q))
                .OrderBy(u => u.Email).Take(20).Select(u => new { u.Id, u.Email, u.FullName }).ToListAsync();

        var vm = new AdminDiemIndexViewModel { Q = q };
        foreach (var u in users)
        {
            var acc = await db.LoyaltyAccounts.AsNoTracking().FirstOrDefaultAsync(a => a.UserId == u.Id);
            var soDu = await SoDuAsync(db, u.Id, now);
            vm.Rows.Add(new AdminDiemRow(u.Id, u.Email, u.FullName, soDu.DungDuoc, soDu.DangCho, acc?.DiemNo ?? 0,
                LoyaltyRules.ThongTin(acc?.Tier ?? HangThanhVien.ThanhVien)));
        }
        return vm;
    }

    public async Task<AdminDiemDetailViewModel> ChiTietAsync(string userId)
    {
        var now = BookingRules.Now();
        var u = await db.Users.AsNoTracking().Where(x => x.Id == userId)
            .Select(x => new { x.Id, x.Email, x.FullName }).FirstOrDefaultAsync();
        if (u == null) return null;
        var acc = await db.LoyaltyAccounts.AsNoTracking().FirstOrDefaultAsync(a => a.UserId == userId);
        var soDu = await SoDuAsync(db, userId, now);
        return new AdminDiemDetailViewModel
        {
            UserId = u.Id, Email = u.Email, HoTen = u.FullName, DungDuoc = soDu.DungDuoc, DangCho = soDu.DangCho,
            DiemNo = acc?.DiemNo ?? 0, ChiTieu12Thang = await ChiTieu12ThangAsync(db, userId, now),
            Hang = LoyaltyRules.ThongTin(acc?.Tier ?? HangThanhVien.ThanhVien), AnHanDen = acc?.TierGraceUntil,
            SoCai = await db.LoyaltyTransactions.AsNoTracking().Where(t => t.UserId == userId)
                .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id).Take(100).ToListAsync()
        };
    }

    // Điều chỉnh tay: bắt buộc lý do, ghi người làm, tối đa ±5.000 điểm mỗi lần. Không sửa bản ghi cũ; muốn sửa thì điều chỉnh ngược lại.
    public async Task<KetQuaDiem> DieuChinhAsync(string userId, int diem, string lyDo, string nguoiLam)
    {
        if (diem == 0 || Math.Abs(diem) > LoyaltyRules.DiemDieuChinhToiDa)
            return new(false, $"Số điểm điều chỉnh phải khác 0 và không quá ±{LoyaltyRules.DiemDieuChinhToiDa:N0}.");
        if (string.IsNullOrWhiteSpace(lyDo) || lyDo.Trim().Length < 5)
            return new(false, "Vui lòng nhập lý do (ít nhất 5 ký tự).");
        if (!await db.Users.AnyAsync(u => u.Id == userId)) return new(false, "Không tìm thấy khách.");

        var now = BookingRules.Now();
        lyDo = lyDo.Trim();
        await using var tx = await db.Database.BeginTransactionAsync();

        await LayTaiKhoanAsync(db, userId, now);
        await db.SaveChangesAsync();   // Bảo đảm có dòng tài khoản để khóa
        await db.LoyaltyAccounts.Where(a => a.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.UpdatedAt, now));

        if (diem > 0)
        {
            db.LoyaltyTransactions.Add(new LoyaltyTransaction
            {
                UserId = userId, Type = LoyaltyTxType.DieuChinh, Points = diem, ConLai = diem,
                AvailableAt = now, ExpiresAt = now.AddMonths(LoyaltyRules.HanDiemThang),
                CreatedAt = now, CreatedBy = nguoiLam, Note = $"Admin cộng điểm: {lyDo}"
            });
        }
        else
        {
            var soDu = await SoDuAsync(db, userId, now);
            if (-diem > soDu.DungDuoc + soDu.DangCho)
                return new(false, $"Khách chỉ còn {soDu.DungDuoc + soDu.DangCho:N0} điểm, không trừ được {-diem:N0} điểm.");
            await TruLoAsync(db, userId, -diem, now, gomCaDiemCho: true);
            db.LoyaltyTransactions.Add(new LoyaltyTransaction
            {
                UserId = userId, Type = LoyaltyTxType.DieuChinh, Points = diem,
                CreatedAt = now, CreatedBy = nguoiLam, Note = $"Admin trừ điểm: {lyDo}"
            });
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true, $"Đã điều chỉnh {diem:+#,0;-#,0} điểm.");
    }

    // Thu hồi điểm của một đơn bị hoàn tiền sau khi đã cộng điểm. Thu theo thứ tự: điểm của chính đơn đó (đang chờ),
    // rồi điểm dùng được. Không đủ thì phần thiếu ghi thành điểm nợ, số dư không bao giờ âm.
    public async Task<KetQuaDiem> ThuHoiDonAsync(string userId, string maDon, string lyDo, string nguoiLam)
    {
        if (string.IsNullOrWhiteSpace(lyDo) || lyDo.Trim().Length < 5)
            return new(false, "Vui lòng nhập lý do (ít nhất 5 ký tự).");
        maDon = maDon?.Trim() ?? "";
        var order = await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Code == maDon && o.UserId == userId);
        if (order == null) return new(false, "Không tìm thấy đơn này của khách.");

        var now = BookingRules.Now();
        await using var tx = await db.Database.BeginTransactionAsync();

        await db.LoyaltyAccounts.Where(a => a.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.UpdatedAt, now));
        var cong = await db.LoyaltyTransactions.FirstOrDefaultAsync(t => t.OrderId == order.Id && t.Type == LoyaltyTxType.Cong);
        if (cong == null) return new(false, "Đơn này chưa được cộng điểm.");
        if (await db.LoyaltyTransactions.AnyAsync(t => t.OrderId == order.Id && t.Type == LoyaltyTxType.ThuHoi && t.SoTienTinhDiem < 0))
            return new(false, "Đơn này đã được thu hồi điểm trước đó.");

        var acc = await LayTaiKhoanAsync(db, userId, now);
        var can = cong.Points;
        var tuLoDon = Math.Min(cong.ConLai, can);
        cong.ConLai -= tuLoDon;
        can -= tuLoDon;
        if (can > 0) can = await TruLoAsync(db, userId, can, now, gomCaDiemCho: false);
        acc.DiemNo += can;
        acc.UpdatedAt = now;

        db.LoyaltyTransactions.Add(new LoyaltyTransaction
        {
            UserId = userId, Type = LoyaltyTxType.ThuHoi, Points = -(cong.Points - can), OrderId = order.Id,
            SoTienTinhDiem = -cong.SoTienTinhDiem, ThoiDiemHoanTat = cong.ThoiDiemHoanTat,
            CreatedAt = now, CreatedBy = nguoiLam,
            Note = $"Thu hồi điểm đơn {order.Code}: {lyDo.Trim()}" + (can > 0 ? $" (còn nợ {can:N0} điểm)" : "")
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true, can > 0
            ? $"Đã thu hồi điểm đơn {order.Code}, khách còn nợ {can:N0} điểm."
            : $"Đã thu hồi {cong.Points:N0} điểm của đơn {order.Code}.");
    }

    // ================================================================ Tác vụ định kỳ

    // Chạy mỗi giờ: trừ điểm hết hạn, xét xuống hạng (ân hạn 30 ngày), tặng quà hạng Vàng.
    // Điểm chờ tự thành dùng được khi qua AvailableAt nên không cần bước "mở điểm chờ".
    public async Task ChayDinhKyAsync(CancellationToken ct)
    {
        var now = BookingRules.Now();

        // 1. Điểm hết hạn
        var het = await db.LoyaltyTransactions
            .Where(t => t.ConLai > 0 && t.ExpiresAt != null && t.ExpiresAt <= now).ToListAsync(ct);
        foreach (var nhom in het.GroupBy(t => t.UserId))
        {
            var tong = nhom.Sum(t => t.ConLai);
            foreach (var t in nhom) t.ConLai = 0;
            db.LoyaltyTransactions.Add(new LoyaltyTransaction
            {
                UserId = nhom.Key, Type = LoyaltyTxType.HetHan, Points = -tong, CreatedAt = now,
                Note = $"{tong:N0} điểm hết hạn sau {LoyaltyRules.HanDiemThang} tháng"
            });
        }
        if (het.Count > 0) await db.SaveChangesAsync(ct);

        // 2. Xuống hạng có ân hạn
        var taiKhoan = await db.LoyaltyAccounts.ToListAsync(ct);
        foreach (var acc in taiKhoan)
        {
            var chiTieu = await ChiTieu12ThangAsync(db, acc.UserId, now);
            var dat = LoyaltyRules.HangTheoChiTieu(chiTieu);
            if (dat.Hang < acc.Tier)
            {
                if (acc.TierGraceUntil == null)
                    acc.TierGraceUntil = now.AddDays(LoyaltyRules.AnHanXuongHangNgay);
                else if (now >= acc.TierGraceUntil)
                {
                    acc.Tier = dat.Hang;
                    acc.TierSince = now;
                    acc.TierGraceUntil = null;
                }
            }
            else
            {
                acc.TierGraceUntil = null;
            }
        }
        await db.SaveChangesAsync(ct);

        // 3. Quà hạng Vàng
        var vang = await db.LoyaltyAccounts.AsNoTracking().Where(a => a.Tier == HangThanhVien.Vang).ToListAsync(ct);
        foreach (var acc in vang) await CapQuaVangNeuChuaAsync(acc, now, ct);
    }

    // Mỗi năm hạng tặng đúng một mã giảm 10% (tối đa 150.000 ₫). Chỉ mục duy nhất (UserId, NamHang) chặn tặng hai lần.
    // Xuống hạng thì mã đã tặng vẫn dùng được đến hết hạn.
    public async Task<Voucher> CapQuaVangNeuChuaAsync(LoyaltyAccount acc, DateTime now, CancellationToken ct = default)
    {
        if (acc.Tier != HangThanhVien.Vang) return null;
        var nam = LoyaltyRules.NamHang(acc.TierSince, now);
        if (await db.LoyaltyTransactions.AnyAsync(t => t.UserId == acc.UserId && t.Type == LoyaltyTxType.QuaVang && t.NamHang == nam, ct))
            return null;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            string ma;
            do { ma = LoyaltyRules.MaVoucherNgauNhien(); } while (await db.Vouchers.AnyAsync(v => v.Code == ma, ct));
            var voucher = new Voucher
            {
                Code = ma, DiscountType = DiscountType.PhanTram, Value = LoyaltyRules.QuaVangPhanTram,
                MaxDiscount = LoyaltyRules.QuaVangGiamToiDa, MinOrder = LoyaltyRules.QuaVangDonToiThieu,
                UsageLimit = 1, PerUserLimit = 1, Audience = VoucherAudience.TatCa,
                StartAt = now, EndAt = now.AddDays(LoyaltyRules.HanVoucherNgay), IsActive = true,
                OwnerUserId = acc.UserId, Source = VoucherSource.Loyalty
            };
            db.Vouchers.Add(voucher);
            await db.SaveChangesAsync(ct);

            db.LoyaltyTransactions.Add(new LoyaltyTransaction
            {
                UserId = acc.UserId, Type = LoyaltyTxType.QuaVang, Points = 0, VoucherId = voucher.Id, NamHang = nam,
                CreatedAt = now, Note = $"Quà tặng hạng Vàng năm {nam}: mã {ma} giảm {LoyaltyRules.QuaVangPhanTram}%"
            });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return voucher;
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();   // Có nơi khác vừa tặng trước (vi phạm chỉ mục duy nhất): bỏ phần vừa thêm
            return null;
        }
    }
}
