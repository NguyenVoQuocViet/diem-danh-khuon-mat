using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models;
using WebDiemDanhKhuonMat.Models.Dtos;

namespace WebDiemDanhKhuonMat.Repositories;

public class DiemDanhRepository : IDiemDanhRepository
{
    private readonly AppDbContext _db;

    public DiemDanhRepository(AppDbContext db) => _db = db;

    public Task GhiNhanAsync(int maBuoi, string maSV, decimal? doTuongDong, string nguon, CancellationToken ct = default)
    {
        SqlParameter[] p =
        [
            new("@MaBuoi", SqlDbType.Int) { Value = maBuoi },
            new("@MaSV", SqlDbType.VarChar, 10) { Value = maSV },
            new("@DoTuongDong", SqlDbType.Decimal) { Precision = 5, Scale = 4, Value = (object?)doTuongDong ?? DBNull.Value },
            new("@Nguon", SqlDbType.VarChar, 10) { Value = nguon },
        ];
        return _db.Database.ExecuteSqlRawAsync(
            "EXEC dbo.sp_GhiNhanDiemDanh @MaBuoi, @MaSV, @DoTuongDong, @Nguon", p, ct);
    }

    public Task KetThucBuoiHocAsync(int maBuoi, CancellationToken ct = default)
        => _db.Database.ExecuteSqlInterpolatedAsync($"EXEC dbo.sp_KetThucBuoiHoc @MaBuoi = {maBuoi}", ct);

    public async Task<IReadOnlyList<DiemDanhBuoiDto>> LayDanhSachAsync(int maBuoi, CancellationToken ct = default)
        => await _db.Database
            .SqlQuery<DiemDanhBuoiDto>($"EXEC dbo.sp_LayDanhSachDiemDanh @MaBuoi = {maBuoi}")
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ThongKeChuyenCanDto>> ThongKeChuyenCanAsync(string maLHP, CancellationToken ct = default)
    {
        var p = new SqlParameter("@MaLHP", SqlDbType.VarChar, 15) { Value = maLHP };
        return await _db.Database
            .SqlQueryRaw<ThongKeChuyenCanDto>("EXEC dbo.sp_ThongKeChuyenCan @MaLHP", p)
            .ToListAsync(ct);
    }

    public async Task<int> CapNhatTrangThaiCoNhatKyAsync(int maBuoi, string maSV, string trangThaiMoi,
        string nguoiSua, string lyDo, CancellationToken ct = default)
    {
        // SESSION_CONTEXT gắn với connection: transaction giữ SET và UPDATE trên cùng một connection.
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"EXEC sp_set_session_context @key = N'NguoiSua', @value = {nguoiSua}; EXEC sp_set_session_context @key = N'LyDoChinhSua', @value = {lyDo};", ct);

        var soDong = await _db.DiemDanhs
            .Where(d => d.MaBuoi == maBuoi && d.MaSV == maSV)
            .ExecuteUpdateAsync(s => s
                .SetProperty(d => d.TrangThai, trangThaiMoi)
                .SetProperty(d => d.Nguon, NguonDiemDanh.ThuCong), ct);

        // Xóa context để connection trả về pool không mang theo người sửa cũ.
        await _db.Database.ExecuteSqlRawAsync(
            "EXEC sp_set_session_context @key = N'NguoiSua', @value = NULL; EXEC sp_set_session_context @key = N'LyDoChinhSua', @value = NULL;", ct);

        await tx.CommitAsync(ct);
        return soDong;
    }
}
