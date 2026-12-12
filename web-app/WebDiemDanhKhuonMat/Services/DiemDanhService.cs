using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models;
using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Repositories;

namespace WebDiemDanhKhuonMat.Services;

public class DiemDanhService : IDiemDanhService
{
    private readonly AppDbContext _db;
    private readonly IDiemDanhRepository _diemDanhRepo;
    private readonly IConfigService _config;

    public DiemDanhService(AppDbContext db, IDiemDanhRepository diemDanhRepo, IConfigService config)
    {
        _db = db;
        _diemDanhRepo = diemDanhRepo;
        _config = config;
    }

    public async Task<KetQuaXuLyNhanDien> XuLyKetQuaNhanDienAsync(int maBuoi, string maSV,
        double top1, double top2, int soKhungKhop, CancellationToken ct = default)
    {
        var n = await _config.GetNguongNhanDienAsync(ct);
        var diem = (decimal)top1;

        if (diem < n.TThap)
            return KetQuaXuLyNhanDien.BoQua;

        var duDieuKienTuDong = diem >= n.TCao
                               && diem - (decimal)top2 >= n.Delta
                               && soKhungKhop >= n.KKhung;

        var doTuongDong = Math.Round(diem, 4);
        if (duDieuKienTuDong)
        {
            try
            {
                await _diemDanhRepo.GhiNhanAsync(maBuoi, maSV, doTuongDong, NguonDiemDanh.AI, ct);
            }
            catch (SqlException ex) when (EntityValidator.LaLoiStoredProc(ex))
            {
                throw new NghiepVuException(ex.Message, ex);
            }
            return KetQuaXuLyNhanDien.GhiNhanTuDong;
        }

        await GhiCanXacNhanAsync(maBuoi, maSV, doTuongDong, ct);
        return KetQuaXuLyNhanDien.CanXacNhan;
    }

    public async Task SuaThuCongAsync(int maBuoi, string maSV, string trangThaiMoi,
        string nguoiSua, string lyDo, CancellationToken ct = default)
    {
        if (!TrangThaiDiemDanh.SuaTay.Contains(trangThaiMoi))
            throw new NghiepVuException($"Trạng thái '{trangThaiMoi}' không hợp lệ khi sửa tay.");
        if (string.IsNullOrWhiteSpace(nguoiSua))
            throw new NghiepVuException("Thiếu người sửa.");
        if (string.IsNullOrWhiteSpace(lyDo))
            throw new NghiepVuException("Phải nhập lý do chỉnh sửa.");
        if (lyDo.Length > 255)
            throw new NghiepVuException("Lý do tối đa 255 ký tự.");

        var buoi = await LayBuoiAsync(maBuoi, ct);
        if (buoi.TrangThai == TrangThaiBuoi.ChuaMo)
            throw new NghiepVuException("Buổi học chưa mở, chưa thể điểm danh.");

        var soDong = await _diemDanhRepo.CapNhatTrangThaiCoNhatKyAsync(maBuoi, maSV, trangThaiMoi, nguoiSua, lyDo, ct);
        if (soDong > 0) return;

        // Chưa có bản ghi: tạo mới với Nguon = ThuCong. Trigger chỉ chạy khi UPDATE nên tự ghi lịch sử
        // (TrangThaiCu = NULL) trong cùng SaveChanges để mọi lần sửa tay đều có dấu vết.
        await DamBaoSinhVienThuocLopAsync(buoi.MaLHP, maSV, ct);
        _db.DiemDanhs.Add(new DiemDanh
        {
            MaBuoi = maBuoi,
            MaSV = maSV,
            TrangThai = trangThaiMoi,
            Nguon = NguonDiemDanh.ThuCong,
            ThoiGian = DateTime.Now,
        });
        _db.LichSuChinhSuas.Add(new LichSuChinhSua
        {
            MaBuoi = maBuoi,
            MaSV = maSV,
            TrangThaiCu = null,
            TrangThaiMoi = trangThaiMoi,
            LyDo = lyDo,
            NguoiSua = nguoiSua,
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<LichSuChinhSuaDto>> LayLichSuAsync(int maBuoi, CancellationToken ct = default)
        => await (from ls in _db.LichSuChinhSuas.AsNoTracking()
                  where ls.MaBuoi == maBuoi
                  join sv in _db.SinhViens on ls.MaSV equals sv.MaSV into g
                  from sv in g.DefaultIfEmpty()
                  orderby ls.ThoiGian descending, ls.MaLS descending
                  select new LichSuChinhSuaDto
                  {
                      MaLS = ls.MaLS,
                      MaSV = ls.MaSV,
                      HoTen = sv != null ? sv.HoTen : null,
                      TrangThaiCu = ls.TrangThaiCu,
                      TrangThaiMoi = ls.TrangThaiMoi,
                      LyDo = ls.LyDo,
                      NguoiSua = ls.NguoiSua,
                      ThoiGianUtc = ls.ThoiGian,
                  })
            .ToListAsync(ct);

    public Task<IReadOnlyList<DiemDanhBuoiDto>> LayDanhSachAsync(int maBuoi, CancellationToken ct = default)
        => _diemDanhRepo.LayDanhSachAsync(maBuoi, ct);

    public Task<IReadOnlyList<ThongKeChuyenCanDto>> ThongKeChuyenCanAsync(string maLHP, CancellationToken ct = default)
        => _diemDanhRepo.ThongKeChuyenCanAsync(maLHP, ct);

    private async Task GhiCanXacNhanAsync(int maBuoi, string maSV, decimal doTuongDong, CancellationToken ct)
    {
        var buoi = await LayBuoiAsync(maBuoi, ct);
        if (buoi.TrangThai != TrangThaiBuoi.DangMo)
            throw new NghiepVuException("Buổi học chưa mở hoặc đã đóng, không thể điểm danh.");
        await DamBaoSinhVienThuocLopAsync(buoi.MaLHP, maSV, ct);

        // Đã có bản ghi (CoMat/Tre/CoPhep/CanXacNhan...) thì không ghi đè.
        if (await _db.DiemDanhs.AnyAsync(d => d.MaBuoi == maBuoi && d.MaSV == maSV, ct))
            return;

        _db.DiemDanhs.Add(new DiemDanh
        {
            MaBuoi = maBuoi,
            MaSV = maSV,
            TrangThai = TrangThaiDiemDanh.CanXacNhan,
            DoTuongDong = doTuongDong,
            Nguon = NguonDiemDanh.AI,
            ThoiGian = DateTime.Now,
        });
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EntityValidator.LaLoiTrungKhoa(ex))
        {
            // Khung hình khác vừa ghi cùng SV: bỏ qua, idempotent như SP.
            _db.ChangeTracker.Clear();
        }
    }

    private async Task<BuoiHoc> LayBuoiAsync(int maBuoi, CancellationToken ct)
        => await _db.BuoiHocs.AsNoTracking().FirstOrDefaultAsync(b => b.MaBuoi == maBuoi, ct)
           ?? throw new NghiepVuException("Buổi học không tồn tại.");

    private async Task DamBaoSinhVienThuocLopAsync(string maLHP, string maSV, CancellationToken ct)
    {
        if (!await _db.DangKyHocs.AnyAsync(dk => dk.MaLHP == maLHP && dk.MaSV == maSV, ct))
            throw new NghiepVuException("Sinh viên không thuộc lớp học phần này.");
    }
}
