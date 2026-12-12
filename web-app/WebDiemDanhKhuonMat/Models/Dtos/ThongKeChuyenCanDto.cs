namespace WebDiemDanhKhuonMat.Models.Dtos;

public sealed class ThongKeChuyenCanDto
{
    public string MaSV { get; set; } = null!;
    public string HoTen { get; set; } = null!;
    public int TongBuoiDaHoc { get; set; }
    public int SoBuoiCoMat { get; set; }
    public int SoBuoiTre { get; set; }
    public int SoBuoiVang { get; set; }
    public int SoBuoiCoPhep { get; set; }
    public decimal? TyLeChuyenCan { get; set; }
}
