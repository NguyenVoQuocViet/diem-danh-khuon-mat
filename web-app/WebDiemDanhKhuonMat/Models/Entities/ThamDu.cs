using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhKhuonMat.Models.Entities;

[Table("ThamDu")]
[PrimaryKey(nameof(MaSK), nameof(MaSV))]
public partial class ThamDu
{
    public int MaSK { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string MaSV { get; set; } = null!;

    // FK_ThamDu_SK: ON DELETE CASCADE
    [ForeignKey(nameof(MaSK))]
    [InverseProperty(nameof(SuKien.ThamDus))]
    public virtual SuKien MaSKNavigation { get; set; } = null!;

    // FK_ThamDu_SV: NO ACTION
    [ForeignKey(nameof(MaSV))]
    [InverseProperty(nameof(SinhVien.ThamDus))]
    [DeleteBehavior(DeleteBehavior.ClientSetNull)]
    public virtual SinhVien MaSVNavigation { get; set; } = null!;
}
