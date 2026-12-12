using System.ComponentModel.DataAnnotations;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Models.ViewModels;

public class GiangVienFormViewModel
{
    [Display(Name = "Mã giảng viên")]
    [Required(ErrorMessage = "Nhập mã giảng viên.")]
    [StringLength(10, ErrorMessage = "Tối đa {1} ký tự.")]
    [RegularExpression(@"^[A-Za-z0-9._-]+$", ErrorMessage = "Chỉ gồm chữ, số, dấu . _ -")]
    public string MaGV { get; set; } = "";

    [Display(Name = "Họ tên")]
    [Required(ErrorMessage = "Nhập họ tên.")]
    [StringLength(100, ErrorMessage = "Tối đa {1} ký tự.")]
    public string HoTen { get; set; } = "";

    // UQ_GiangVien_Email. Bắt buộc ở tầng ứng dụng: ràng buộc UNIQUE chỉ cho phép một dòng NULL.
    [Display(Name = "Email")]
    [Required(ErrorMessage = "Nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(100, ErrorMessage = "Tối đa {1} ký tự.")]
    public string Email { get; set; } = "";

    [Display(Name = "Mã khoa")]
    [StringLength(10, ErrorMessage = "Tối đa {1} ký tự.")]
    public string? MaKhoa { get; set; }

    public bool LaSua { get; set; }
    public string? TaiKhoan { get; set; }

    public static GiangVienFormViewModel From(GiangVien e, string? taiKhoan) => new()
    {
        MaGV = e.MaGV, HoTen = e.HoTen, Email = e.Email ?? "", MaKhoa = e.MaKhoa, LaSua = true, TaiKhoan = taiKhoan,
    };

    public GiangVien ToEntity() => new()
    {
        MaGV = MaGV.Trim(), HoTen = HoTen.Trim(), Email = Email.Trim(),
        MaKhoa = string.IsNullOrWhiteSpace(MaKhoa) ? null : MaKhoa.Trim(),
    };
}

public class TaoTaiKhoanGiangVienViewModel
{
    public string MaGV { get; set; } = "";

    [Display(Name = "Email đăng nhập")]
    [Required(ErrorMessage = "Nhập email đăng nhập.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = "";

    [Display(Name = "Mật khẩu ban đầu")]
    [Required(ErrorMessage = "Nhập mật khẩu.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu tối thiểu {2} ký tự.")]
    [DataType(DataType.Password)]
    public string MatKhau { get; set; } = "";
}
