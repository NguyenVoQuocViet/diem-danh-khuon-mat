namespace WebDiemDanhKhuonMat.Models.Dtos;

public class GhiDanhKetQuaDto
{
    public List<string> DaThem { get; set; } = new List<string>();
    public List<string> DaCoTrongLop { get; set; } = new List<string>();
    public List<string> KhongTonTai { get; set; } = new List<string>();
}
