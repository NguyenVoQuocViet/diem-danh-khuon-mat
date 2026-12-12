using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Models.ViewModels;

namespace WebDiemDanhKhuonMat.Services;

public class SinhVienService : ISinhVienService
{
    private readonly AppDbContext _db;

    public SinhVienService(AppDbContext db) => _db = db;

    public Task<PagedResult<SinhVien>> TimKiemAsync(string? tuKhoa, string? maLop, int trang, int kichThuoc, CancellationToken ct = default)
    {
        var q = _db.SinhViens.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var k = tuKhoa.Trim();
            q = q.Where(s => s.MaSV.Contains(k) || s.HoTen.Contains(k) || s.Email.Contains(k));
        }
        if (!string.IsNullOrWhiteSpace(maLop))
            q = q.Where(s => s.MaLop == maLop);

        return q.OrderBy(s => s.MaSV)
            .ToPagedAsync(trang, kichThuoc, tuKhoa, ct, new Dictionary<string, string?> { ["maLop"] = maLop });
    }

    public async Task<IReadOnlyList<string>> GetDanhSachMaLopAsync(CancellationToken ct = default)
        => await _db.SinhViens.AsNoTracking()
            .Where(s => s.MaLop != null).Select(s => s.MaLop!).Distinct().OrderBy(m => m).ToListAsync(ct);

    public Task<SinhVien?> GetByIdAsync(string maSV, CancellationToken ct = default)
        => _db.SinhViens.AsNoTracking().FirstOrDefaultAsync(sv => sv.MaSV == maSV, ct);

    public async Task<IReadOnlyList<SinhVien>> GetByLopHocPhanAsync(string maLHP, CancellationToken ct = default)
        => await _db.SinhViens.AsNoTracking()
            .Where(sv => sv.DangKyHocs.Any(dk => dk.MaLHP == maLHP))
            .OrderBy(sv => sv.MaSV)
            .ToListAsync(ct);

    public Task<SinhVien?> GetByUserIdAsync(string userId, CancellationToken ct = default)
        => _db.SinhViens.AsNoTracking().FirstOrDefaultAsync(sv => sv.UserId == userId, ct);

    public async Task CreateAsync(SinhVien sv, CancellationToken ct = default)
    {
        ChuanHoaDongY(sv, laDongYCu: false);
        await KiemTraAsync(sv, laTaoMoi: true, ct);
        _db.SinhViens.Add(sv);
        await _db.LuuAsync(ct, khiTrungKhoa: "Mã sinh viên hoặc email đã tồn tại.");
    }

    public async Task UpdateAsync(SinhVien sv, CancellationToken ct = default)
    {
        var cu = await _db.SinhViens.FindAsync([sv.MaSV], ct)
                 ?? throw new NghiepVuException($"Không tìm thấy sinh viên '{sv.MaSV}'.");

        sv.NgayDongY = cu.NgayDongY;
        ChuanHoaDongY(sv, laDongYCu: cu.DongYSinhTrac);
        await KiemTraAsync(sv, laTaoMoi: false, ct);

        cu.HoTen = sv.HoTen;
        cu.NgaySinh = sv.NgaySinh;
        cu.Email = sv.Email;
        cu.MaLop = sv.MaLop;
        cu.DongYSinhTrac = sv.DongYSinhTrac;
        cu.NgayDongY = sv.NgayDongY;
        await _db.LuuAsync(ct, khiTrungKhoa: $"Email '{sv.Email}' đã được dùng.");
    }

    public async Task DeleteAsync(string maSV, CancellationToken ct = default)
    {
        var sv = await _db.SinhViens.FindAsync([maSV], ct)
                 ?? throw new NghiepVuException($"Không tìm thấy sinh viên '{maSV}'.");
        _db.SinhViens.Remove(sv); // Embedding xóa theo (ON DELETE CASCADE)
        await _db.LuuAsync(ct, khiViPhamKhoaNgoai:
            $"Không thể xóa sinh viên '{maSV}': còn đăng ký học, điểm danh hoặc tham dự sự kiện. Hủy ghi danh trước.");
    }

    // CK_SinhVien_DongY: đồng ý thì phải có NgayDongY. Bỏ đồng ý thì xóa ngày.
    private static void ChuanHoaDongY(SinhVien sv, bool laDongYCu)
    {
        if (!sv.DongYSinhTrac) sv.NgayDongY = null;
        else if (!laDongYCu || sv.NgayDongY is null) sv.NgayDongY = DateTime.Now;
    }

    private async Task KiemTraAsync(SinhVien sv, bool laTaoMoi, CancellationToken ct)
    {
        EntityValidator.Validate(sv);

        if (laTaoMoi && await _db.SinhViens.AnyAsync(x => x.MaSV == sv.MaSV, ct))
            throw new NghiepVuException($"Mã sinh viên '{sv.MaSV}' đã tồn tại.");

        // UQ_SinhVien_Email
        if (await _db.SinhViens.AnyAsync(x => x.Email == sv.Email && x.MaSV != sv.MaSV, ct))
            throw new NghiepVuException($"Email '{sv.Email}' đã được dùng cho sinh viên khác.");
    }
}
