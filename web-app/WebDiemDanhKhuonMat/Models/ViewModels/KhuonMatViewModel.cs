using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Models.ViewModels;

public class KhuonMatViewModel
{
    public SinhVien SinhVien { get; set; } = null!;
    public List<Embedding> AnhMau { get; set; } = new List<Embedding>();
    public int SoToiDa { get; set; }
    public List<KetQuaAnhMau> KetQua { get; set; } = new List<KetQuaAnhMau>();
}

public class KetQuaAnhMau
{
    public string TenFile { get; set; } = "";
    public bool ThanhCong { get; set; }
    public string ThongBao { get; set; } = "";
}
