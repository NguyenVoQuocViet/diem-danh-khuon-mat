using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhKhuonMat.Models.Entities;

[Table("HocPhan")]
public partial class HocPhan
{
    [Key]
    [StringLength(10)]
    [Unicode(false)]
    public string MaHP { get; set; } = null!;

    [StringLength(150)]
    public string TenHP { get; set; } = null!;

    [Range(1, byte.MaxValue)] // CK_HocPhan_SoTinChi
    public byte SoTinChi { get; set; }

    [InverseProperty(nameof(LopHocPhan.MaHPNavigation))]
    public virtual ICollection<LopHocPhan> LopHocPhans { get; set; } = new List<LopHocPhan>();
}
