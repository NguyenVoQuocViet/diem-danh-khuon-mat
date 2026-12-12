using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhKhuonMat.Models.Entities;

[Table("LichSuChinhSua")]
public partial class LichSuChinhSua
{
    [Key] // IDENTITY(1,1)
    public int MaLS { get; set; }

    public int MaBuoi { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string MaSV { get; set; } = null!;

    [StringLength(10)]
    [Unicode(false)]
    public string? TrangThaiCu { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string TrangThaiMoi { get; set; } = null!;

    [StringLength(255)]
    public string? LyDo { get; set; }

    [StringLength(128)]
    public string? NguoiSua { get; set; }

    // DF_LSCS_ThoiGian = SYSUTCDATETIME()
    [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
    public DateTime ThoiGian { get; set; }
}
