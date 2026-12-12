using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhKhuonMat.Models.Entities;

[Table("SuKien")]
public partial class SuKien
{
    [Key] // IDENTITY(1,1)
    public int MaSK { get; set; }

    [StringLength(150)]
    public string TenSK { get; set; } = null!;

    public DateTime ThoiGian { get; set; }

    [StringLength(100)]
    public string? DiaDiem { get; set; }

    [InverseProperty(nameof(ThamDu.MaSKNavigation))]
    public virtual ICollection<ThamDu> ThamDus { get; set; } = new List<ThamDu>();
}
