using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.WebEncoders;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Face;
using WebDiemDanhKhuonMat.Helpers;
using WebDiemDanhKhuonMat.Security;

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
                .AddDefaultTokenProviders()
                .AddErrorDescriber<LoiIdentityTiengViet>()    // báo lỗi mật khẩu bằng tiếng Việt
                .AddClaimsPrincipalFactory<TaoThongTinDangNhap>(); // thêm họ tên giảng viên vào thông tin đăng nhập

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

            // Dịch vụ nhận diện khuôn mặt (Python). "DungGiaLap": true thì dùng bản giả lập, không cần chạy Python.
            if (builder.Configuration.GetValue<bool>("DichVuNhanDien:DungGiaLap"))
            {
                builder.Services.AddSingleton<IFaceRecognitionClient, MockFaceClient>();
            }
            else
            {
                string diaChi = builder.Configuration["DichVuNhanDien:DiaChi"] ?? "http://127.0.0.1:8001";
                builder.Services.AddHttpClient<IFaceRecognitionClient, FaceApiClient>(client =>
                {
                    client.BaseAddress = new Uri(diaChi);
                    client.Timeout = TimeSpan.FromSeconds(60);   // lần gọi đầu, mô hình chạy CPU có thể chậm
                });
            }

            // Mã hóa AES-256 vector khuôn mặt; khóa đọc từ user-secrets / biến môi trường (không nằm trong repo)
            builder.Services.AddSingleton<MaHoaVector>();

            // Bỏ phiếu k/n khung hình khi điểm danh bằng camera (nhớ kết quả các khung gần nhất)
            builder.Services.AddSingleton<BoPhieuKhungHinh>();

            // Các controller nhận AppDbContext qua constructor (Dependency Injection) và gọi thẳng các hàm trong đó.
            // Hàm truy cập CSDL nằm trong Data/AppDbContext.*.cs.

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

            // Tài khoản đang dùng mật khẩu mặc định (email) thì chỉ được vào trang tài khoản,
            // các trang khác đều chuyển về trang Đổi mật khẩu.
            app.Use(async (context, next) =>
            {
                string duongDan = context.Request.Path.Value ?? "";
                bool laTrangTaiKhoan = duongDan.StartsWith("/Account", StringComparison.OrdinalIgnoreCase);
                bool laFileTinh = Path.HasExtension(duongDan);   // css, js, ảnh...
                if (context.User.HasClaim(MatKhauMacDinh.PhaiDoiMatKhau, "1") && !laTrangTaiKhoan && !laFileTinh)
                {
                    context.Response.Redirect("/Account/DoiMatKhau");
                    return;
                }
                await next();
            });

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
