using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhKhuonMat.Models.Entities;

[Table("GiangVien")]
[Index("Email", Name = "UQ_GiangVien_Email", IsUnique = true)]
public partial class GiangVien
{
    [Key]
    [StringLength(10)]
    [Unicode(false)]
    public string MaGV { get; set; } = null!;

    [StringLength(100)]
    public string HoTen { get; set; } = null!;

    [StringLength(100)]
    [Unicode(false)]
    public string? Email { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string? MaKhoa { get; set; }

    [StringLength(450)]
    public string? UserId { get; set; }

    [InverseProperty(nameof(LopHocPhan.MaGVNavigation))]
    public virtual ICollection<LopHocPhan> LopHocPhans { get; set; } = new List<LopHocPhan>();
}
