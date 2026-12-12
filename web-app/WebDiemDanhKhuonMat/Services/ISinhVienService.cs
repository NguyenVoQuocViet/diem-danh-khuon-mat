using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Models.ViewModels;

namespace WebDiemDanhKhuonMat.Services;

public interface ISinhVienService
{
    Task<PagedResult<SinhVien>> TimKiemAsync(string? tuKhoa, string? maLop, int trang, int kichThuoc, CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetDanhSachMaLopAsync(CancellationToken ct = default);
    Task<SinhVien?> GetByIdAsync(string maSV, CancellationToken ct = default);
    Task<IReadOnlyList<SinhVien>> GetByLopHocPhanAsync(string maLHP, CancellationToken ct = default);
    Task<SinhVien?> GetByUserIdAsync(string userId, CancellationToken ct = default);
    Task CreateAsync(SinhVien sv, CancellationToken ct = default);
    /// <summary>Sửa HoTen, NgaySinh, Email, MaLop, DongYSinhTrac. Không đụng UserId.</summary>
    Task UpdateAsync(SinhVien sv, CancellationToken ct = default);
    Task DeleteAsync(string maSV, CancellationToken ct = default);
}
