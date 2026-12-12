namespace WebDiemDanhKhuonMat.Models.Dtos;

public sealed class LichSuChinhSuaDto
{
    public int MaLS { get; init; }
    public string MaSV { get; init; } = null!;
    public string? HoTen { get; init; }
    public string? TrangThaiCu { get; init; }
    public string TrangThaiMoi { get; init; } = null!;
    public string? LyDo { get; init; }
    public string? NguoiSua { get; init; }
    public DateTime ThoiGianUtc { get; init; }
}
