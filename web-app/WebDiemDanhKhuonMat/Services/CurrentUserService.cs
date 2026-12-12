using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Security;

namespace WebDiemDanhKhuonMat.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _http;
    private readonly AppDbContext _db;

    public CurrentUserService(IHttpContextAccessor http, AppDbContext db)
    {
        _http = http;
        _db = db;
    }

    private ClaimsPrincipal? User => _http.HttpContext?.User;

    public string? UserId => User?.FindFirstValue(ClaimTypes.NameIdentifier);
    public string? UserName => User?.Identity?.Name;
    public bool LaAdmin => User?.IsInRole(VaiTro.Admin) ?? false;
    public bool LaGiangVien => User?.IsInRole(VaiTro.GiangVien) ?? false;

    public async Task<GiangVien?> GetGiangVienAsync(CancellationToken ct = default)
        => UserId is { } id
            ? await _db.GiangViens.AsNoTracking().FirstOrDefaultAsync(gv => gv.UserId == id, ct)
            : null;

    public async Task<SinhVien?> GetSinhVienAsync(CancellationToken ct = default)
        => UserId is { } id
            ? await _db.SinhViens.AsNoTracking().FirstOrDefaultAsync(sv => sv.UserId == id, ct)
            : null;
}
