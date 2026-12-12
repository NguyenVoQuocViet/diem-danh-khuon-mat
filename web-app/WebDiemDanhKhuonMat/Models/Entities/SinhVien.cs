using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhKhuonMat.Models.Entities;

[Table("SinhVien")]
[Index(nameof(Email), Name = "UQ_SinhVien_Email", IsUnique = true)]
public partial class SinhVien
{
    [Key]
    [StringLength(10)]
    [Unicode(false)]
    public string MaSV { get; set; } = null!;

    [StringLength(100)]
    public string HoTen { get; set; } = null!;

    public DateOnly? NgaySinh { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string Email { get; set; } = null!;

    [StringLength(20)]
    [Unicode(false)]
    public string? MaLop { get; set; }

    [StringLength(450)]
    public string? UserId { get; set; }

    // DF_SinhVien_DongY = 0; CK_SinhVien_DongY: DongYSinhTrac = 1 thì bắt buộc có NgayDongY
    public bool DongYSinhTrac { get; set; }

    public DateTime? NgayDongY { get; set; }

    [InverseProperty(nameof(DangKyHoc.MaSVNavigation))]
    public virtual ICollection<DangKyHoc> DangKyHocs { get; set; } = new List<DangKyHoc>();

    [InverseProperty(nameof(DiemDanh.MaSVNavigation))]
    public virtual ICollection<DiemDanh> DiemDanhs { get; set; } = new List<DiemDanh>();

    [InverseProperty(nameof(Embedding.MaSVNavigation))]
    public virtual ICollection<Embedding> Embeddings { get; set; } = new List<Embedding>();

    [InverseProperty(nameof(ThamDu.MaSVNavigation))]
    public virtual ICollection<ThamDu> ThamDus { get; set; } = new List<ThamDu>();
}
