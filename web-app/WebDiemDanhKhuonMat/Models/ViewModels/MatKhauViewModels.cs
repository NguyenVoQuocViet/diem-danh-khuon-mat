using System.ComponentModel.DataAnnotations;

namespace WebDiemDanhKhuonMat.Models.ViewModels;

// Form đổi mật khẩu (người dùng đang đăng nhập)
public class DoiMatKhauViewModel
{
    [Required(ErrorMessage = "Nhập mật khẩu hiện tại.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu hiện tại")]
    public string MatKhauCu { get; set; } = "";

    [Required(ErrorMessage = "Nhập mật khẩu mới.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu mới tối thiểu {2} ký tự.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu mới")]
    public string MatKhauMoi { get; set; } = "";

    [Required(ErrorMessage = "Nhập lại mật khẩu mới.")]
    [Compare(nameof(MatKhauMoi), ErrorMessage = "Mật khẩu nhập lại không khớp.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nhập lại mật khẩu mới")]
    public string NhapLaiMatKhau { get; set; } = "";
}

// Form quên mật khẩu: giảng viên nhập mã của mình
public class QuenMatKhauViewModel
{
    [Required(ErrorMessage = "Nhập mã giảng viên.")]
    [StringLength(8, ErrorMessage = "Mã giảng viên tối đa {1} ký tự.")]
    [Display(Name = "Mã giảng viên")]
    public string MaGV { get; set; } = "";
}
