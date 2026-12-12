namespace WebDiemDanhKhuonMat.Models.Dtos;

public sealed record LoiDongImport(int Dong, string? MaSV, string Loi);

public sealed class KetQuaImportDto
{
    public int TongSoDong { get; set; }
    public List<string> MaSVDaChen { get; } = [];
    public List<LoiDongImport> Loi { get; } = [];
}
