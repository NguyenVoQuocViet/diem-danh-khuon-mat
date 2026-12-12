using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Models.ViewModels;

public class LopHocPhanFormViewModel : IValidatableObject
{
    [Display(Name = "Mã lớp học phần")]
    [Required(ErrorMessage = "Nhập mã lớp học phần.")]
    [StringLength(15, ErrorMessage = "Tối đa {1} ký tự.")]
    [RegularExpression(@"^[A-Za-z0-9._-]+$", ErrorMessage = "Chỉ gồm chữ, số, dấu . _ -")]
    public string MaLHP { get; set; } = "";

    [Display(Name = "Học phần")]
    [Required(ErrorMessage = "Chọn học phần.")]
    public string MaHP { get; set; } = "";

    [Display(Name = "Giảng viên")]
    [Required(ErrorMessage = "Chọn giảng viên.")]
    public string MaGV { get; set; } = "";

    [Display(Name = "Phòng")]
    public string? MaPhong { get; set; }

    [Display(Name = "Học kỳ")]
    [Required(ErrorMessage = "Nhập học kỳ.")]
    [RegularExpression(@"^\d{4}\.[1-3]$", ErrorMessage = "Dạng NNNN.K, ví dụ 2026.1")]
    public string HocKy { get; set; } = "";

    // CK_LHP_Thu: 2..8 (Thứ Hai..Chủ Nhật)
    [Display(Name = "Thứ")]
    [Range(2, 8, ErrorMessage = "Thứ từ 2 (Thứ Hai) đến 8 (Chủ Nhật).")]
    public byte Thu { get; set; } = 2;

    // CK_LHP_Tiet: 1..15
    [Display(Name = "Tiết bắt đầu")]
    [Range(1, 15, ErrorMessage = "Tiết bắt đầu từ {1} đến {2}.")]
    public byte TietBatDau { get; set; } = 1;

    // CK_LHP_SoTiet: 1..10
    [Display(Name = "Số tiết")]
    [Range(1, 10, ErrorMessage = "Số tiết từ {1} đến {2}.")]
    public byte SoTiet { get; set; } = 3;

    public bool LaSua { get; set; }

    [ValidateNever] public IEnumerable<SelectListItem> DsHocPhan { get; set; } = [];
    [ValidateNever] public IEnumerable<SelectListItem> DsGiangVien { get; set; } = [];
    [ValidateNever] public IEnumerable<SelectListItem> DsPhong { get; set; } = [];

    public static readonly IReadOnlyList<SelectListItem> DsThu =
    [
        new("Thứ Hai", "2"), new("Thứ Ba", "3"), new("Thứ Tư", "4"), new("Thứ Năm", "5"),
        new("Thứ Sáu", "6"), new("Thứ Bảy", "7"), new("Chủ Nhật", "8"),
    ];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (TietBatDau + SoTiet - 1 > 15)
            yield return new ValidationResult("Tiết kết thúc vượt quá tiết 15.", [nameof(SoTiet)]);
    }

    public static LopHocPhanFormViewModel From(LopHocPhan e) => new()
    {
        MaLHP = e.MaLHP, MaHP = e.MaHP, MaGV = e.MaGV, MaPhong = e.MaPhong, HocKy = e.HocKy,
        Thu = e.Thu, TietBatDau = e.TietBatDau, SoTiet = e.SoTiet, LaSua = true,
    };

    public LopHocPhan ToEntity() => new()
    {
        MaLHP = MaLHP.Trim(), MaHP = MaHP, MaGV = MaGV, MaPhong = string.IsNullOrWhiteSpace(MaPhong) ? null : MaPhong,
        HocKy = HocKy.Trim(), Thu = Thu, TietBatDau = TietBatDau, SoTiet = SoTiet,
    };
}
