namespace WebDiemDanhKhuonMat.Security;

/// <summary>Tên vai trò Identity, dùng trong [Authorize(Roles = ...)].</summary>
public static class VaiTro
{
    public const string Admin = "Admin";
    public const string GiangVien = "GiangVien";

    public static readonly string[] TatCa = [Admin, GiangVien];
}
