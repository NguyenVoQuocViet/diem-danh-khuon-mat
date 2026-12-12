using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Models.ViewModels;

namespace WebDiemDanhKhuonMat.Services;

public class PhongService : IPhongService
{
    private readonly AppDbContext _db;

    public PhongService(AppDbContext db) => _db = db;

    public Task<PagedResult<Phong>> TimKiemAsync(string? tuKhoa, int trang, int kichThuoc, CancellationToken ct = default)
    {
        var q = _db.Phongs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var k = tuKhoa.Trim();
            q = q.Where(p => p.MaPhong.Contains(k) || p.TenPhong.Contains(k));
        }
        return q.OrderBy(p => p.MaPhong).ToPagedAsync(trang, kichThuoc, tuKhoa, ct);
    }

    public async Task<IReadOnlyList<Phong>> GetAllAsync(CancellationToken ct = default)
        => await _db.Phongs.AsNoTracking().OrderBy(p => p.MaPhong).ToListAsync(ct);

    public Task<Phong?> GetByIdAsync(string maPhong, CancellationToken ct = default)
        => _db.Phongs.AsNoTracking().FirstOrDefaultAsync(p => p.MaPhong == maPhong, ct);

    public async Task CreateAsync(Phong phong, CancellationToken ct = default)
    {
        EntityValidator.Validate(phong);
        if (await _db.Phongs.AnyAsync(p => p.MaPhong == phong.MaPhong, ct))
            throw new NghiepVuException($"Mã phòng '{phong.MaPhong}' đã tồn tại.");

        _db.Phongs.Add(phong);
        await _db.LuuAsync(ct, khiTrungKhoa: $"Mã phòng '{phong.MaPhong}' đã tồn tại.");
    }

    public async Task UpdateAsync(Phong phong, CancellationToken ct = default)
    {
        EntityValidator.Validate(phong);
        var cu = await _db.Phongs.FindAsync([phong.MaPhong], ct)
                 ?? throw new NghiepVuException($"Không tìm thấy phòng '{phong.MaPhong}'.");
        cu.TenPhong = phong.TenPhong;
        cu.SucChua = phong.SucChua;
        await _db.LuuAsync(ct);
    }

    public async Task DeleteAsync(string maPhong, CancellationToken ct = default)
    {
        var phong = await _db.Phongs.FindAsync([maPhong], ct)
                    ?? throw new NghiepVuException($"Không tìm thấy phòng '{maPhong}'.");
        _db.Phongs.Remove(phong);
        await _db.LuuAsync(ct, khiViPhamKhoaNgoai: $"Không thể xóa phòng '{maPhong}': đang có lớp học phần xếp ở phòng này.");
    }
}
