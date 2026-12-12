using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhKhuonMat.Data;

/// <summary>
/// DbContext riêng cho ASP.NET Core Identity (bảng AspNet*). Đây là context DUY NHẤT được tạo migration.
/// Cùng database với AppDbContext; liên kết nghiệp vụ qua GiangVien.UserId / SinhVien.UserId (không có FK).
/// </summary>
public class ApplicationIdentityDbContext : IdentityDbContext<IdentityUser>
{
    public ApplicationIdentityDbContext(DbContextOptions<ApplicationIdentityDbContext> options)
        : base(options)
    {
    }
}
