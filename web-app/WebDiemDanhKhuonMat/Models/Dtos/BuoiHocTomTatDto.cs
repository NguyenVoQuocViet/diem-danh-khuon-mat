namespace WebDiemDanhKhuonMat.Models.Dtos;

public sealed class BuoiHocTomTatDto
{
    public int MaBuoi { get; init; }
    public string MaLHP { get; init; } = null!;
    public DateOnly Ngay { get; init; }
    public TimeOnly GioBatDau { get; init; }
    public byte SoPhutTre { get; init; }
    public string TrangThai { get; init; } = null!;
    public int CoMat { get; init; }
    public int Tre { get; init; }
    public int Vang { get; init; }
    public int CoPhep { get; init; }
    public int CanXacNhan { get; init; }
}
