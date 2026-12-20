using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WebDiemDanhKhuonMat.Security;

namespace WebDiemDanhKhuonMat.Data;

// Chạy mỗi lần khởi động web:
//  1) Tạo vai trò Admin, GiangVien nếu chưa có.
//  2) Tạo tài khoản Admin nếu chưa có (tên đăng nhập "admin", mật khẩu trong user-secrets).
//  3) Tài khoản giảng viên: tên đăng nhập luôn là MaGV.
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<SeedAdminOptions>>().Value;
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeeder");

        // 1) Vai trò
        foreach (var role in VaiTro.TatCa)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                KiemTra(await roleManager.CreateAsync(new IdentityRole(role)), "tạo vai trò " + role);
            }
        }

        // 2) Tài khoản Admin
        var admin = await userManager.FindByNameAsync(options.UserName);
        if (admin == null && !string.IsNullOrWhiteSpace(options.Email))
        {
            // Tài khoản Admin cũ đăng nhập bằng email: đổi sang tên đăng nhập mới
            admin = await userManager.FindByEmailAsync(options.Email);
            if (admin != null)
            {
                KiemTra(await userManager.SetUserNameAsync(admin, options.UserName), "đổi tên đăng nhập Admin");
                logger.LogInformation("Đã đổi tên đăng nhập Admin thành {UserName}.", options.UserName);
            }
        }
        if (admin == null)
        {
            if (string.IsNullOrWhiteSpace(options.Password))
            {
                logger.LogWarning("Chưa có SeedAdmin:Password (user-secrets / biến môi trường), không tạo được tài khoản Admin.");
            }
            else
            {
                admin = new IdentityUser();
                admin.UserName = options.UserName;
                admin.Email = options.Email;
                admin.EmailConfirmed = true;
                KiemTra(await userManager.CreateAsync(admin, options.Password), "tạo tài khoản Admin");
                logger.LogInformation("Đã tạo tài khoản Admin {UserName}.", options.UserName);
            }
        }
        if (admin != null && !await userManager.IsInRoleAsync(admin, VaiTro.Admin))
        {
            KiemTra(await userManager.AddToRoleAsync(admin, VaiTro.Admin), "gán vai trò Admin");
        }

        // 3) Giảng viên đã có tài khoản: tên đăng nhập phải là MaGV
        var dsGiangVien = db.GiangVien_DS(null).Where(g => g.UserId != null).ToList();
        foreach (var gv in dsGiangVien)
        {
            var user = await userManager.FindByIdAsync(gv.UserId!);
            if (user != null && user.UserName != gv.MaGV)
            {
                KiemTra(await userManager.SetUserNameAsync(user, gv.MaGV), "đổi tên đăng nhập " + gv.MaGV);
                logger.LogInformation("Đã đổi tên đăng nhập của giảng viên {MaGV}.", gv.MaGV);
            }
        }
    }

    private static void KiemTra(IdentityResult ketQua, string viec)
    {
        if (!ketQua.Succeeded)
        {
            string loi = string.Join("; ", ketQua.Errors.Select(e => e.Description));
            throw new InvalidOperationException("Lỗi khi " + viec + ": " + loi);
        }
    }
}
