using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhKhuonMat.Models.Entities;

[Table("LopHocPhan")]
public partial class LopHocPhan
{
    [Key]
    [StringLength(15)]
    [Unicode(false)]
    public string MaLHP { get; set; } = null!;

    [StringLength(10)]
    [Unicode(false)]
    public string MaHP { get; set; } = null!;

    [StringLength(10)]
    [Unicode(false)]
    public string MaGV { get; set; } = null!;

    [StringLength(10)]
    [Unicode(false)]
    public string? MaPhong { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string HocKy { get; set; } = null!;

    [Range(2, 8)]   // CK_LHP_Thu
    public byte Thu { get; set; }

    [Range(1, 15)]  // CK_LHP_Tiet
    public byte TietBatDau { get; set; }

    [Range(1, 10)]  // CK_LHP_SoTiet
    public byte SoTiet { get; set; }

    [InverseProperty(nameof(BuoiHoc.MaLHPNavigation))]
    public virtual ICollection<BuoiHoc> BuoiHocs { get; set; } = new List<BuoiHoc>();

    [InverseProperty(nameof(DangKyHoc.MaLHPNavigation))]
    public virtual ICollection<DangKyHoc> DangKyHocs { get; set; } = new List<DangKyHoc>();

    // FK_LHP_GiangVien: NO ACTION
    [ForeignKey(nameof(MaGV))]
    [InverseProperty(nameof(GiangVien.LopHocPhans))]
    [DeleteBehavior(DeleteBehavior.ClientSetNull)]
    public virtual GiangVien MaGVNavigation { get; set; } = null!;

    // FK_LHP_HocPhan: NO ACTION
    [ForeignKey(nameof(MaHP))]
    [InverseProperty(nameof(HocPhan.LopHocPhans))]
    [DeleteBehavior(DeleteBehavior.ClientSetNull)]
    public virtual HocPhan MaHPNavigation { get; set; } = null!;

    // FK_LHP_Phong: NO ACTION (cột nullable)
    [ForeignKey(nameof(MaPhong))]
    [InverseProperty(nameof(Phong.LopHocPhans))]
    public virtual Phong? MaPhongNavigation { get; set; }
}
