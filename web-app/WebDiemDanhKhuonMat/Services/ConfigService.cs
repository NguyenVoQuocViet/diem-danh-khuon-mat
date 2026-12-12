using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models;
using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Services;

public class ConfigService : IConfigService
{
    private const string CacheKey = "CauHinh:TatCa";
    // Thời gian sống của cache, không phải ngưỡng nghiệp vụ. Sửa qua service này thì cache bị xóa ngay.
    private static readonly TimeSpan ThoiGianCache = TimeSpan.FromMinutes(5);

    private readonly AppDbContext _db;
    private readonly IMemoryCache _cache;

    public ConfigService(AppDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<NguongNhanDien> GetNguongNhanDienAsync(CancellationToken ct = default)
    {
        var nguong = new NguongNhanDien(
            TThap: await GetDecimalAsync(KhoaCauHinh.TThap, ct),
            TCao: await GetDecimalAsync(KhoaCauHinh.TCao, ct),
            Delta: await GetDecimalAsync(KhoaCauHinh.Delta, ct),
            KKhung: await GetIntAsync(KhoaCauHinh.KKhung, ct),
            NKhung: await GetIntAsync(KhoaCauHinh.NKhung, ct),
            DiemTinCayPhatHien: await GetDecimalAsync(KhoaCauHinh.DiemTinCayPhatHien, ct),
            KichThuocMatToiThieu: await GetIntAsync(KhoaCauHinh.KichThuocMatToiThieu, ct),
            PhienBanMoHinh: await GetStringAsync(KhoaCauHinh.PhienBanMoHinh, ct));

        if (nguong.TThap >= nguong.TCao)
            throw new InvalidOperationException($"CauHinh sai: {KhoaCauHinh.TThap} phải nhỏ hơn {KhoaCauHinh.TCao}.");
        if (nguong.KKhung < 1 || nguong.KKhung > nguong.NKhung)
            throw new InvalidOperationException($"CauHinh sai: cần 1 ≤ {KhoaCauHinh.KKhung} ≤ {KhoaCauHinh.NKhung}.");

        return nguong;
    }

    public async Task<string> GetStringAsync(string khoa, CancellationToken ct = default)
    {
        var tatCa = await LayTatCaAsync(ct);
        return tatCa.TryGetValue(khoa, out var giaTri)
            ? giaTri
            : throw new InvalidOperationException($"Thiếu khóa '{khoa}' trong bảng CauHinh.");
    }

    public async Task<decimal> GetDecimalAsync(string khoa, CancellationToken ct = default)
    {
        var s = await GetStringAsync(khoa, ct);
        return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var v)
            ? v
            : throw new InvalidOperationException($"CauHinh '{khoa}' = '{s}' không phải số thập phân.");
    }

    public async Task<int> GetIntAsync(string khoa, CancellationToken ct = default)
    {
        var s = await GetStringAsync(khoa, ct);
        return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v)
            ? v
            : throw new InvalidOperationException($"CauHinh '{khoa}' = '{s}' không phải số nguyên.");
    }

    public async Task<IReadOnlyList<CauHinh>> GetAllAsync(CancellationToken ct = default)
        => await _db.CauHinhs.AsNoTracking().OrderBy(c => c.Khoa).ToListAsync(ct);

    public async Task CapNhatGiaTriAsync(string khoa, string giaTri, CancellationToken ct = default)
    {
        var cauHinh = await _db.CauHinhs.FindAsync([khoa], ct)
                      ?? throw new NghiepVuException($"Không có khóa cấu hình '{khoa}'.");
        cauHinh.GiaTri = giaTri.Trim();
        EntityValidator.Validate(cauHinh);
        await _db.SaveChangesAsync(ct);
        LamMoiCache();
    }

    public void LamMoiCache() => _cache.Remove(CacheKey);

    private async Task<IReadOnlyDictionary<string, string>> LayTatCaAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(CacheKey, out IReadOnlyDictionary<string, string>? daCache) && daCache is not null)
            return daCache;

        var dict = await _db.CauHinhs.AsNoTracking()
            .ToDictionaryAsync(c => c.Khoa, c => c.GiaTri.Trim(), StringComparer.Ordinal, ct);
        _cache.Set(CacheKey, (IReadOnlyDictionary<string, string>)dict, ThoiGianCache);
        return dict;
    }
}
