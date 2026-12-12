using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhKhuonMat.Models.Entities;

[Table("Phong")]
public partial class Phong
{
    [Key]
    [StringLength(10)]
    [Unicode(false)]
    public string MaPhong { get; set; } = null!;

    [StringLength(50)]
    public string TenPhong { get; set; } = null!;

    [Range(1, int.MaxValue)] // CK_Phong_SucChua
    public int SucChua { get; set; }

    [InverseProperty(nameof(LopHocPhan.MaPhongNavigation))]
    public virtual ICollection<LopHocPhan> LopHocPhans { get; set; } = new List<LopHocPhan>();
}
