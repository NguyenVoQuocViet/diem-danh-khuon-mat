using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhKhuonMat.Models.Entities;

[Table("DiemDanh")]
[PrimaryKey(nameof(MaBuoi), nameof(MaSV))]
[Index(nameof(MaSV), Name = "IX_DiemDanh_MaSV")]
public partial class DiemDanh
{
    public int MaBuoi { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string MaSV { get; set; } = null!;

    public DateTime? ThoiGian { get; set; }

    // CK_DiemDanh_TrangThai
    [StringLength(10)]
    [Unicode(false)]
    [AllowedValues("CoMat", "Tre", "Vang", "CoPhep", "CanXacNhan")]
    public string TrangThai { get; set; } = null!;

    // CK_DiemDanh_DoTuongDong: cosine trong [-1, 1]
    [Column(TypeName = "decimal(5, 4)")]
    [Range(-1.0, 1.0)]
    public decimal? DoTuongDong { get; set; }

    // DF_DiemDanh_Nguon = 'AI'; CK_DiemDanh_Nguon
    [StringLength(10)]
    [Unicode(false)]
    [AllowedValues("AI", "ThuCong")]
    public string Nguon { get; set; } = "AI";

    // FK_DiemDanh_Buoi: ON DELETE CASCADE
    [ForeignKey(nameof(MaBuoi))]
    [InverseProperty(nameof(BuoiHoc.DiemDanhs))]
    public virtual BuoiHoc MaBuoiNavigation { get; set; } = null!;

    // FK_DiemDanh_SV: NO ACTION
    [ForeignKey(nameof(MaSV))]
    [InverseProperty(nameof(SinhVien.DiemDanhs))]
    [DeleteBehavior(DeleteBehavior.ClientSetNull)]
    public virtual SinhVien MaSVNavigation { get; set; } = null!;
}
