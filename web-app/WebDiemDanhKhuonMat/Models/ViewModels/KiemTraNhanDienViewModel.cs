using WebDiemDanhKhuonMat.Models.Dtos;

namespace WebDiemDanhKhuonMat.Models.ViewModels;

public class KiemTraNhanDienViewModel
{
    public bool DichVuDangChay { get; set; }
    public bool DaGui { get; set; }
    public string? TenAnh { get; set; }
    public string? Loi { get; set; }
    public List<KhuonMatDto> KhuonMats { get; set; } = new List<KhuonMatDto>();
}
