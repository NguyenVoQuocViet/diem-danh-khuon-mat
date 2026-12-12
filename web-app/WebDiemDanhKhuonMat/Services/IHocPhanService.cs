using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Models.ViewModels;

namespace WebDiemDanhKhuonMat.Services;

public interface IHocPhanService
{
    Task<PagedResult<HocPhan>> TimKiemAsync(string? tuKhoa, int trang, int kichThuoc, CancellationToken ct = default);
    Task<IReadOnlyList<HocPhan>> GetAllAsync(CancellationToken ct = default);
    Task<HocPhan?> GetByIdAsync(string maHP, CancellationToken ct = default);
    Task CreateAsync(HocPhan hp, CancellationToken ct = default);
    Task UpdateAsync(HocPhan hp, CancellationToken ct = default);
    Task DeleteAsync(string maHP, CancellationToken ct = default);
}
