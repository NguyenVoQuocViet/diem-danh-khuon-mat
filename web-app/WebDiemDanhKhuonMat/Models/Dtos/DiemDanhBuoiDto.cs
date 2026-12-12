using System.ComponentModel.DataAnnotations.Schema;

namespace WebDiemDanhKhuonMat.Models.Dtos;

public sealed class DiemDanhBuoiDto
{
    public string MaSV { get; set; } = null!;
    public string HoTen { get; set; } = null!;
    public string? MaLop { get; set; }
    public string TrangThai { get; set; } = null!;
    public DateTime? ThoiGian { get; set; }
    public decimal? DoTuongDong { get; set; }
    public string? Nguon { get; set; }

    [NotMapped]
    public bool ChuaDiemDanh => Nguon is null;
}
