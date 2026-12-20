using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using WebDiemDanhKhuonMat.Data;

namespace WebDiemDanhKhuonMat.Security;

// Lúc đăng nhập, Identity tạo "thông tin người dùng" (ClaimsPrincipal) lưu trong cookie.
// Lớp này thêm họ tên giảng viên vào đó, để các trang hiển thị "Trần Viết Thi" thay vì "10011001".
public class TaoThongTinDangNhap : UserClaimsPrincipalFactory<IdentityUser, IdentityRole>
{
    public const string HoTen = "HoTen";

    private readonly AppDbContext _db;

    public TaoThongTinDangNhap(UserManager<IdentityUser> userManager, RoleManager<IdentityRole> roleManager,
        IOptions<IdentityOptions> options, AppDbContext db)
        : base(userManager, roleManager, options)
    {
        _db = db;
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(IdentityUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);

        var giangVien = _db.GiangVien_TheoTaiKhoan(user.Id);
        if (giangVien != null)
        {
            identity.AddClaim(new Claim(HoTen, giangVien.HoTen));
        }
        return identity;
    }

    // Tên để hiển thị: họ tên giảng viên; Admin thì "Quản trị viên"; không có thì dùng tên đăng nhập
    public static string TenHienThi(ClaimsPrincipal user)
    {
        string? hoTen = user.FindFirstValue(HoTen);
        if (!string.IsNullOrEmpty(hoTen))
        {
            return hoTen;
        }
        if (user.IsInRole(VaiTro.Admin))
        {
            return "Quản trị viên";
        }
        return user.Identity?.Name ?? "";
    }
}
