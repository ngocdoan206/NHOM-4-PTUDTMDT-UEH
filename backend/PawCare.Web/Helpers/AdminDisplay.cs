using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Web;

// Nhãn tiếng Việt và lớp màu dùng chung cho các trang quản trị (chỉ phục vụ hiển thị)
public static class AdminDisplay
{
    // Trạng thái đơn / lịch hẹn: (chữ hiển thị, lớp màu .b-*)
    public static (string Text, string Css) Status(OrderStatus status) => status switch
    {
        OrderStatus.ChoThanhToan => ("Chờ thanh toán", "b-wait"),
        OrderStatus.DaXacNhan => ("Đã xác nhận", "b-ok"),
        OrderStatus.DaCheckIn => ("Đã đến", "b-in"),
        OrderStatus.DangThucHien => ("Đang làm", "b-in"),
        OrderStatus.SanSangDon => ("Chờ đón", "b-ready"),
        OrderStatus.HoanTat => ("Hoàn tất", "b-done"),
        OrderStatus.DaHuy => ("Đã hủy", "b-done"),
        OrderStatus.KhongDen => ("Không đến", "b-bad"),
        _ => (status.ToString(), "b-done")
    };

    // Trạng thái giao hàng
    public static (string Text, string Css) Delivery(DeliveryStatus status) => status switch
    {
        DeliveryStatus.ChoLayHang => ("Chờ lấy hàng", "b-wait"),
        DeliveryStatus.DangGiao => ("Đang giao", "b-ready"),
        DeliveryStatus.DaGiao => ("Đã giao", "b-done"),
        DeliveryStatus.GiaoThatBai => ("Giao thất bại", "b-bad"),
        _ => (status.ToString(), "b-done")
    };

    // Phương thức thanh toán
    public static string Payment(PaymentMethod method) => method switch
    {
        PaymentMethod.VNPay => "VNPay",
        PaymentMethod.TraTaiTiem => "Trả tại tiệm",
        PaymentMethod.COD => "Thanh toán khi nhận hàng",
        _ => method.ToString()
    };

    public static string Species(PetSpecies species) => species == PetSpecies.Meo ? "Mèo" : "Chó";

    public static string Coat(CoatLength coat) => coat == CoatLength.Dai ? "Lông dài" : "Lông ngắn";

    // Số tiền dạng 120.000 ₫ (theo culture của ứng dụng)
    public static string Money(decimal amount) => amount.ToString("N0") + " ₫";

    // Nhãn trạng thái đơn / lịch hẹn dạng HTML
    public static IHtmlContent StatusBadge(OrderStatus status)
    {
        var (text, css) = Status(status);
        return Badge(text, css);
    }

    // Nhãn trạng thái giao hàng: chưa có trạng thái thì hiện dấu gạch
    public static IHtmlContent DeliveryBadge(DeliveryStatus? status)
    {
        if (status == null) return new HtmlString("<span class=\"adm-muted\">—</span>");
        var (text, css) = Delivery(status.Value);
        return Badge(text, css);
    }

    // Nhãn nhận hàng của đơn lấy tại tiệm: Chờ lấy / Đã lấy; quá hạn lấy mà chưa lấy thì hiện Quá hạn lấy (chỉ để Admin nhận ra và hủy đơn)
    public static IHtmlContent PickupBadge(DeliveryStatus? status, DateTime? dueAt, OrderStatus orderStatus)
    {
        if (status == null) return new HtmlString("<span class=\"adm-muted\">—</span>");
        if (status == DeliveryStatus.DaGiao) return Badge("Đã lấy", "b-done");
        if (orderStatus == OrderStatus.DaHuy) return Badge("Đã hủy", "b-done");
        if (IsPickupOverdue(status, dueAt, orderStatus)) return Badge("Quá hạn lấy", "b-bad");
        return Badge("Chờ lấy", "b-wait");
    }

    public static bool IsPickupOverdue(DeliveryStatus? status, DateTime? dueAt, OrderStatus orderStatus) =>
        status == DeliveryStatus.ChoLayHang && orderStatus != OrderStatus.DaHuy
        && dueAt.HasValue && dueAt.Value < BookingRules.Now();

    // Nhãn tùy ý: lớp màu là một trong b-wait, b-ok, b-in, b-ready, b-done, b-bad
    public static IHtmlContent Badge(string text, string css)
    {
        var tag = new TagBuilder("span");
        tag.AddCssClass("adm-badge");
        tag.AddCssClass(css);
        tag.InnerHtml.Append(text);
        return tag;
    }
}
