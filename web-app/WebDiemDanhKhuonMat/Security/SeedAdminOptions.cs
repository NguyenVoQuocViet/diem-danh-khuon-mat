namespace WebDiemDanhKhuonMat.Security;

/// <summary>
/// Cấu hình tài khoản Admin seed lúc khởi động (section "SeedAdmin").
/// Password KHÔNG để trong appsettings: đặt qua user-secrets (dev) hoặc biến môi trường SeedAdmin__Password.
/// </summary>
public sealed class SeedAdminOptions
{
    public const string Section = "SeedAdmin";

    public string UserName { get; set; } = "admin";   // tên đăng nhập của Admin
    public string Email { get; set; } = "";
    public string? Password { get; set; }
}
