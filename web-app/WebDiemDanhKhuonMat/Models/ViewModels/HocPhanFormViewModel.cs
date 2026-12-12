using System.ComponentModel.DataAnnotations;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Models.ViewModels;

public class HocPhanFormViewModel
{
    [Display(Name = "Mã học phần")]
    [Required(ErrorMessage = "Nhập mã học phần.")]
    [StringLength(10, ErrorMessage = "Tối đa {1} ký tự.")]
    [RegularExpression(@"^[A-Za-z0-9._-]+$", ErrorMessage = "Chỉ gồm chữ, số, dấu . _ -")]
    public string MaHP { get; set; } = "";

    [Display(Name = "Tên học phần")]
    [Required(ErrorMessage = "Nhập tên học phần.")]
    [StringLength(150, ErrorMessage = "Tối đa {1} ký tự.")]
    public string TenHP { get; set; } = "";

    // CK_HocPhan_SoTinChi: SoTinChi > 0
    [Display(Name = "Số tín chỉ")]
    [Range(1, 20, ErrorMessage = "Số tín chỉ từ {1} đến {2}.")]
    public byte SoTinChi { get; set; } = 3;

    public bool LaSua { get; set; }

    public static HocPhanFormViewModel From(HocPhan e) => new() { MaHP = e.MaHP, TenHP = e.TenHP, SoTinChi = e.SoTinChi, LaSua = true };

    public HocPhan ToEntity() => new() { MaHP = MaHP.Trim(), TenHP = TenHP.Trim(), SoTinChi = SoTinChi };
}
