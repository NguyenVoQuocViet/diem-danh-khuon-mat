using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Models.ViewModels;

namespace WebDiemDanhKhuonMat.Services;

public interface IPhongService
{
    Task<PagedResult<Phong>> TimKiemAsync(string? tuKhoa, int trang, int kichThuoc, CancellationToken ct = default);
    Task<IReadOnlyList<Phong>> GetAllAsync(CancellationToken ct = default);
    Task<Phong?> GetByIdAsync(string maPhong, CancellationToken ct = default);
    Task CreateAsync(Phong phong, CancellationToken ct = default);
    Task UpdateAsync(Phong phong, CancellationToken ct = default);
    Task DeleteAsync(string maPhong, CancellationToken ct = default);
}
