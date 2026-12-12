using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Models.ViewModels;

namespace WebDiemDanhKhuonMat.Services;

public class LopHocPhanService : ILopHocPhanService
{
    private readonly AppDbContext _db;

    public LopHocPhanService(AppDbContext db) => _db = db;

    public Task<PagedResult<LopHocPhanTomTatDto>> TimKiemAsync(string? tuKhoa, string? hocKy, int trang, int kichThuoc, CancellationToken ct = default)
    {
        var q = _db.LopHocPhans.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var k = tuKhoa.Trim();
            q = q.Where(l => l.MaLHP.Contains(k) || l.MaHPNavigation.TenHP.Contains(k) || l.MaGVNavigation.HoTen.Contains(k));
        }
        if (!string.IsNullOrWhiteSpace(hocKy))
            q = q.Where(l => l.HocKy == hocKy);

        return ChieuTomTat(q.OrderByDescending(l => l.HocKy).ThenBy(l => l.MaLHP))
            .ToPagedAsync(trang, kichThuoc, tuKhoa, ct, new Dictionary<string, string?> { ["hocKy"] = hocKy });
    }

    public async Task<IReadOnlyList<string>> GetDanhSachHocKyAsync(CancellationToken ct = default)
        => await _db.LopHocPhans.AsNoTracking().Select(l => l.HocKy).Distinct()
            .OrderByDescending(h => h).ToListAsync(ct);

    public async Task<IReadOnlyList<LopHocPhanTomTatDto>> GetByGiangVienAsync(string maGV, CancellationToken ct = default)
        => await ChieuTomTat(_db.LopHocPhans.AsNoTracking()
                .Where(l => l.MaGV == maGV)
                .OrderByDescending(l => l.HocKy).ThenBy(l => l.Thu).ThenBy(l => l.TietBatDau))
            .ToListAsync(ct);

    public Task<LopHocPhanTomTatDto?> GetTomTatAsync(string maLHP, CancellationToken ct = default)
        => ChieuTomTat(_db.LopHocPhans.AsNoTracking().Where(l => l.MaLHP == maLHP)).FirstOrDefaultAsync(ct);

    public Task<LopHocPhan?> GetByIdAsync(string maLHP, CancellationToken ct = default)
        => _db.LopHocPhans.AsNoTracking().FirstOrDefaultAsync(l => l.MaLHP == maLHP, ct);

    public Task<bool> CoSinhVienAsync(string maLHP, string maSV, CancellationToken ct = default)
        => _db.DangKyHocs.AnyAsync(dk => dk.MaLHP == maLHP && dk.MaSV == maSV, ct);

    public async Task CreateAsync(LopHocPhan lop, CancellationToken ct = default)
    {
        await KiemTraAsync(lop, ct);
        if (await _db.LopHocPhans.AnyAsync(x => x.MaLHP == lop.MaLHP, ct))
            throw new NghiepVuException($"Mã lớp học phần '{lop.MaLHP}' đã tồn tại.");

        _db.LopHocPhans.Add(lop);
        await _db.LuuAsync(ct,
            khiViPhamKhoaNgoai: "Học phần, giảng viên hoặc phòng không tồn tại.",
            khiTrungKhoa: $"Mã lớp học phần '{lop.MaLHP}' đã tồn tại.");
    }

    public async Task UpdateAsync(LopHocPhan lop, CancellationToken ct = default)
    {
        await KiemTraAsync(lop, ct);
        var cu = await _db.LopHocPhans.FindAsync([lop.MaLHP], ct)
                 ?? throw new NghiepVuException($"Không tìm thấy lớp học phần '{lop.MaLHP}'.");
        cu.MaHP = lop.MaHP;
        cu.MaGV = lop.MaGV;
        cu.MaPhong = lop.MaPhong;
        cu.HocKy = lop.HocKy;
        cu.Thu = lop.Thu;
        cu.TietBatDau = lop.TietBatDau;
        cu.SoTiet = lop.SoTiet;
        await _db.LuuAsync(ct, khiViPhamKhoaNgoai: "Học phần, giảng viên hoặc phòng không tồn tại.");
    }

    public async Task DeleteAsync(string maLHP, CancellationToken ct = default)
    {
        var lop = await _db.LopHocPhans.FindAsync([maLHP], ct)
                  ?? throw new NghiepVuException($"Không tìm thấy lớp học phần '{maLHP}'.");
        if (await _db.BuoiHocs.AnyAsync(b => b.MaLHP == maLHP, ct))
            throw new NghiepVuException($"Không thể xóa lớp '{maLHP}': đã có buổi học (xóa sẽ mất dữ liệu điểm danh).");

        _db.LopHocPhans.Remove(lop); // DangKyHoc xóa theo (CASCADE)
        await _db.LuuAsync(ct, khiViPhamKhoaNgoai: $"Không thể xóa lớp '{maLHP}': còn dữ liệu liên quan.");
    }

    public async Task<GhiDanhKetQuaDto> GhiDanhAsync(string maLHP, IEnumerable<string> maSVs, CancellationToken ct = default)
    {
        if (!await _db.LopHocPhans.AnyAsync(l => l.MaLHP == maLHP, ct))
            throw new NghiepVuException($"Không tìm thấy lớp học phần '{maLHP}'.");

        var ds = maSVs.Select(m => m.Trim()).Where(m => m.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var kq = new GhiDanhKetQuaDto();
        if (ds.Count == 0) return kq;

        var tonTai = await _db.SinhViens.Where(s => ds.Contains(s.MaSV)).Select(s => s.MaSV).ToListAsync(ct);
        var daCo = await _db.DangKyHocs.Where(d => d.MaLHP == maLHP && ds.Contains(d.MaSV)).Select(d => d.MaSV).ToListAsync(ct);

        foreach (var ma in ds)
        {
            var maDung = tonTai.FirstOrDefault(t => string.Equals(t, ma, StringComparison.OrdinalIgnoreCase));
            if (maDung is null) kq.KhongTonTai.Add(ma);
            else if (daCo.Contains(maDung, StringComparer.OrdinalIgnoreCase)) kq.DaCoTrongLop.Add(maDung);
            else
            {
                _db.DangKyHocs.Add(new DangKyHoc { MaLHP = maLHP, MaSV = maDung });
                kq.DaThem.Add(maDung);
            }
        }

        await _db.LuuAsync(ct, khiTrungKhoa: "Có sinh viên vừa được ghi danh đồng thời, hãy thử lại.");
        return kq;
    }

    public async Task HuyGhiDanhAsync(string maLHP, string maSV, CancellationToken ct = default)
    {
        var dk = await _db.DangKyHocs.FindAsync([maLHP, maSV], ct)
                 ?? throw new NghiepVuException($"Sinh viên '{maSV}' không có trong lớp '{maLHP}'.");
        if (await _db.DiemDanhs.AnyAsync(d => d.MaSV == maSV && d.MaBuoiNavigation.MaLHP == maLHP, ct))
            throw new NghiepVuException($"Không thể hủy ghi danh '{maSV}': đã có dữ liệu điểm danh trong lớp này.");

        _db.DangKyHocs.Remove(dk);
        await _db.LuuAsync(ct);
    }

    private static IQueryable<LopHocPhanTomTatDto> ChieuTomTat(IQueryable<LopHocPhan> q)
        => q.Select(l => new LopHocPhanTomTatDto
        {
            MaLHP = l.MaLHP,
            MaHP = l.MaHP,
            TenHP = l.MaHPNavigation.TenHP,
            MaGV = l.MaGV,
            TenGV = l.MaGVNavigation.HoTen,
            MaPhong = l.MaPhong,
            TenPhong = l.MaPhongNavigation != null ? l.MaPhongNavigation.TenPhong : null,
            SucChua = l.MaPhongNavigation != null ? l.MaPhongNavigation.SucChua : null,
            HocKy = l.HocKy,
            Thu = l.Thu,
            TietBatDau = l.TietBatDau,
            SoTiet = l.SoTiet,
            SoSinhVien = l.DangKyHocs.Count,
        });

    private async Task KiemTraAsync(LopHocPhan lop, CancellationToken ct)
    {
        EntityValidator.Validate(lop);
        if (lop.TietBatDau + lop.SoTiet - 1 > 15)
            throw new NghiepVuException("Tiết kết thúc vượt quá tiết 15.");
        if (!await _db.HocPhans.AnyAsync(h => h.MaHP == lop.MaHP, ct))
            throw new NghiepVuException($"Học phần '{lop.MaHP}' không tồn tại.");
        if (!await _db.GiangViens.AnyAsync(g => g.MaGV == lop.MaGV, ct))
            throw new NghiepVuException($"Giảng viên '{lop.MaGV}' không tồn tại.");
        if (lop.MaPhong is not null && !await _db.Phongs.AnyAsync(p => p.MaPhong == lop.MaPhong, ct))
            throw new NghiepVuException($"Phòng '{lop.MaPhong}' không tồn tại.");
    }
}
