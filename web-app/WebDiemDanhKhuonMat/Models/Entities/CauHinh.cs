using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhKhuonMat.Models.Entities;

[Table("CauHinh")]
public partial class CauHinh
{
    [Key]
    [StringLength(50)]
    [Unicode(false)]
    public string Khoa { get; set; } = null!;

    [StringLength(100)]
    public string GiaTri { get; set; } = null!;

    [StringLength(200)]
    public string? MoTa { get; set; }
}
