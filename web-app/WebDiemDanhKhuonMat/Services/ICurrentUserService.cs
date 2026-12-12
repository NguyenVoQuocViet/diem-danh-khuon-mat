using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Services;

/// <summary>Thông tin người dùng đang đăng nhập và bản ghi nghiệp vụ liên kết qua UserId.</summary>
public interface ICurrentUserService
{
    /// <summary>AspNetUsers.Id, null nếu chưa đăng nhập.</summary>
    string? UserId { get; }
    string? UserName { get; }
    bool LaAdmin { get; }
    bool LaGiangVien { get; }

    /// <summary>GiangVien có UserId = user hiện tại, null nếu chưa liên kết.</summary>
    Task<GiangVien?> GetGiangVienAsync(CancellationToken ct = default);
    /// <summary>SinhVien có UserId = user hiện tại, null nếu chưa liên kết.</summary>
    Task<SinhVien?> GetSinhVienAsync(CancellationToken ct = default);
}
