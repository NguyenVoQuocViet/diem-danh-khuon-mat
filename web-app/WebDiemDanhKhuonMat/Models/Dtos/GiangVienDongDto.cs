namespace WebDiemDanhKhuonMat.Models.Dtos;

public sealed class GiangVienDongDto
{
    public string MaGV { get; init; } = null!;
    public string HoTen { get; init; } = null!;
    public string? Email { get; init; }
    public string? MaKhoa { get; init; }
    public int SoLop { get; init; }
    public string? TaiKhoan { get; set; }
}
