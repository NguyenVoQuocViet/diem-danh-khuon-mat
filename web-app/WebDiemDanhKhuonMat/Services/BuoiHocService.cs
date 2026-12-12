using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models;
using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Repositories;

namespace WebDiemDanhKhuonMat.Services;

public class BuoiHocService : IBuoiHocService
{
    private readonly AppDbContext _db;
    private readonly IDiemDanhRepository _diemDanhRepo;

    public BuoiHocService(AppDbContext db, IDiemDanhRepository diemDanhRepo)
    {
        _db = db;
        _diemDanhRepo = diemDanhRepo;
    }

    public Task<BuoiHoc?> GetByIdAsync(int maBuoi, CancellationToken ct = default)
        => _db.BuoiHocs.AsNoTracking().FirstOrDefaultAsync(b => b.MaBuoi == maBuoi, ct);

    public async Task<IReadOnlyList<BuoiHoc>> GetByLopHocPhanAsync(string maLHP, CancellationToken ct = default)
        => await _db.BuoiHocs.AsNoTracking()
            .Where(b => b.MaLHP == maLHP)
            .OrderByDescending(b => b.Ngay)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<BuoiHoc>> GetDangMoAsync(CancellationToken ct = default)
        => await _db.BuoiHocs.AsNoTracking()
            .Include(b => b.MaLHPNavigation).ThenInclude(l => l.MaHPNavigation)
            .Where(b => b.TrangThai == TrangThaiBuoi.DangMo)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<BuoiHocTomTatDto>> GetTomTatTheoLopAsync(string maLHP, CancellationToken ct = default)
        => await _db.BuoiHocs.AsNoTracking()
            .Where(b => b.MaLHP == maLHP)
            .OrderByDescending(b => b.Ngay)
            .Select(b => new BuoiHocTomTatDto
            {
                MaBuoi = b.MaBuoi,
                MaLHP = b.MaLHP,
                Ngay = b.Ngay,
                GioBatDau = b.GioBatDau,
                SoPhutTre = b.SoPhutTre,
                TrangThai = b.TrangThai,
                CoMat = b.DiemDanhs.Count(d => d.TrangThai == TrangThaiDiemDanh.CoMat),
                Tre = b.DiemDanhs.Count(d => d.TrangThai == TrangThaiDiemDanh.Tre),
                Vang = b.DiemDanhs.Count(d => d.TrangThai == TrangThaiDiemDanh.Vang),
                CoPhep = b.DiemDanhs.Count(d => d.TrangThai == TrangThaiDiemDanh.CoPhep),
                CanXacNhan = b.DiemDanhs.Count(d => d.TrangThai == TrangThaiDiemDanh.CanXacNhan),
            })
            .ToListAsync(ct);

    public async Task<BuoiHoc> CreateAsync(BuoiHoc buoi, CancellationToken ct = default)
    {
        EntityValidator.Validate(buoi);

        // UQ_BuoiHoc_LHP_Ngay: mỗi lớp 1 buổi/ngày
        if (await _db.BuoiHocs.AnyAsync(b => b.MaLHP == buoi.MaLHP && b.Ngay == buoi.Ngay, ct))
            throw new NghiepVuException($"Lớp {buoi.MaLHP} đã có buổi học ngày {buoi.Ngay:dd/MM/yyyy}.");

        _db.BuoiHocs.Add(buoi);
        await _db.SaveChangesAsync(ct);
        return buoi; // MaBuoi (IDENTITY) đã được gán
    }

    public async Task MoBuoiAsync(int maBuoi, CancellationToken ct = default)
    {
        var buoi = await _db.BuoiHocs.FindAsync([maBuoi], ct)
                   ?? throw new NghiepVuException("Buổi học không tồn tại.");
        if (buoi.TrangThai != TrangThaiBuoi.ChuaMo)
            throw new NghiepVuException("Chỉ mở được buổi học đang ở trạng thái Chưa mở.");

        buoi.TrangThai = TrangThaiBuoi.DangMo;
        await _db.SaveChangesAsync(ct);
    }

    public async Task KetThucBuoiAsync(int maBuoi, CancellationToken ct = default)
    {
        // sp_KetThucBuoiHoc không kiểm tra trạng thái: chặn ở đây để không gán Vắng cho buổi chưa mở.
        var trangThai = await _db.BuoiHocs.Where(b => b.MaBuoi == maBuoi).Select(b => b.TrangThai).FirstOrDefaultAsync(ct)
                        ?? throw new NghiepVuException("Buổi học không tồn tại.");
        if (trangThai != TrangThaiBuoi.DangMo)
            throw new NghiepVuException("Chỉ kết thúc được buổi học đang mở.");

        try
        {
            await _diemDanhRepo.KetThucBuoiHocAsync(maBuoi, ct);
        }
        catch (SqlException ex) when (EntityValidator.LaLoiStoredProc(ex))
        {
            throw new NghiepVuException(ex.Message, ex);
        }
    }

    public async Task<bool> DeleteAsync(int maBuoi, CancellationToken ct = default)
    {
        var buoi = await _db.BuoiHocs.FindAsync([maBuoi], ct);
        if (buoi is null) return false;
        if (buoi.TrangThai != TrangThaiBuoi.ChuaMo || await _db.DiemDanhs.AnyAsync(d => d.MaBuoi == maBuoi, ct))
            throw new NghiepVuException("Chỉ xóa được buổi học chưa mở và chưa có dữ liệu điểm danh.");

        _db.BuoiHocs.Remove(buoi);
        await _db.SaveChangesAsync(ct);
        return true;
    }
}
