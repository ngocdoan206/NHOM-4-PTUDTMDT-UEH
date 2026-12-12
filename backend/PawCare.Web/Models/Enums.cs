namespace PawCare.Web.Models;

// Loại mặt hàng: dịch vụ (đặt lịch) hoặc sản phẩm (cho vào giỏ hàng)
public enum ItemType { DichVu = 1, SanPham = 2 }

// Loài thú cưng
public enum PetSpecies { Cho = 1, Meo = 2 }

// Độ dài lông, dùng để tính phụ thu (F07)
public enum CoatLength { Ngan = 1, Dai = 2 }

// Trạng thái đơn hàng và lịch hẹn, đúng thứ tự trong F12, F15
public enum OrderStatus
{
    ChoThanhToan = 1,  // Đang giữ chỗ 10 phút, chờ thanh toán VNPay
    DaXacNhan = 2,
    DaCheckIn = 3,
    DangThucHien = 4,
    SanSangDon = 5,
    HoanTat = 6,
    DaHuy = 7,
    KhongDen = 8
}

// Phương thức thanh toán (F10, F11)
public enum PaymentMethod { VNPay = 1, TraTaiTiem = 2, COD = 3 }

// Kết quả một lần thanh toán qua cổng VNPay
public enum PaymentStatus { ChoXuLy = 1, ThanhCong = 2, ThatBai = 3 }

// Cách nhận hàng của đơn có sản phẩm: giao tận nơi hoặc khách tự đến lấy tại tiệm
public enum FulfillmentMethod { GiaoTanNoi = 1, LayTaiTiem = 2 }

// Trạng thái giao hàng của đơn có sản phẩm cần giao (Quy định V2 mục 6: thông tin/trạng thái giao)
public enum DeliveryStatus { ChoLayHang = 1, DangGiao = 2, DaGiao = 3, GiaoThatBai = 4 }

// Đối tượng được dùng voucher (Quy định V2 mục 6: đối tượng sử dụng)
public enum VoucherAudience
{
    TatCa = 1,   // Mọi tài khoản
    KhachMoi = 2 // Chỉ tài khoản chưa có đơn nào Hoàn tất
}

// Kiểu giảm giá của voucher (F16)
public enum DiscountType { PhanTram = 1, SoTien = 2 }
