using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhKhuonMat.Models.Entities;

[Table("ThoiTiet")]
public partial class ThoiTiet
{
    [Key]
    public DateOnly Ngay { get; set; }

    [Column(TypeName = "decimal(6, 2)")]
    public decimal? LuongMua { get; set; }

    [Column(TypeName = "decimal(4, 1)")]
    public decimal? NhietDo { get; set; }
}
