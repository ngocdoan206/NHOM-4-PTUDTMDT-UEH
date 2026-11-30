using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace PawCare.Web.Models;

// Tài khoản người dùng: kế thừa IdentityUser (đã có Email, PhoneNumber, PasswordHash)
// và bổ sung Họ tên theo yêu cầu F01
public class ApplicationUser : IdentityUser
{
    // Không đặt [Required] ở CSDL vì trang đăng ký mặc định của Identity chưa có ô Họ tên;
    // bắt buộc nhập sẽ kiểm tra ở form đăng ký riêng của F01
    [StringLength(100)]
    public string FullName { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
