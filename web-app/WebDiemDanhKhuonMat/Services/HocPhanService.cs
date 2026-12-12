using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Models.ViewModels;

namespace WebDiemDanhKhuonMat.Services;

public class HocPhanService : IHocPhanService
{
    private readonly AppDbContext _db;

    public HocPhanService(AppDbContext db) => _db = db;

    public Task<PagedResult<HocPhan>> TimKiemAsync(string? tuKhoa, int trang, int kichThuoc, CancellationToken ct = default)
    {
        var q = _db.HocPhans.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var k = tuKhoa.Trim();
            q = q.Where(h => h.MaHP.Contains(k) || h.TenHP.Contains(k));
        }
        return q.OrderBy(h => h.MaHP).ToPagedAsync(trang, kichThuoc, tuKhoa, ct);
    }

    public async Task<IReadOnlyList<HocPhan>> GetAllAsync(CancellationToken ct = default)
        => await _db.HocPhans.AsNoTracking().OrderBy(h => h.MaHP).ToListAsync(ct);

    public Task<HocPhan?> GetByIdAsync(string maHP, CancellationToken ct = default)
        => _db.HocPhans.AsNoTracking().FirstOrDefaultAsync(h => h.MaHP == maHP, ct);

    public async Task CreateAsync(HocPhan hp, CancellationToken ct = default)
    {
        EntityValidator.Validate(hp);
        if (await _db.HocPhans.AnyAsync(h => h.MaHP == hp.MaHP, ct))
            throw new NghiepVuException($"Mã học phần '{hp.MaHP}' đã tồn tại.");

        _db.HocPhans.Add(hp);
        await _db.LuuAsync(ct, khiTrungKhoa: $"Mã học phần '{hp.MaHP}' đã tồn tại.");
    }

    public async Task UpdateAsync(HocPhan hp, CancellationToken ct = default)
    {
        EntityValidator.Validate(hp);
        var cu = await _db.HocPhans.FindAsync([hp.MaHP], ct)
                 ?? throw new NghiepVuException($"Không tìm thấy học phần '{hp.MaHP}'.");
        cu.TenHP = hp.TenHP;
        cu.SoTinChi = hp.SoTinChi;
        await _db.LuuAsync(ct);
    }

    public async Task DeleteAsync(string maHP, CancellationToken ct = default)
    {
        var hp = await _db.HocPhans.FindAsync([maHP], ct)
                 ?? throw new NghiepVuException($"Không tìm thấy học phần '{maHP}'.");
        _db.HocPhans.Remove(hp);
        await _db.LuuAsync(ct, khiViPhamKhoaNgoai: $"Không thể xóa học phần '{maHP}': đang có lớp học phần sử dụng.");
    }
}
