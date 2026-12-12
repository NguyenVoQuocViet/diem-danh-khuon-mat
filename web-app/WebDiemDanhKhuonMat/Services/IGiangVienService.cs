using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Models.ViewModels;

namespace WebDiemDanhKhuonMat.Services;

public interface IGiangVienService
{
    Task<PagedResult<GiangVienDongDto>> TimKiemAsync(string? tuKhoa, int trang, int kichThuoc, CancellationToken ct = default);
    Task<IReadOnlyList<GiangVien>> GetAllAsync(CancellationToken ct = default);
    Task<GiangVien?> GetByIdAsync(string maGV, CancellationToken ct = default);
    /// <summary>Email tài khoản đăng nhập đang liên kết, null nếu chưa có (hoặc UserId trỏ tới tài khoản không tồn tại).</summary>
    Task<string?> GetEmailTaiKhoanAsync(string maGV, CancellationToken ct = default);
    Task CreateAsync(GiangVien gv, CancellationToken ct = default);
    Task UpdateAsync(GiangVien gv, CancellationToken ct = default);
    /// <summary>Xóa giảng viên; nếu có tài khoản đăng nhập liên kết thì xóa luôn tài khoản.</summary>
    Task DeleteAsync(string maGV, CancellationToken ct = default);
}
