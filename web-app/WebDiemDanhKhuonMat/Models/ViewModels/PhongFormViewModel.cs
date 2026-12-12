using System.ComponentModel.DataAnnotations;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Models.ViewModels;

public class PhongFormViewModel
{
    [Display(Name = "Mã phòng")]
    [Required(ErrorMessage = "Nhập mã phòng.")]
    [StringLength(10, ErrorMessage = "Tối đa {1} ký tự.")]
    [RegularExpression(@"^[A-Za-z0-9._-]+$", ErrorMessage = "Chỉ gồm chữ, số, dấu . _ -")]
    public string MaPhong { get; set; } = "";

    [Display(Name = "Tên phòng")]
    [Required(ErrorMessage = "Nhập tên phòng.")]
    [StringLength(50, ErrorMessage = "Tối đa {1} ký tự.")]
    public string TenPhong { get; set; } = "";

    // CK_Phong_SucChua: SucChua > 0
    [Display(Name = "Sức chứa")]
    [Range(1, 1000, ErrorMessage = "Sức chứa từ {1} đến {2}.")]
    public int SucChua { get; set; } = 40;

    public bool LaSua { get; set; }

    public static PhongFormViewModel From(Phong e) => new() { MaPhong = e.MaPhong, TenPhong = e.TenPhong, SucChua = e.SucChua, LaSua = true };

    public Phong ToEntity() => new() { MaPhong = MaPhong.Trim(), TenPhong = TenPhong.Trim(), SucChua = SucChua };
}
