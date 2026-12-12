using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhKhuonMat.Models.Entities;

[Table("Embedding")]
[Index(nameof(MaSV), Name = "IX_Embedding_MaSV")]
public partial class Embedding
{
    [Key] // IDENTITY(1,1)
    public int MaEmb { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string MaSV { get; set; } = null!;

    public byte[] Vector { get; set; } = null!;

    [StringLength(30)]
    [Unicode(false)]
    public string PhienBanMoHinh { get; set; } = null!;

    // CK_FaceEmb_ChatLuong
    [Column(TypeName = "decimal(5, 4)")]
    [Range(0.0, 1.0)]
    public decimal? DiemChatLuong { get; set; }

    // DF_FaceEmb_NgayTao = SYSUTCDATETIME(): để DB tự gán, EF chỉ đọc lại
    [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
    public DateTime NgayTao { get; set; }

    // FK_FaceEmb_SV: ON DELETE CASCADE
    [ForeignKey(nameof(MaSV))]
    [InverseProperty(nameof(SinhVien.Embeddings))]
    public virtual SinhVien MaSVNavigation { get; set; } = null!;
}
