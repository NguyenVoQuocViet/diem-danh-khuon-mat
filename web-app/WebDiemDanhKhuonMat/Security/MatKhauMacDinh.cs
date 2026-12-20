using Microsoft.AspNetCore.Identity;

namespace WebDiemDanhKhuonMat.Security;

// Mật khẩu mặc định của giảng viên = email của giảng viên (viết thường).
// Dùng khi Admin tạo tài khoản và khi giảng viên bấm "Quên mật khẩu".
// Sau đó tài khoản bị đánh dấu "phải đổi mật khẩu": đăng nhập xong chỉ vào được trang Đổi mật khẩu.
public static class MatKhauMacDinh
{
    // Tên claim (lưu trong bảng AspNetUserClaims) đánh dấu tài khoản phải đổi mật khẩu
    public const string PhaiDoiMatKhau = "PhaiDoiMatKhau";

    public static async Task DatVeEmailAsync(UserManager<IdentityUser> userManager, IdentityUser user, string email)
    {
        // Gán thẳng mã băm của mật khẩu mới. Không dùng ResetPasswordAsync vì email
        // không đủ quy tắc mật khẩu mạnh (không có chữ hoa, chữ số).
        user.PasswordHash = userManager.PasswordHasher.HashPassword(user, email.Trim().ToLower());

        // Lưu lại user và đổi "con dấu bảo mật": các phiên đăng nhập cũ của tài khoản này bị đăng xuất
        await userManager.UpdateSecurityStampAsync(user);

        // Mở khóa nếu đang bị khóa do đăng nhập sai nhiều lần
        await userManager.SetLockoutEndDateAsync(user, null);
        await userManager.ResetAccessFailedCountAsync(user);

        // Đánh dấu phải đổi mật khẩu (nếu chưa có)
        var cacClaim = await userManager.GetClaimsAsync(user);
        bool daDanhDau = cacClaim.Any(c => c.Type == PhaiDoiMatKhau);
        if (!daDanhDau)
        {
            await userManager.AddClaimAsync(user, new System.Security.Claims.Claim(PhaiDoiMatKhau, "1"));
        }
    }
}
