using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhKhuonMat.Models.Entities;

[Table("DangKyHoc")]
[PrimaryKey(nameof(MaLHP), nameof(MaSV))]
[Index(nameof(MaSV), Name = "IX_DangKyHoc_MaSV")]
public partial class DangKyHoc
{
    [StringLength(15)]
    [Unicode(false)]
    public string MaLHP { get; set; } = null!;

    [StringLength(10)]
    [Unicode(false)]
    public string MaSV { get; set; } = null!;

    // FK_DKH_LHP: ON DELETE CASCADE
    [ForeignKey(nameof(MaLHP))]
    [InverseProperty(nameof(LopHocPhan.DangKyHocs))]
    public virtual LopHocPhan MaLHPNavigation { get; set; } = null!;

    // FK_DKH_SV: NO ACTION
    [ForeignKey(nameof(MaSV))]
    [InverseProperty(nameof(SinhVien.DangKyHocs))]
    [DeleteBehavior(DeleteBehavior.ClientSetNull)]
    public virtual SinhVien MaSVNavigation { get; set; } = null!;
}
