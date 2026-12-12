using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Models.ViewModels;

namespace WebDiemDanhKhuonMat.Services;

public class GiangVienService : IGiangVienService
{
    private readonly AppDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public GiangVienService(AppDbContext db, UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<PagedResult<GiangVienDongDto>> TimKiemAsync(string? tuKhoa, int trang, int kichThuoc, CancellationToken ct = default)
    {
        var q = _db.GiangViens.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var k = tuKhoa.Trim();
            q = q.Where(g => g.MaGV.Contains(k) || g.HoTen.Contains(k) || (g.Email != null && g.Email.Contains(k)));
        }

        var userIds = new Dictionary<string, string?>();
        var kq = await q.OrderBy(g => g.MaGV)
            .Select(g => new { Dong = new GiangVienDongDto
            {
                MaGV = g.MaGV, HoTen = g.HoTen, Email = g.Email, MaKhoa = g.MaKhoa, SoLop = g.LopHocPhans.Count,
            }, g.UserId })
            .ToPagedAsync(trang, kichThuoc, tuKhoa, ct);

        // Tài khoản nằm ở context Identity: tra một lần cho cả trang.
        var ids = kq.Items.Where(x => x.UserId != null).Select(x => x.UserId!).ToList();
        var emails = await _userManager.Users.Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Email, ct);

        var items = kq.Items.Select(x =>
        {
            x.Dong.TaiKhoan = x.UserId != null && emails.TryGetValue(x.UserId, out var e) ? e : null;
            return x.Dong;
        }).ToList();

        return new PagedResult<GiangVienDongDto>
        {
            Items = items, Trang = kq.Trang, KichThuoc = kq.KichThuoc, TongSo = kq.TongSo, TuKhoa = tuKhoa,
        };
    }

    public async Task<IReadOnlyList<GiangVien>> GetAllAsync(CancellationToken ct = default)
        => await _db.GiangViens.AsNoTracking().OrderBy(g => g.HoTen).ToListAsync(ct);

    public Task<GiangVien?> GetByIdAsync(string maGV, CancellationToken ct = default)
        => _db.GiangViens.AsNoTracking().FirstOrDefaultAsync(g => g.MaGV == maGV, ct);

    public async Task<string?> GetEmailTaiKhoanAsync(string maGV, CancellationToken ct = default)
    {
        var userId = await _db.GiangViens.Where(g => g.MaGV == maGV).Select(g => g.UserId).FirstOrDefaultAsync(ct);
        return userId is null ? null : (await _userManager.FindByIdAsync(userId))?.Email;
    }

    public async Task CreateAsync(GiangVien gv, CancellationToken ct = default)
    {
        await KiemTraAsync(gv, laTaoMoi: true, ct);
        _db.GiangViens.Add(gv);
        await _db.LuuAsync(ct, khiTrungKhoa: "Mã giảng viên hoặc email đã tồn tại.");
    }

    public async Task UpdateAsync(GiangVien gv, CancellationToken ct = default)
    {
        await KiemTraAsync(gv, laTaoMoi: false, ct);
        var cu = await _db.GiangViens.FindAsync([gv.MaGV], ct)
                 ?? throw new NghiepVuException($"Không tìm thấy giảng viên '{gv.MaGV}'.");
        cu.HoTen = gv.HoTen;
        cu.Email = gv.Email;
        cu.MaKhoa = gv.MaKhoa;
        await _db.LuuAsync(ct, khiTrungKhoa: $"Email '{gv.Email}' đã được dùng.");
    }

    public async Task DeleteAsync(string maGV, CancellationToken ct = default)
    {
        var gv = await _db.GiangViens.FindAsync([maGV], ct)
                 ?? throw new NghiepVuException($"Không tìm thấy giảng viên '{maGV}'.");
        var userId = gv.UserId;

        _db.GiangViens.Remove(gv);
        await _db.LuuAsync(ct, khiViPhamKhoaNgoai: $"Không thể xóa giảng viên '{maGV}': đang phụ trách lớp học phần.");

        if (userId is not null && await _userManager.FindByIdAsync(userId) is { } user)
            await _userManager.DeleteAsync(user);
    }

    private async Task KiemTraAsync(GiangVien gv, bool laTaoMoi, CancellationToken ct)
    {
        EntityValidator.Validate(gv);
        if (laTaoMoi && await _db.GiangViens.AnyAsync(g => g.MaGV == gv.MaGV, ct))
            throw new NghiepVuException($"Mã giảng viên '{gv.MaGV}' đã tồn tại.");
        // UQ_GiangVien_Email
        if (gv.Email is not null && await _db.GiangViens.AnyAsync(g => g.Email == gv.Email && g.MaGV != gv.MaGV, ct))
            throw new NghiepVuException($"Email '{gv.Email}' đã được dùng cho giảng viên khác.");
    }
}
