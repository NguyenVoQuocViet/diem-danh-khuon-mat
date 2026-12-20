using System.ComponentModel.DataAnnotations;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Models.ViewModels;

public class SinhVienFormViewModel
{
    [Display(Name = "Mã sinh viên")]
    [Required(ErrorMessage = "Nhập mã sinh viên.")]
    [StringLength(8, ErrorMessage = "Tối đa {1} ký tự.")]
    [RegularExpression(@"^[A-Za-z0-9]+$", ErrorMessage = "Chỉ gồm chữ và số.")]
    public string MaSV { get; set; } = "";

    [Display(Name = "Họ tên")]
    [Required(ErrorMessage = "Nhập họ tên.")]
    [StringLength(100, ErrorMessage = "Tối đa {1} ký tự.")]
    public string HoTen { get; set; } = "";

    [Display(Name = "Ngày sinh")]
    [DataType(DataType.Date)]
    public DateOnly? NgaySinh { get; set; }

    // UQ_SinhVien_Email
    [Display(Name = "Email")]
    [Required(ErrorMessage = "Nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(100, ErrorMessage = "Tối đa {1} ký tự.")]
    public string Email { get; set; } = "";

    [Display(Name = "Mã lớp")]
    [StringLength(20, ErrorMessage = "Tối đa {1} ký tự.")]
    public string? MaLop { get; set; }

    // CK_SinhVien_DongY: AppDbContext tự gán NgayDongY khi đánh dấu đồng ý.
    [Display(Name = "Đã đồng ý thu thập dữ liệu khuôn mặt")]
    public bool DongYSinhTrac { get; set; }

    public DateTime? NgayDongY { get; set; }
    public bool LaSua { get; set; }

    public static SinhVienFormViewModel From(SinhVien e) => new()
    {
        MaSV = e.MaSV, HoTen = e.HoTen, NgaySinh = e.NgaySinh, Email = e.Email, MaLop = e.MaLop,
        DongYSinhTrac = e.DongYSinhTrac, NgayDongY = e.NgayDongY, LaSua = true,
    };

    public SinhVien ToEntity() => new()
    {
        MaSV = MaSV.Trim(), HoTen = HoTen.Trim(), NgaySinh = NgaySinh, Email = Email.Trim(),
        MaLop = string.IsNullOrWhiteSpace(MaLop) ? null : MaLop.Trim(), DongYSinhTrac = DongYSinhTrac,
    };
}
