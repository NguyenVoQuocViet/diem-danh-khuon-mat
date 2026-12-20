using System.ComponentModel.DataAnnotations;

namespace WebDiemDanhKhuonMat.Models.ViewModels;

public class DangNhapViewModel
{
    // Giảng viên đăng nhập bằng MaGV, sinh viên bằng MaSV, quản trị bằng "admin"
    [Required(ErrorMessage = "Nhập tên đăng nhập.")]
    [Display(Name = "Tên đăng nhập")]
    public string TenDangNhap { get; set; } = "";

    [Required(ErrorMessage = "Nhập mật khẩu.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu")]
    public string MatKhau { get; set; } = "";

    [Display(Name = "Ghi nhớ đăng nhập")]
    public bool GhiNho { get; set; }

    public string? ReturnUrl { get; set; }
}
