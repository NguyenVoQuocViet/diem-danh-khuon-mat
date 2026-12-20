namespace WebDiemDanhKhuonMat.Models.Dtos;

public class KetQuaKhuonMatDto
{
    public int SoThuTu { get; set; }
    public List<int> Bbox { get; set; } = new List<int>();
    public string? MaSV { get; set; }
    public string? HoTen { get; set; }
    public double Top1 { get; set; }
    public double Top2 { get; set; }
    public string KetQua { get; set; } = "";
    public string GhiChu { get; set; } = "";
}
