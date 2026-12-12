using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using WebDiemDanhKhuonMat.Security;

namespace WebDiemDanhKhuonMat.Data;

/// <summary>Tạo role Admin/GiangVien và tài khoản Admin đầu tiên (nếu chưa có). Chạy idempotent mỗi lần khởi động.</summary>
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<IdentityUser>>();
        var options = sp.GetRequiredService<IOptions<SeedAdminOptions>>().Value;
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(IdentitySeeder));

        foreach (var role in VaiTro.TatCa)
        {
            if (!await roleManager.RoleExistsAsync(role))
                KiemTra(await roleManager.CreateAsync(new IdentityRole(role)), $"tạo role {role}");
        }

        if (string.IsNullOrWhiteSpace(options.Email))
        {
            logger.LogWarning("Chưa cấu hình SeedAdmin:Email, bỏ qua seed tài khoản Admin.");
            return;
        }

        var admin = await userManager.FindByEmailAsync(options.Email);
        if (admin is null)
        {
            if (string.IsNullOrWhiteSpace(options.Password))
            {
                logger.LogWarning("Chưa có SeedAdmin:Password (user-secrets / biến môi trường), không tạo được tài khoản Admin.");
                return;
            }

            admin = new IdentityUser { UserName = options.Email, Email = options.Email, EmailConfirmed = true };
            KiemTra(await userManager.CreateAsync(admin, options.Password), "tạo tài khoản Admin");
            logger.LogInformation("Đã tạo tài khoản Admin {Email}.", options.Email);
        }

        if (!await userManager.IsInRoleAsync(admin, VaiTro.Admin))
            KiemTra(await userManager.AddToRoleAsync(admin, VaiTro.Admin), "gán role Admin");
    }

    private static void KiemTra(IdentityResult kq, string viec)
    {
        if (!kq.Succeeded)
            throw new InvalidOperationException(
                $"Seed Identity lỗi khi {viec}: {string.Join("; ", kq.Errors.Select(e => e.Description))}");
    }
}
