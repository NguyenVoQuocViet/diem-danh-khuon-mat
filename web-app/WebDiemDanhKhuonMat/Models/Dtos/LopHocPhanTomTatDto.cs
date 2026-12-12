namespace WebDiemDanhKhuonMat.Models.Dtos;

public sealed class LopHocPhanTomTatDto
{
    public string MaLHP { get; init; } = null!;
    public string MaHP { get; init; } = null!;
    public string TenHP { get; init; } = null!;
    public string MaGV { get; init; } = null!;
    public string TenGV { get; init; } = null!;
    public string? MaPhong { get; init; }
    public string? TenPhong { get; init; }
    public int? SucChua { get; init; }
    public string HocKy { get; init; } = null!;
    public byte Thu { get; init; }
    public byte TietBatDau { get; init; }
    public byte SoTiet { get; init; }
    public int SoSinhVien { get; init; }
}
