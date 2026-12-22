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

    // Tóm tắt điểm cho đơn đang đặt, dùng đúng hạng, chi tiêu và điểm nợ hiện tại của khách
    public static async Task<GoiYDonHang> GoiYDonAsync(ApplicationDbContext ctx, string userId, decimal tienTinhDiem)
    {
        var acc = await ctx.LoyaltyAccounts.AsNoTracking().Where(a => a.UserId == userId)
            .Select(a => new { a.Tier, a.DiemNo }).FirstOrDefaultAsync();
        var hang = LoyaltyRules.ThongTin(acc?.Tier ?? HangThanhVien.ThanhVien);
        var chiTieu = await ChiTieu12ThangAsync(ctx, userId, BookingRules.Now());
        return LoyaltyRules.GoiY(hang, chiTieu, tienTinhDiem, acc?.DiemNo ?? 0);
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
    // hoanTatLuc: thời điểm hoàn tất; để trống = bây giờ. Chỉ dữ liệu demo truyền mốc quá khứ, luồng thật luôn dùng giờ hiện tại.
    public static async Task GhiNhanHoanTatAsync(ApplicationDbContext ctx, Order order, DateTime? hoanTatLuc = null)
    {
        if (string.IsNullOrEmpty(order.UserId)) return;
        if (await ctx.LoyaltyTransactions.AnyAsync(t => t.OrderId == order.Id && t.Type == LoyaltyTxType.Cong)) return;

        var now = hoanTatLuc ?? BookingRules.Now();
        // Khóa dòng tài khoản (nếu đã có) trong transaction của lần đổi trạng thái: hoàn tất đơn, đổi điểm, thu hồi
        // của cùng một khách chạy nối tiếp nhau, không ghi đè điểm nợ của nhau
        await ctx.LoyaltyAccounts.Where(a => a.UserId == order.UserId)
            .ExecuteUpdateAsync(x => x.SetProperty(a => a.UpdatedAt, now));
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

        // Quà hằng năm của hạng Vàng: cấp khi khách mở trang nếu năm hạng này chưa nhận và đã qua thời gian chờ đổi trả
        // kể từ khi lên hạng (tác vụ nền cũng làm việc này). Chưa tới ngày thì báo ngày được tặng.
        if (acc != null && hang.QuaVang)
        {
            await CapQuaVangNeuChuaAsync(acc, now);
            var tu = LoyaltyRules.NgayTangQuaVang(acc.TierSince);
            if (tu > now) vm.QuaVangTu = tu;
        }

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

    // Danh sách Admin: mọi khách trừ tài khoản Admin; khách chưa có tài khoản điểm hiện hạng Thành viên, 0 điểm
    // (chỉ đọc, không tạo dòng nào). Số dư và chi tiêu tính bằng MỘT truy vấn gom nhóm theo khách (không N+1),
    // đúng cùng điều kiện với SoDuAsync và ChiTieu12ThangAsync. Lọc, sắp xếp, phân trang làm trong bộ nhớ vì
    // số khách của tiệm nhỏ; nếu lên hàng chục nghìn khách thì cần chuyển sang phân trang ở CSDL.
    public async Task<AdminDiemIndexViewModel> TimKhachAsync(AdminDiemQuery query, DateTime? bayGio = null)
    {
        var now = bayGio ?? BookingRules.Now();
        var tu = now.AddMonths(-LoyaltyRules.ThangTinhHang);

        var khach = await (
            from u in db.Users.AsNoTracking()
            where !(from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id
                    where ur.UserId == u.Id && r.Name == SeedData.AdminRole select 1).Any()
            join a in db.LoyaltyAccounts.AsNoTracking() on u.Id equals a.UserId into acc
            from a in acc.DefaultIfEmpty()
            select new { u.Id, u.Email, u.FullName, u.PhoneNumber, u.CreatedAt, Tier = (HangThanhVien?)a.Tier, DiemNo = (int?)a.DiemNo }).ToListAsync();

        var tongHop = (await db.LoyaltyTransactions.AsNoTracking()
            .GroupBy(t => t.UserId)
            .Select(g => new
            {
                UserId = g.Key,
                Dung = g.Sum(t => t.ConLai > 0 && (t.ExpiresAt == null || t.ExpiresAt > now) && (t.AvailableAt == null || t.AvailableAt <= now) ? t.ConLai : 0),
                Cho = g.Sum(t => t.ConLai > 0 && (t.ExpiresAt == null || t.ExpiresAt > now) && t.AvailableAt != null && t.AvailableAt > now ? t.ConLai : 0),
                ChoDen = g.Min(t => t.ConLai > 0 && (t.ExpiresAt == null || t.ExpiresAt > now) && t.AvailableAt != null && t.AvailableAt > now ? t.AvailableAt : null),
                ChiTieu = g.Sum(t => (t.Type == LoyaltyTxType.Cong || t.Type == LoyaltyTxType.ThuHoi) && t.ThoiDiemHoanTat >= tu ? t.SoTienTinhDiem : 0m)
            }).ToListAsync()).ToDictionary(x => x.UserId);

        var dong = khach.Select(k =>
        {
            tongHop.TryGetValue(k.Id, out var th);
            return new AdminDiemRow(k.Id, k.Email, k.FullName, Math.Max(0, th?.Dung ?? 0), Math.Max(0, th?.Cho ?? 0),
                th?.ChoDen, k.DiemNo ?? 0, Math.Max(0m, th?.ChiTieu ?? 0m),
                LoyaltyRules.ThongTin(k.Tier ?? HangThanhVien.ThanhVien));
        }).ToList();
        var ngayTao = khach.ToDictionary(k => k.Id, k => k.CreatedAt);
        var dienThoai = khach.ToDictionary(k => k.Id, k => k.PhoneNumber);

        var vm = new AdminDiemIndexViewModel
        {
            TongKhach = dong.Count,
            TongDiemLuuHanh = dong.Sum(r => (long)r.DungDuoc + r.DangCho)
        };
        foreach (var h in LoyaltyRules.CacHang) vm.KhachTheoHang[h.Hang] = dong.Count(r => r.Hang.Hang == h.Hang);

        // Chuẩn hóa tham số: giá trị lạ về mặc định
        var q = query?.Q?.Trim();
        vm.Q = q;
        vm.Sort = query?.Sort?.ToLowerInvariant() is "hang" or "dungduoc" or "dangcho" or "chitieu" or "moi" ? query.Sort.ToLowerInvariant() : "hang";
        vm.Dir = query?.Dir?.ToLowerInvariant() == "asc" ? "asc" : "desc";
        vm.Hang = query?.Hang?.ToLowerInvariant() is "thanhvien" or "bac" or "vang" ? query.Hang.ToLowerInvariant() : "tatca";

        IEnumerable<AdminDiemRow> loc = dong;
        if (vm.Hang != "tatca")
        {
            var hangLoc = vm.Hang switch { "bac" => HangThanhVien.Bac, "vang" => HangThanhVien.Vang, _ => HangThanhVien.ThanhVien };
            loc = loc.Where(r => r.Hang.Hang == hangLoc);
        }
        if (!string.IsNullOrEmpty(q))
        {
            bool Co(string s) => s != null && s.Contains(q, StringComparison.OrdinalIgnoreCase);
            loc = loc.Where(r => Co(r.Email) || Co(r.HoTen) || Co(dienThoai[r.UserId]));
        }

        var giam = vm.Dir == "desc";
        Func<AdminDiemRow, object> khoa = vm.Sort switch
        {
            "dungduoc" => r => r.DungDuoc,
            "dangcho" => r => r.DangCho,
            "chitieu" => r => r.ChiTieu12Thang,
            "moi" => r => ngayTao[r.UserId],
            _ => r => (int)r.Hang.Hang
        };
        var sx = giam ? loc.OrderByDescending(khoa) : loc.OrderBy(khoa);
        // Mặc định (hạng giảm dần) rồi dùng được giảm dần; các kiểu khác đồng hạng thì xếp theo email cho ổn định
        sx = vm.Sort == "hang" ? sx.ThenByDescending(r => r.DungDuoc).ThenBy(r => r.Email) : sx.ThenBy(r => r.Email);
        var ds = sx.ToList();

        vm.TotalItems = ds.Count;
        vm.TotalPages = Math.Max(1, (int)Math.Ceiling(ds.Count / (double)AdminDiemIndexViewModel.CoTrang));
        vm.Page = Math.Clamp(query?.Page ?? 1, 1, vm.TotalPages);
        vm.Rows = ds.Skip((vm.Page - 1) * AdminDiemIndexViewModel.CoTrang).Take(AdminDiemIndexViewModel.CoTrang).ToList();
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

    // Điều chỉnh tay: bắt buộc lý do (từ 10 ký tự), ghi người làm, tối đa ±5.000 điểm mỗi lần và 10.000 điểm mỗi 24 giờ cho một admin,
    // không được chỉnh cho chính tài khoản mình. Không sửa bản ghi cũ; muốn sửa thì điều chỉnh ngược lại.
    // nguoiLamId là Id tài khoản admin đang đăng nhập, dùng để chặn tự chỉnh cho mình.
    public async Task<KetQuaDiem> DieuChinhAsync(string userId, int diem, string lyDo, string nguoiLam, string nguoiLamId = null)
    {
        var now = BookingRules.Now();
        var tu = now.AddHours(-24);
        var daChinh24h = await db.LoyaltyTransactions
            .Where(t => t.Type == LoyaltyTxType.DieuChinh && t.CreatedBy == nguoiLam && t.CreatedAt >= tu)
            .SumAsync(t => (int?)Math.Abs(t.Points)) ?? 0;
        var loi = LoyaltyRules.KiemTraDieuChinh(diem, lyDo, daChinh24h, nguoiLamId != null && nguoiLamId == userId);
        if (loi != null) return new(false, loi);
        if (!await db.Users.AnyAsync(u => u.Id == userId)) return new(false, "Không tìm thấy khách.");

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
                AvailableAt = now.AddDays(LoyaltyRules.DiemCongTayChoNgay), ExpiresAt = now.AddMonths(LoyaltyRules.HanDiemThang),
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

    // Thu hồi điểm khi đơn bị trả hàng hoặc hoàn tiền. soTienTraLai bỏ trống là trả hết phần còn lại của đơn.
    // Một đơn thu hồi được nhiều lần cho tới khi tổng tiền trả lại bằng tiền tính điểm ban đầu. Số điểm lấy theo tỉ lệ
    // tiền trả lại trên số điểm đơn đã thực nhận (đã trừ phần điểm nợ trả ngay từ đơn đó, để khách không bị trừ hai lần).
    public async Task<KetQuaDiem> ThuHoiDonAsync(string userId, string maDon, string lyDo, string nguoiLam, decimal? soTienTraLai = null)
    {
        if (string.IsNullOrWhiteSpace(lyDo) || lyDo.Trim().Length < 5)
            return new(false, "Vui lòng nhập lý do (ít nhất 5 ký tự).");
        if (soTienTraLai.HasValue && soTienTraLai.Value <= 0) return new(false, "Số tiền trả lại phải lớn hơn 0.");
        maDon = maDon?.Trim() ?? "";
        var order = await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Code == maDon && o.UserId == userId);
        if (order == null) return new(false, "Không tìm thấy đơn này của khách.");

        var now = BookingRules.Now();
        await using var tx = await db.Database.BeginTransactionAsync();

        await db.LoyaltyAccounts.Where(a => a.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.UpdatedAt, now));
        var cong = await db.LoyaltyTransactions.FirstOrDefaultAsync(t => t.OrderId == order.Id && t.Type == LoyaltyTxType.Cong);
        if (cong == null) return new(false, "Đơn này chưa được cộng điểm.");
        if (cong.SoTienTinhDiem <= 0 || cong.Points <= 0) return new(false, "Đơn này không có điểm để thu hồi.");

        var daTra = -(await db.LoyaltyTransactions
            .Where(t => t.OrderId == order.Id && t.Type == LoyaltyTxType.ThuHoi && t.SoTienTinhDiem < 0)
            .SumAsync(t => (decimal?)t.SoTienTinhDiem) ?? 0m);
        var conLai = cong.SoTienTinhDiem - daTra;
        if (conLai <= 0) return new(false, "Đơn này đã được thu hồi hết điểm trước đó.");
        var traLan = soTienTraLai ?? conLai;
        if (traLan > conLai) return new(false, $"Số tiền trả lại vượt phần còn thu hồi được của đơn ({conLai:N0} ₫).");

        // Điểm nợ đã trừ ngay lúc cộng điểm của đơn này nằm sẵn trong sổ cái: không thu lại lần nữa
        var traNo = -(await db.LoyaltyTransactions
            .Where(t => t.OrderId == order.Id && t.Type == LoyaltyTxType.ThuHoi && t.SoTienTinhDiem == 0 && t.Points < 0)
            .SumAsync(t => (int?)t.Points) ?? 0);
        var can = LoyaltyRules.DiemThuHoi(Math.Max(0, cong.Points - traNo), cong.SoTienTinhDiem, daTra, traLan);

        var acc = await LayTaiKhoanAsync(db, userId, now);
        var chiTieuTruoc = await ChiTieu12ThangAsync(db, userId, now);
        var trongKy = cong.ThoiDiemHoanTat >= now.AddMonths(-LoyaltyRules.ThangTinhHang);
        var chiTieuSau = trongKy ? Math.Max(0m, chiTieuTruoc - traLan) : chiTieuTruoc;

        var tuLoDon = Math.Min(cong.ConLai, can);
        cong.ConLai -= tuLoDon;
        var thieu = can - tuLoDon;
        if (thieu > 0) thieu = await TruLoAsync(db, userId, thieu, now, gomCaDiemCho: false);
        acc.DiemNo += thieu;
        acc.UpdatedAt = now;
        var lay = can - thieu;

        var ghiChu = $"Thu hồi điểm đơn {order.Code}: {lyDo.Trim()}";
        if (traLan < cong.SoTienTinhDiem) ghiChu += $" (trả lại {traLan:N0} ₫)";
        if (thieu > 0) ghiChu += $" (còn nợ {thieu:N0} điểm)";
        // Rơi xuống dưới ngưỡng hạng hiện tại thì không hạ hạng ngay: chỉ ghi chú, việc xét hạng đã có ân hạn
        var hangNay = LoyaltyRules.ThongTin(acc.Tier);
        var duoiNguong = chiTieuSau < hangNay.NguongChiTieu;
        if (duoiNguong) ghiChu += $". Chi tiêu 12 tháng còn {chiTieuSau:N0} ₫, dưới ngưỡng hạng {hangNay.Ten}, hạng xét lại theo ân hạn {LoyaltyRules.AnHanXuongHangNgay} ngày";

        db.LoyaltyTransactions.Add(new LoyaltyTransaction
        {
            UserId = userId, Type = LoyaltyTxType.ThuHoi, Points = -lay, OrderId = order.Id,
            SoTienTinhDiem = -traLan, ThoiDiemHoanTat = cong.ThoiDiemHoanTat,
            CreatedAt = now, CreatedBy = nguoiLam, Note = GhiChuNgan(ghiChu)
        });
        var maQua = await VoHieuQuaVangAsync(acc, chiTieuSau, now, nguoiLam);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        var kq = $"Đã thu hồi {lay:N0} điểm của đơn {order.Code}.";
        if (thieu > 0) kq += $" Khách còn nợ {thieu:N0} điểm.";
        if (duoiNguong) kq += $" Chi tiêu 12 tháng còn {chiTieuSau:N0} ₫, hạng sẽ được xét lại theo ân hạn {LoyaltyRules.AnHanXuongHangNgay} ngày.";
        if (maQua != null) kq += $" Đã vô hiệu mã quà hạng Vàng {maQua} (chưa dùng).";
        return new(true, kq);
    }

    // Thu hồi theo Id đơn, dùng cho nút ở trang chi tiết đơn của Admin
    public async Task<KetQuaDiem> ThuHoiTheoIdDonAsync(int orderId, string lyDo, string nguoiLam, decimal? soTienTraLai)
    {
        var o = await db.Orders.AsNoTracking().Where(x => x.Id == orderId)
            .Select(x => new { x.UserId, x.Code }).FirstOrDefaultAsync();
        if (o == null || o.UserId == null) return new(false, "Đơn này không thuộc tài khoản thành viên nên không có điểm.");
        return await ThuHoiDonAsync(o.UserId, o.Code, lyDo, nguoiLam, soTienTraLai);
    }

    // Điểm của một đơn, cho khung "Điểm thành viên" ở trang chi tiết đơn; null nếu đơn chưa được cộng điểm
    public async Task<AdminOrderDiem> ThongTinDiemDonAsync(int orderId)
    {
        var cong = await db.LoyaltyTransactions.AsNoTracking()
            .FirstOrDefaultAsync(t => t.OrderId == orderId && t.Type == LoyaltyTxType.Cong);
        if (cong == null || cong.SoTienTinhDiem <= 0) return null;
        var thuHoi = db.LoyaltyTransactions.AsNoTracking()
            .Where(t => t.OrderId == orderId && t.Type == LoyaltyTxType.ThuHoi && t.SoTienTinhDiem < 0);
        var daTra = -(await thuHoi.SumAsync(t => (decimal?)t.SoTienTinhDiem) ?? 0m);
        var daThu = -(await thuHoi.SumAsync(t => (int?)t.Points) ?? 0);
        return new AdminOrderDiem(cong.Points, cong.SoTienTinhDiem, daTra, Math.Max(0m, cong.SoTienTinhDiem - daTra), daThu);
    }

    // Quà Vàng của năm hạng hiện tại chưa dùng mà chi tiêu 12 tháng (sau thu hồi) không còn đạt hạng Vàng: vô hiệu mã đó.
    // Trả về mã đã vô hiệu, hoặc null. Ghi một dòng sổ cái (0 điểm) để giải thích.
    private async Task<string> VoHieuQuaVangAsync(LoyaltyAccount acc, decimal chiTieuSau, DateTime now, string nguoiLam)
    {
        if (acc.Tier != HangThanhVien.Vang) return null;
        if (chiTieuSau >= LoyaltyRules.ThongTin(HangThanhVien.Vang).NguongChiTieu) return null;
        var nam = LoyaltyRules.NamHang(acc.TierSince, now);
        var voucherId = await db.LoyaltyTransactions
            .Where(t => t.UserId == acc.UserId && t.Type == LoyaltyTxType.QuaVang && t.NamHang == nam)
            .Select(t => t.VoucherId).FirstOrDefaultAsync();
        if (voucherId == null) return null;
        var v = await db.Vouchers.FirstOrDefaultAsync(x => x.Id == voucherId && x.IsActive && x.UsedCount == 0 && x.EndAt > now);
        if (v == null) return null;
        v.IsActive = false;
        db.LoyaltyTransactions.Add(new LoyaltyTransaction
        {
            UserId = acc.UserId, Type = LoyaltyTxType.DieuChinh, Points = 0, VoucherId = v.Id, CreatedAt = now, CreatedBy = nguoiLam,
            Note = GhiChuNgan($"Vô hiệu mã quà hạng Vàng {v.Code}: chi tiêu 12 tháng sau thu hồi còn {chiTieuSau:N0} ₫, không còn đạt hạng Vàng")
        });
        return v.Code;
    }

    // Cột Note tối đa 250 ký tự: cắt bớt để không lỗi khi lý do dài
    private static string GhiChuNgan(string note) => note.Length <= 250 ? note : note[..247] + "...";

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

    // Mỗi năm hạng tặng đúng một mã giảm 10% (tối đa 150.000 ₫), sau thời gian chờ đổi trả kể từ khi lên hạng.
    // Chỉ mục duy nhất (UserId, NamHang) chặn tặng hai lần.
    // Xuống hạng thì mã đã tặng vẫn dùng được đến hết hạn.
    public async Task<Voucher> CapQuaVangNeuChuaAsync(LoyaltyAccount acc, DateTime now, CancellationToken ct = default)
    {
        if (acc.Tier != HangThanhVien.Vang) return null;
        if (now < LoyaltyRules.NgayTangQuaVang(acc.TierSince)) return null;   // Chưa hết thời gian chờ đổi trả sau khi lên hạng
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
