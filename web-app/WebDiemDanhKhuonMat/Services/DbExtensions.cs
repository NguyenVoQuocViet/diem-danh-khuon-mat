using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Models.ViewModels;

namespace WebDiemDanhKhuonMat.Services;

internal static class DbExtensions
{
    public const int KichThuocTrangMacDinh = 10;

    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> query, int trang, int kichThuoc,
        string? tuKhoa, CancellationToken ct, IDictionary<string, string?>? boLoc = null)
    {
        kichThuoc = Math.Clamp(kichThuoc, 5, 100);
        var tongSo = await query.CountAsync(ct);
        var soTrang = Math.Max(1, (int)Math.Ceiling(tongSo / (double)kichThuoc));
        trang = Math.Clamp(trang, 1, soTrang);

        var items = await query.Skip((trang - 1) * kichThuoc).Take(kichThuoc).ToListAsync(ct);
        return new PagedResult<T>
        {
            Items = items,
            Trang = trang,
            KichThuoc = kichThuoc,
            TongSo = tongSo,
            TuKhoa = tuKhoa,
            BoLoc = boLoc ?? new Dictionary<string, string?>(),
        };
    }

    /// <summary>
    /// SaveChanges, đổi lỗi khóa ngoại (547) / trùng khóa (2627, 2601) thành NghiepVuException với câu báo thân thiện.
    /// </summary>
    public static async Task LuuAsync(this DbContext db, CancellationToken ct,
        string? khiViPhamKhoaNgoai = null, string? khiTrungKhoa = null)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (khiViPhamKhoaNgoai is not null && EntityValidator.LaLoiKhoaNgoai(ex))
        {
            db.ChangeTracker.Clear();
            throw new NghiepVuException(khiViPhamKhoaNgoai, ex);
        }
        catch (DbUpdateException ex) when (khiTrungKhoa is not null && EntityValidator.LaLoiTrungKhoa(ex))
        {
            db.ChangeTracker.Clear();
            throw new NghiepVuException(khiTrungKhoa, ex);
        }
    }
}
