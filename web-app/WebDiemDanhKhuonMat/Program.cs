using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.WebEncoders;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Repositories;
using WebDiemDanhKhuonMat.Security;
using WebDiemDanhKhuonMat.Services;

namespace WebDiemDanhKhuonMat
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            // Razor xuất thẳng chữ tiếng Việt thay vì &#x...; (vẫn mã hóa ký tự nguy hiểm như < > & ")
            builder.Services.Configure<WebEncoderOptions>(o =>
                o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

            // CSDL nghiệp vụ (Database-First, không migration)
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Thiếu connection string 'DefaultConnection'.");
            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(connectionString));

            // Identity: DbContext riêng, cùng database (chỉ context này có migration)
            builder.Services.AddDbContext<ApplicationIdentityDbContext>(options =>
                options.UseSqlServer(connectionString));

            builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
                {
                    options.User.RequireUniqueEmail = true;
                    options.Password.RequiredLength = 8;
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                })
                .AddEntityFrameworkStores<ApplicationIdentityDbContext>()
                .AddDefaultTokenProviders();

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.LogoutPath = "/Account/Logout";
                options.AccessDeniedPath = "/Account/AccessDenied";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.SlidingExpiration = true;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
            });

            // Mặc định MỌI endpoint đều cần đăng nhập; chỉ nơi có [AllowAnonymous] mới mở.
            builder.Services.AddAuthorization(options =>
            {
                options.FallbackPolicy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();
            });

            // Tài khoản Admin seed: Email trong appsettings, Password trong user-secrets / biến môi trường
            builder.Services.Configure<SeedAdminOptions>(builder.Configuration.GetSection(SeedAdminOptions.Section));

            builder.Services.AddHttpContextAccessor();
            builder.Services.AddMemoryCache(); // cache cho IConfigService

            // Repository: chỉ cho stored procedure / trigger của nghiệp vụ điểm danh
            builder.Services.AddScoped<IDiemDanhRepository, DiemDanhRepository>();

            // Services (dùng AppDbContext trực tiếp)
            builder.Services.AddScoped<IConfigService, ConfigService>();
            builder.Services.AddScoped<ISinhVienService, SinhVienService>();
            builder.Services.AddScoped<ILopHocPhanService, LopHocPhanService>();
            builder.Services.AddScoped<IBuoiHocService, BuoiHocService>();
            builder.Services.AddScoped<IDiemDanhService, DiemDanhService>();
            builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
            builder.Services.AddScoped<ITaiKhoanService, TaiKhoanService>();
            builder.Services.AddScoped<IHocPhanService, HocPhanService>();
            builder.Services.AddScoped<IPhongService, PhongService>();
            builder.Services.AddScoped<IGiangVienService, GiangVienService>();
            builder.Services.AddScoped<ISinhVienImportService, SinhVienImportService>();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            // CSS/JS phải tải được cả ở trang đăng nhập (FallbackPolicy chặn mọi endpoint chưa mở).
            app.MapStaticAssets().AllowAnonymous();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            await IdentitySeeder.SeedAsync(app.Services);

            await app.RunAsync();
        }
    }
}
