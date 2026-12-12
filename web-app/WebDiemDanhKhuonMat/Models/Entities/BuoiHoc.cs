using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhKhuonMat.Models.Entities;

[Table("BuoiHoc")]
[Index(nameof(MaLHP), nameof(Ngay), Name = "IX_BuoiHoc_MaLHP_Ngay")]
[Index(nameof(MaLHP), nameof(Ngay), Name = "UQ_BuoiHoc_LHP_Ngay", IsUnique = true)]
public partial class BuoiHoc
{
    [Key] // IDENTITY(1,1)
    public int MaBuoi { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string MaLHP { get; set; } = null!;

    public DateOnly Ngay { get; set; }

    [Precision(0)]
    public TimeOnly GioBatDau { get; set; }

    // DF_BuoiHoc_SoPhutTre = 15
    public byte SoPhutTre { get; set; } = 15;

    // DF_BuoiHoc_TrangThai = 'ChuaMo'; CK_BuoiHoc_TrangThai
    [StringLength(10)]
    [Unicode(false)]
    [AllowedValues("ChuaMo", "DangMo", "DaDong")]
    public string TrangThai { get; set; } = "ChuaMo";

    [InverseProperty(nameof(DiemDanh.MaBuoiNavigation))]
    public virtual ICollection<DiemDanh> DiemDanhs { get; set; } = new List<DiemDanh>();

    // FK_BuoiHoc_LHP: ON DELETE CASCADE
    [ForeignKey(nameof(MaLHP))]
    [InverseProperty(nameof(LopHocPhan.BuoiHocs))]
    public virtual LopHocPhan MaLHPNavigation { get; set; } = null!;
}
